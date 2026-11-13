using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _codeWindow;

  private static FieldInfo _cachedProgram;

  private static FieldInfo _fileName;

  private static FieldInfo _executeSprite;

  private static FieldInfo _stopSprite;

  private static FieldInfo _isExecuting;

  private static FieldInfo _prevText;

  private static FieldInfo _prevSelectionStart;

  private static FieldInfo _prevSelectionEnd;

  private static MethodInfo _renameCodeWindow;

  private static MethodInfo _onCodeInserted;

  private static MethodInfo _updateTokens;

  private static MethodInfo _getWorldWordRect;

  private static MethodInfo _getWorldLineRect;

  public static Type CodeWindow => _codeWindow ??= resolveType("CodeWindow");

  public static FieldInfo CachedProgram => _cachedProgram ??= resolveField(CodeWindow, "cachedProgram");

  public static FieldInfo FileName => _fileName ??= resolveField(CodeWindow, "fileName");

  public static MethodInfo RenameCodeWindow => _renameCodeWindow ??=
    resolveMethod(CodeWindow, "Rename", typeof(string));

  public static FieldInfo ExecuteSprite => _executeSprite ??= resolveField(CodeWindow, "executeSprite");

  public static FieldInfo StopSprite => _stopSprite ??= resolveField(CodeWindow, "stopSprite");

  public static FieldInfo IsExecuting => _isExecuting ??= resolveField(CodeWindow, "isExecuting");

  public static MethodInfo OnCodeInserted => _onCodeInserted ??=
    resolveMethod(CodeWindow, "OnCodeInserted", typeof(string));

  public static MethodInfo UpdateTokens => _updateTokens ??=
    resolveMethod(CodeWindow, "UpdateTokens");

  public static FieldInfo PrevText => _prevText ??= resolveField(CodeWindow, "prevText");

  public static FieldInfo PrevSelectionStart => _prevSelectionStart ??=
    resolveField(CodeWindow, "prevSelectionStart");

  public static FieldInfo PrevSelectionEnd => _prevSelectionEnd ??=
    resolveField(CodeWindow, "prevSelectionEnd");

  public static MethodInfo GetWorldWordRect => _getWorldWordRect ??= resolveMethod(
    AccessTools.TypeByName("BlinkManager"), "GetWorldWordRect",
    typeof(int), typeof(int), typeof(CodeWindow), typeof(RectTransform));

  public static MethodInfo GetWorldLineRect => _getWorldLineRect ??= resolveMethod(
    AccessTools.TypeByName("BlinkManager"), "GetWorldLineRect",
    typeof(int), typeof(CodeWindow), typeof(RectTransform));
}
