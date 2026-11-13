using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TheEditorWasReplaced.Core;

namespace TheEditorWasReplaced.Api;

internal static partial class GameApi
{
  private const BindingFlags _memberFlags =
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

  private static readonly HashSet<string> _warned = new();

  public static bool Ready => Workspace != null && CodeWindow != null && Window != null;

  private static Type resolveType(params string[] candidates)
  {
    foreach (string candidate in candidates)
    {
      var type = AccessTools.TypeByName(candidate);
      if (type != null)
        return type;
    }

    return null;
  }

  // Mono GetMethod(name, flags) misses methods GetMethods(flags) lists, so scan
  private static MethodInfo resolveMethod(Type type, string name, params Type[] parameters)
  {
    if (type == null)
      return null;
    MethodInfo best = null;
    foreach (var t in includingBaseTypes(type))
      foreach (var method in t.GetMethods(_memberFlags | BindingFlags.DeclaredOnly))
      {
        if (method.Name != name)
          continue;
        if (parameters != null && parameters.Length > 0)
        {
          var actual = method.GetParameters();
          if (actual.Length != parameters.Length ||
              !actual.Select((p, i) => p.ParameterType == parameters[i]).All(ok => ok))
            continue;
        }

        best ??= method;
        if (t == type)
          best = method;
      }

    if (best == null)
    {
      string message =
        $"Game method '{name}' on '{type.Name}' (params: {string.Join(",", parameters?.Select(p => p.Name) ?? Array.Empty<string>())}) not found; feature degraded.";
      if (_warned.Add(message))
        Plugin.Logger.LogWarning(message);
    }
    return best;
  }

  private static FieldInfo resolveField(Type type, string name)
  {
    if (type == null)
      return null;
    FieldInfo best = null;
    foreach (var t in includingBaseTypes(type))
    {
      var field = t.GetField(name, _memberFlags | BindingFlags.DeclaredOnly);
      if (field != null)
        best = field;
    }

    if (best == null)
    {
      string message = $"Game field '{name}' on '{type?.Name}' not found; feature degraded.";
      if (_warned.Add(message))
        Plugin.Logger.LogWarning(message);
    }
    return best;
  }

  private static IEnumerable<Type> includingBaseTypes(Type type)
  {
    for (var t = type; t != null; t = t.BaseType)
      yield return t;
  }
}
