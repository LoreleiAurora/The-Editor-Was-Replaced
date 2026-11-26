using System;
using System.Reflection;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _loggerType;

  private static MethodInfo _loggerWriteLog;

  public static Type LoggerType => _loggerType ??= resolveType("Logger");

  // writes both the output.txt file and the in-memory buffer shown in the bar
  public static MethodInfo LoggerWriteLog => _loggerWriteLog ??=
    resolveMethod(LoggerType, "WriteLog", typeof(string), typeof(bool));
}
