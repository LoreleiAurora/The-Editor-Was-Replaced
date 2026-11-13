using System;
using System.Collections.Generic;
using TheEditorWasReplaced.Api;
using TheEditorWasReplaced.Options;
using UnityEngine;

namespace TheEditorWasReplaced.Editor;

internal static class CodeIndentPatches
{
  private static bool? _twoSpace;

  private static bool _subscribed;

  internal static void Init()
  {
    if (_subscribed)
      return;
    _subscribed = true;
    OptionHolder.OnOptionChanged += onOptionChanged;
  }

  private static void onOptionChanged(string option)
  {
    if (option == ModOptions.CodeIndent)
      _twoSpace = null;
  }

  // evaluated on first use, not type init: the game's options are not
  // loaded yet when Patcher.TryApply touches this class
  private static bool twoSpace()
  {
    _twoSpace ??= ModConfig.CodeIndentUnit == "  ";
    return _twoSpace.Value;
  }

  public static bool UpdateTokensPrefix(CodeWindow __instance)
  {
    if (!twoSpace())
      return true;
    var codeInput = __instance.CodeInput;
    var text = codeInput.text;
    if (!text.Contains("\t"))
      return true;
    var fixedText = text.Replace("\t", "  ");
    int caret = Mathf.Clamp(codeInput.stringPosition, 0, text.Length);
    int tabsBefore = text.Substring(0, caret).Split('\t').Length - 1;
    codeInput.text = fixedText;
    codeInput.stringPosition = caret + tabsBefore;
    codeInput.selectionStringFocusPosition = caret + tabsBefore;
    return false;
  }

  public static bool OnCodeInsertedPrefix(CodeWindow __instance, string inserted)
  {
    if (!twoSpace())
      return true;
    bool indentPressed = OptionHolder.GetKeyCombination("indent selection").IsKeyPressed(pressedRightThisFrame: true);
    bool unindentPressed = OptionHolder.GetKeyCombination("unindent selection").IsKeyPressed(pressedRightThisFrame: true);
    if (!indentPressed && !unindentPressed)
      return true;

    var codeInput = __instance.CodeInput;
    string prevText = (GameApi.PrevText?.GetValue(__instance) as string) ?? "";
    int prevSelectionStart = (int)(GameApi.PrevSelectionStart?.GetValue(__instance) ?? 0);
    int prevSelectionEnd = (int)(GameApi.PrevSelectionEnd?.GetValue(__instance) ?? 0);

    int selStart = Mathf.Min(prevSelectionStart, prevSelectionEnd);
    int selEnd = Mathf.Max(prevSelectionStart, prevSelectionEnd);
    bool multiLine = prevText.IndexOf('\n', Math.Max(0, selStart)) != -1 && prevText.IndexOf('\n', Math.Max(0, selStart)) < selEnd;

    if (inserted == "\t" && !multiLine)
    {
      int tabPos = Mathf.Clamp(codeInput.stringPosition, 0, codeInput.text.Length);
      var tabText = codeInput.text;
      int lineStart = tabText.LastIndexOf('\n', Math.Max(0, tabPos - 2)) + 1;
      if (unindentPressed)
      {
        if (tabPos >= 1 && tabText[tabPos - 1] == '\t')
        {
          var withoutTab = tabText.Remove(tabPos - 1, 1);
          int start = withoutTab.LastIndexOf('\n', Math.Max(0, tabPos - 2)) + 1;
          if (withoutTab.Length - start >= 2 && withoutTab[start] == ' ' && withoutTab[start + 1] == ' ')
          {
            codeInput.text = withoutTab.Remove(start, 2);
            codeInput.stringPosition = Math.Max(start, tabPos - 3);
            codeInput.selectionStringFocusPosition = codeInput.stringPosition;
            return false;
          }
          codeInput.text = withoutTab;
          codeInput.stringPosition = tabPos - 1;
          codeInput.selectionStringFocusPosition = codeInput.stringPosition;
          return false;
        }
        if (tabText.Length - lineStart >= 2 && tabText[lineStart] == ' ' && tabText[lineStart + 1] == ' ')
        {
          codeInput.text = tabText.Remove(lineStart, 2);
          codeInput.stringPosition = Math.Max(lineStart, tabPos - 2);
          codeInput.selectionStringFocusPosition = codeInput.stringPosition;
          return false;
        }
        return false;
      }
      if (tabPos >= 1 && tabText[tabPos - 1] == '\t')
      {
        codeInput.text = tabText.Remove(tabPos - 1, 1).Insert(tabPos - 1, "  ");
        codeInput.stringPosition = tabPos + 1;
        codeInput.selectionStringFocusPosition = tabPos + 1;
        return false;
      }
    }

    if (prevText.Length == 0)
      return true;

    var lines = new List<int>();
    bool deleted = prevText.Length > codeInput.text.Length;
    if (deleted)
    {
      int num = prevSelectionEnd - 1;
      while (num >= 0 && (num >= prevSelectionStart || prevText[num] != '\n'))
      {
        if (prevText[num] == '\n')
          lines.Add(num);
        num--;
      }
      lines.Add(num);
    }
    else
    {
      int num2 = codeInput.stringPosition - 2;
      while (num2 >= 0 && prevText[num2] != '\n')
        num2--;
      lines.Add(num2);
    }

    bool unindent = unindentPressed;
    if (!((lines.Count > 1) | unindent))
      return true;

    var builder = new System.Text.StringBuilder(prevText);
    int shift = 0;
    foreach (int item in lines)
    {
      if (unindent)
      {
        if (builder.Length > item + 2 && builder[item + 1] == ' ' && builder[item + 2] == ' ')
        {
          builder.Remove(item + 1, 2);
          shift += 2;
        }
      }
      else
      {
        builder.Insert(item + 1, "  ");
        shift += 2;
      }
    }
    codeInput.text = builder.ToString();
    if (unindent)
    {
      if (deleted)
      {
        codeInput.stringPosition = prevSelectionEnd - shift;
        codeInput.selectionStringFocusPosition = prevSelectionStart - shift;
      }
      else
      {
        codeInput.stringPosition -= shift;
      }
    }
    else
    {
      codeInput.stringPosition = prevSelectionEnd + shift;
      codeInput.selectionStringFocusPosition = prevSelectionStart + 1;
    }
    if (__instance.workspace.codeCompleter.IsOpen)
      __instance.workspace.codeCompleter.Close();
    __instance.UpdateTokens();
    return false;
  }
}
