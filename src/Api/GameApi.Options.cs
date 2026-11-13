using System;
using System.Reflection;
using HarmonyLib;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private static Type _optionHolder;

  private static Type _resourceManager;

  private static FieldInfo _optionsDict;

  private static MethodInfo _getAllOptions;

  private static MethodInfo _loadOptions;

  private static MethodInfo _valueOfString;

  public static Type OptionHolder => _optionHolder ??= resolveType("OptionHolder");

  public static Type ResourceManager => _resourceManager ??= resolveType("ResourceManager");

  public static FieldInfo OptionsDict => _optionsDict ??= resolveField(OptionHolder, "options");

  public static MethodInfo GetAllOptions => _getAllOptions ??=
    resolveMethod(ResourceManager, "GetAllOptions");

  public static MethodInfo LoadOptions => _loadOptions ??= resolveMethod(OptionHolder, "LoadOptions");

  public static MethodInfo ValueOfString => _valueOfString ??= resolveMethod(
    OptionHolder, "ValueOfString", typeof(string), AccessTools.TypeByName("OptionValueType"));
}
