using System;
using System.Reflection;
using HarmonyLib;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{

  private static Type _tokenizer;

  private static Type _scope;

  private static MethodInfo _tokenize;

  private static MethodInfo _importVar;

  private static MethodInfo _getWordList;

  private static MethodInfo _isImportStatement;

  private static MethodInfo _loadDoc;


  public static Type Tokenizer => _tokenizer ??= resolveType("Tokenizer");

  public static Type Scope => _scope ??= resolveType("Scope");

  public static MethodInfo Tokenize => _tokenize ??=
    resolveMethod(Tokenizer, "Tokenize", typeof(string), typeof(TokenStream).MakeByRefType());

  public static MethodInfo ImportVar => _importVar ??=
    resolveMethod(Scope, "ImportVar", typeof(string), AccessTools.TypeByName("IPyObject"), typeof(bool));

  public static MethodInfo GetWordList => _getWordList ??=
    resolveMethod(CodeWindow, "GetWordList");

  public static MethodInfo IsImportStatement => _isImportStatement ??=
    resolveMethod(CodeWindow, "IsImportStatement", typeof(string), typeof(int));

  public static MethodInfo LoadDoc => _loadDoc ??=
    resolveMethod(AccessTools.TypeByName("Localizer"), "LoadDoc", typeof(string));
}
