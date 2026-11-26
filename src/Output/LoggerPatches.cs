using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Options;

namespace TheEditorWasReplaced.Output;

// The game's Logger hardcodes its scrollback: an in-memory buffer of 100
// entries that never shrinks. WriteLogPostfix enforces the configured
// limit instead.
internal static class LoggerPatches
{
  private static FieldInfo _outputField;

  private static FieldInfo _outputLockField;

  private static bool _warnedFields;

  public static void WriteLogPostfix(Logger __instance)
  {
    if (!ensureFields())
      return;
    var output = _outputField.GetValue(__instance) as LinkedList<string>;
    if (output == null)
      return;
    if (_outputLockField.GetValue(__instance) is not object outputLock)
    {
      trim(output);
      return;
    }
    lock (outputLock)
      trim(output);
  }

  // the options menu can lower the limit below the current buffer size;
  // the next WriteLog would only ever remove one entry, so shrink now
  public static void TrimCurrent()
  {
    var sim = MainSim.Inst;
    if (sim != null)
      WriteLogPostfix(sim.Logger);
  }

  // WriteLog only ever removes one entry per call, so lowering the limit
  // would leave an oversized buffer forever without the explicit trim
  private static void trim(LinkedList<string> output)
  {
    int limit = ModConfig.OutputScrollbackLimit;
    while (output.Count > limit)
      output.RemoveFirst();
  }

  private static bool ensureFields()
  {
    if (_outputField != null || _warnedFields)
      return _outputField != null;
    _outputField = AccessTools.Field(typeof(Logger), "output");
    _outputLockField = AccessTools.Field(typeof(Logger), "outputLock");
    _warnedFields = true;
    if (_outputField == null || _outputLockField == null)
      Plugin.Logger.LogWarning("Logger output fields not found; scrollback stays at the game's default.");
    return _outputField != null;
  }
}
