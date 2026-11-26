using System;
using System.Reflection;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _loggerType;

  private static Type _uiSim;

  private static MethodInfo _loggerWriteLog;

  private static MethodInfo _loggerClear;

  private static MethodInfo _mainSimStartExecution;

  private static MethodInfo _uiSimStartExecution;

  public static Type LoggerType => _loggerType ??= resolveType("Logger");

  // writes both the output.txt file and the in-memory buffer shown in the bar
  public static MethodInfo LoggerWriteLog => _loggerWriteLog ??=
    resolveMethod(LoggerType, "WriteLog", typeof(string), typeof(bool));

  public static MethodInfo LoggerClear => _loggerClear ??= resolveMethod(LoggerType, "Clear");

  public static MethodInfo MainSimStartExecution => _mainSimStartExecution ??=
    resolveMethod(MainSim, "StartMainExecution", typeof(CodeWindow), typeof(Node), typeof(bool));

  public static MethodInfo UiSimStartExecution => _uiSimStartExecution ??=
    resolveMethod(UiSim, "StartMainExecution", typeof(Node));

  public static Type UiSim => _uiSim ??= resolveType("UISim");
}
