using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TheEditorWasReplaced.Api;
using UnityEngine;

namespace TheEditorWasReplaced.Editor;

internal static class ImportPatches
{
  private static readonly Regex _fromImportPattern =
    new(@"\bfrom\s+([A-Za-z_][\w.]*)\s+import\s+(?:([A-Za-z_][\w.]*)\s*)?$", RegexOptions.Compiled);

  public static bool IsImportStatementPrefix(string text, int stringIndex, ref bool __result)
  {
    if (stringIndex < 0 || text == null || stringIndex > text.Length ||
        !_fromImportPattern.Match(text, 0, stringIndex).Success)
      return true;
    __result = false;
    return false;
  }

  public static bool GetWordListPrefix(CodeWindow __instance, ref List<string> __result)
  {
    var members = fromImportMembers(__instance);
    if (members == null)
      return true;
    __result = members;
    return false;
  }

  private static List<string> fromImportMembers(CodeWindow window)
  {
    var text = window.CodeInput.text;
    int caret = Mathf.Clamp(window.CodeInput.stringPosition, 0, text.Length);
    var match = _fromImportPattern.Match(text, 0, caret);
    if (!match.Success)
      return null;
    var codeWindows = window.workspace.codeWindows;
    if (!codeWindows.TryGetValue(match.Groups[1].Value, out var module) || module == null)
      return null;
    if (GameApi.CachedProgram?.GetValue(module) is not Program program)
      return null;
    var members = new HashSet<string>(program.allVars);
    members.Remove("__name__");
    return members.ToList();
  }

  public static void TokenizePostfix(ref TokenStream stream)
  {
    var merged = new TokenStream();
    var pending = new List<Token>();
    bool inImport = false;
    bool inFrom = false;

    void Flush()
    {
      if (pending.Count == 0)
        return;
      if (isModuleName(pending))
      {
        var name = new System.Text.StringBuilder();
        foreach (Token part in pending)
          if (part.type == TokenType.IDENTIFIER)
          {
            if (name.Length > 0)
              name.Append('.');
            name.Append(part.value);
          }
        merged.Add(new Token(TokenType.IDENTIFIER, name.ToString(), pending[0].startIndex));
      }
      else
      {
        foreach (Token part in pending)
          merged.Add(part);
      }
      pending.Clear();
    }

    foreach (Token token in stream.ToList())
    {
      if (token.type == TokenType.IMPORT)
      {
        Flush();
        inImport = true;
        inFrom = false;
        merged.Add(token);
        continue;
      }
      if (token.type == TokenType.FROM)
      {
        Flush();
        inFrom = true;
        inImport = false;
        merged.Add(token);
        continue;
      }
      if (token.type == TokenType.NEW_LINE)
      {
        Flush();
        inImport = false;
        inFrom = false;
        merged.Add(token);
        continue;
      }
      if (inImport || inFrom)
      {
        if (token.type == TokenType.IDENTIFIER ||
            (token.type == TokenType.DOT && token.value == "."))
        {
          pending.Add(token);
          continue;
        }
        Flush();
        merged.Add(token);
        if (token.type == TokenType.IMPORT)
          inFrom = false;
        continue;
      }
      merged.Add(token);
    }
    Flush();
    stream = merged;
  }

  private static bool isModuleName(List<Token> pending)
  {
    for (int i = 0; i < pending.Count; i++)
    {
      bool expectIdentifier = i % 2 == 0;
      if (expectIdentifier != (pending[i].type == TokenType.IDENTIFIER))
        return false;
    }
    return true;
  }

  // Scope.ImportVar(string varName, IPyObject value, bool isStatic)
  // A plain dotted import binds the literal name "a.b", which the language
  // cannot reach: identifiers cannot contain dots. Also bind nested module
  // bags (a -> b -> module) so `import a.b` plus `a.b.f()` works like Python.
  public static void ImportVarPostfix(Scope __instance, string varName, IPyObject value, bool isStatic)
  {
    if (!varName.Contains('.') || value is not PyModule module)
      return;
    string[] parts = varName.Split('.');
    var vars = varsOf(__instance);
    var bag = existingBag(vars, parts[0]);
    if (bag == null)
    {
      if (vars.Contains(parts[0]))
        return; // a non-module variable owns the prefix; leave the import as-is
      bag = newBag(module, parts[0]);
      __instance.ImportVar(parts[0], bag, isStatic);
    }
    for (int i = 1; i < parts.Length - 1; i++)
    {
      var elements = elementsOf(bag);
      var next = existingBag(elements, parts[i]);
      if (next == null)
      {
        next = newBag(module, parts[i]);
        bag.SetAttribute(parts[i], next);
      }
      bag = next;
    }
    bag.SetAttribute(parts[parts.Length - 1], module);
  }

  private static IDictionary varsOf(Scope scope)
  {
    var field = typeof(Scope).GetField("vars", BindingFlags.NonPublic | BindingFlags.Instance);
    return (IDictionary)field.GetValue(scope);
  }

  private static IDictionary elementsOf(PyModule module)
  {
    var field = typeof(PyModule).GetField("elements", BindingFlags.Public | BindingFlags.Instance);
    return (IDictionary)field.GetValue(module);
  }

  private static PyModule existingBag(IDictionary vars, string name)
  {
    if (!vars.Contains(name))
      return null;
    return tupleValue(vars[name]) as PyModule;
  }

  private static PyModule newBag(PyModule prototype, string name)
  {
    var elementsType = elementsOf(prototype).GetType();
    var elements = Activator.CreateInstance(elementsType);
    var constructor = typeof(PyModule).GetConstructor(new[] { elementsType, typeof(string) });
    return (PyModule)constructor.Invoke(new[] { elements, name });
  }

  private static object tupleValue(object tuple)
  {
    return tuple.GetType().GetField("Item1").GetValue(tuple);
  }
}
