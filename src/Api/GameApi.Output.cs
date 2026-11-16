using System;
using System.Reflection;
using HarmonyLib;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _docsWindow;

  private static MethodInfo _openAndGoTo;

  private static MethodInfo _docsWindowLoadDoc;

  public static Type DocsWindow => _docsWindow ??= resolveType("DocsWindow");

  // the warning icon and docs home links open the output page through this
  public static MethodInfo OpenAndGoTo => _openAndGoTo ??=
    resolveMethod(Workspace, "OpenAndGoTo", typeof(string));

  // links clicked inside an already-open docs window load through this
  public static MethodInfo DocsWindowLoadDoc => _docsWindowLoadDoc ??=
    resolveMethod(DocsWindow, "LoadDoc", typeof(string));
}
