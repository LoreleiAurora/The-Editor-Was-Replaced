
namespace TheEditorWasReplaced.Sidebar;

internal static class ScrollPatches
{
  public static bool ScrollPrefix()
  {
    return !SidebarPanel.IsPointerOver;
  }
}
