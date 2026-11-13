using System;
using System.Reflection;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _mainSim;


  private static MethodInfo _stopMainExecution;

  public static Type MainSim => _mainSim ??= resolveType("MainSim");


  public static MethodInfo StopMainExecution => _stopMainExecution ??=
    resolveMethod(MainSim, "StopMainExecution");

  public static object MainSimInstance()
  {
    return MainSim.GetProperty("Inst", BindingFlags.Public | BindingFlags.Static)
      ?.GetValue(null);
  }
}
