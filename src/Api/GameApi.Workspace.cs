using System;
using System.Reflection;
using UnityEngine;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _workspace;

  private static Type _window;

  private static Type _menu;

  private static FieldInfo _codeWindows;


  private static MethodInfo _openCodeWindow;

  private static MethodInfo _getOpenWindowByScreenPos;

  private static MethodInfo _removeWindow;

  private static MethodInfo _renameWindow;

  private static MethodInfo _addNewWindow;

  private static MethodInfo _scroll;

  private static MethodInfo _menuOpen;

  public static Type Workspace => _workspace ??= resolveType("Workspace", "Core.Workspace");

  public static Type Window => _window ??= resolveType("Window");

  public static Type Menu => _menu ??= resolveType("Menu");

  public static FieldInfo CodeWindows => _codeWindows ??= resolveField(Workspace, "codeWindows");


  public static MethodInfo OpenCodeWindow => _openCodeWindow ??=
    resolveMethod(Workspace, "OpenCodeWindow", typeof(string), typeof(string), typeof(Vector2), typeof(Vector2));

  public static MethodInfo GetOpenWindowByScreenPos => _getOpenWindowByScreenPos ??=
    resolveMethod(Workspace, "GetOpenWindow", typeof(Vector2));

  public static MethodInfo RemoveWindow => _removeWindow ??= resolveMethod(Workspace, "RemoveWindow", Window);

  public static MethodInfo RenameWindow => _renameWindow ??=
    resolveMethod(Workspace, "RenameWindow", Window, typeof(string));

  public static MethodInfo AddNewWindow => _addNewWindow ??=
    resolveMethod(Workspace, "AddNewWindow");

  public static MethodInfo Scroll => _scroll ??= resolveMethod(Workspace, "Scroll", typeof(float));

  public static MethodInfo MenuOpen => _menuOpen ??= resolveMethod(Menu, "Open");
}
