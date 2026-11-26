using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Output;
using TheEditorWasReplaced.Windows;
using UnityEngine;

namespace TheEditorWasReplaced.Sidebar;

internal static class StatePersistence
{
  private const string _sectionKey = "_tewr";

  [Serializable]
  private class StateData
  {
    public string shown;

    public string expandedDirs;

    public string search;

    public string bar;

    public string barh;

    public string sidebarw;

    public string preserve;
  }

  public static void ApplyLoadedState()
  {
    EditorWindows.SetLoadedShown(null);
    SidebarPanel.SetExpandedDirs(Enumerable.Empty<string>());

    var json = GameApi.GetCurrentSaveGameJson?.Invoke(null, Array.Empty<object>()) as string;
    if (string.IsNullOrEmpty(json))
      return;
    // JsonUtility drops unknown keys, so the _tewr section is read back by regex
    var shown = Regex.Match(json, "\"" + _sectionKey + "\":\\{[^}]*\"shown\":\"([^\"]*)\"");
    var dirs = Regex.Match(json, "\"" + _sectionKey + "\":\\{[^}]*\"expandedDirs\":\"([^\"]*)\"");
    var search = Regex.Match(json, "\"" + _sectionKey + "\":\\{[^}]*\"search\":\"([^\"]*)\"");
    var bar = Regex.Match(json, "\"" + _sectionKey + "\":\\{[^}]*\"bar\":\"([^\"]*)\"");
    var barh = Regex.Match(json, "\"" + _sectionKey + "\":\\{[^}]*\"barh\":\"([^\"]*)\"");
    var sidebarw = Regex.Match(json, "\"" + _sectionKey + "\":\\{[^}]*\"sidebarw\":\"([^\"]*)\"");
    var preserve = Regex.Match(json, "\"" + _sectionKey + "\":\\{[^}]*\"preserve\":\"([^\"]*)\"");
    if (!shown.Success && !dirs.Success && !search.Success && !bar.Success && !barh.Success &&
        !sidebarw.Success && !preserve.Success)
      return;

    SidebarPanel.SetExpandedDirs(unpack(dirs.Success ? dirs.Groups[1].Value : ""));
    SidebarSearch.SetSearchVisible(!search.Success || search.Groups[1].Value != "0");
    OutputBar.SetExpanded(!bar.Success || bar.Groups[1].Value != "0");
    if (barh.Success &&
        float.TryParse(barh.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float barHeight))
      OutputBar.SetHeight(barHeight);
    if (sidebarw.Success &&
        float.TryParse(sidebarw.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float sidebarWidth))
      SidebarPanel.SetWidth(sidebarWidth);
    // missing key (older saves): off, the checkbox default
    OutputBar.SetPreserve(preserve.Success && preserve.Groups[1].Value == "1");

    var states = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    var parts = unpack(shown.Success ? shown.Groups[1].Value : "");
    for (int i = 0; i + 1 < parts.Length; i += 2)
      states[parts[i]] = parts[i + 1] == "1";
    EditorWindows.SetLoadedShown(states);
    foreach (string key in EditorWindows.SortedKeys())
      if (states.TryGetValue(key, out var shownState))
        EditorWindows.ApplyShown(key, shownState);
    Plugin.Logger.LogInfo($"Loaded sidebar state ({states.Count} window states).");
  }

  public static string InjectInto(string json)
  {
    if (string.IsNullOrEmpty(json) || json[0] != '{')
      return json;
    var data = new StateData
    {
      shown = pack(EditorWindows.ShownSnapshot().Select(p => p.Key + "|" + (p.Value ? "1" : "0"))),
      expandedDirs = pack(SidebarPanel.ExpandedDirsSnapshot()),
      search = SidebarSearch.SearchVisible ? "1" : "0",
      bar = OutputBar.Expanded ? "1" : "0",
      barh = Mathf.RoundToInt(OutputBar.Height).ToString(CultureInfo.InvariantCulture),
      sidebarw = Mathf.RoundToInt(SidebarPanel.Width).ToString(CultureInfo.InvariantCulture),
      preserve = OutputBar.Preserve ? "1" : "0",
    };
    var section = "\"" + _sectionKey + "\":" + JsonUtility.ToJson(data);
    if (json.Contains("\"" + _sectionKey + "\":"))
      return Regex.Replace(json, "\"" + _sectionKey + "\":\\{[^}]*\\}", section);
    return json.Insert(1, section + ",");
  }

  private static string pack(IEnumerable<string> values)
  {
    return string.Join("|", values);
  }

  private static string[] unpack(string packed)
  {
    return packed.Split('|');
  }

  public static void WriteSaveGamePrefix(ref string json)
  {
    json = InjectInto(json);
  }
}
