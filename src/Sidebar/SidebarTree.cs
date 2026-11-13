using System;
using System.Collections.Generic;
using System.Linq;

namespace TheEditorWasReplaced.Sidebar;

internal static class SidebarTree
{
  internal sealed class RowInfo
  {
    public bool IsDir;

    public bool IsExpanded;

    public int Depth;

    public string Key;

    public string Name;
  }

  internal sealed class TreeNode
  {
    public bool IsDir;

    public string Name;

    public string FullPath;

    public List<TreeNode> Children = new();
  }

  internal static TreeNode BuildTree(IEnumerable<string> keys)
  {
    var root = new TreeNode { IsDir = true };
    foreach (string key in keys.OrderBy(k => k, StringComparer.Ordinal))
    {
      var parts = key.Split('.');
      var node = root;
      for (int i = 0; i < parts.Length; i++)
      {
        bool isFile = i == parts.Length - 1;
        string name = parts[i];
        string fullPath = string.Join(".", parts.Take(i + 1));
        var child = node.Children.FirstOrDefault(c => c.Name == name);
        if (child == null)
        {
          child = new TreeNode { Name = name, FullPath = fullPath, IsDir = !isFile };
          node.Children.Add(child);
        }
        else if (isFile && child.IsDir)
        {
          if (!child.Children.Any(c => c.Name == name && !c.IsDir))
            child.Children.Insert(0, new TreeNode { Name = name, FullPath = fullPath, IsDir = false });
          break;
        }
        else if (!isFile && !child.IsDir)
        {
          child.IsDir = true;
          if (!child.Children.Any(c => c.Name == name && !c.IsDir))
            child.Children.Insert(0, new TreeNode { Name = name, FullPath = fullPath, IsDir = false });
        }
        node = child;
      }
    }
    return root;
  }

  internal static void FlattenVisible(TreeNode node, int depth, List<RowInfo> rows)
  {
    foreach (var child in node.Children)
    {
      if (child.IsDir)
      {
        bool expanded = SidebarPanel.IsExpanded(child.FullPath);
        rows.Add(new RowInfo { IsDir = true, IsExpanded = expanded, Depth = depth, Key = child.FullPath, Name = child.Name });
        if (expanded)
          FlattenVisible(child, depth + 1, rows);
      }
      else
      {
        rows.Add(new RowInfo
        {
          Key = child.FullPath,
          Depth = depth,
          Name = child.Name,
        });
      }
    }
  }

  internal static void CollectDirectories(TreeNode node, List<string> dirs)
  {
    foreach (var child in node.Children)
    {
      if (!child.IsDir)
        continue;
      dirs.Add(child.FullPath);
      CollectDirectories(child, dirs);
    }
  }
}
