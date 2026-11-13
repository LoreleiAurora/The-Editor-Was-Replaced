using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheEditorWasReplaced.Api;

namespace TheEditorWasReplaced.Options;

internal static class OptionsPatches
{
  public static void GetAllOptionsPostfix(ref IEnumerable<OptionSO> __result)
  {
    if (GameOptions.All.Count == 0)
      return;
    __result = __result.Concat(GameOptions.All);
  }

  public static void LoadOptionsPostfix()
  {
    if (GameApi.OptionsDict?.GetValue(null) is not System.Collections.IDictionary options)
      return;

    foreach (OptionSO option in GameOptions.All)
    {
      if (!options.Contains(option.optionName))
      {
        var parsed = GameApi.ValueOfString?.Invoke(null, new object[] { option.defaultValue, option.ValueType });
        if (parsed != null)
          options[option.optionName] = parsed;
      }
    }

    string path = Helper.persistentDataPath + "/options.txt";
    if (!File.Exists(path))
      return;
    string[] lines = File.ReadAllText(path).Split('\n');
    foreach (string line in lines)
    {
      string[] parts = line.Split(new[] { " = " }, System.StringSplitOptions.None);
      if (parts.Length != 2)
        continue;
      string key = parts[0];
      string value = parts[1].TrimEnd('\r');
      foreach (OptionSO option in GameOptions.All)
      {
        if (option.optionName != key)
          continue;
        var parsed = GameApi.ValueOfString?.Invoke(null, new object[] { value, option.ValueType });
        if (parsed != null)
          options[key] = parsed;
      }
    }
  }
}
