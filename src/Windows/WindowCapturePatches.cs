using UnityEngine;

namespace TheEditorWasReplaced.Windows;

internal static class WindowCapturePatches
{
  public static void OpenCodeWindowPostfix(object __instance, string fileName)
  {
    EditorWindows.OnCodeWindowOpened(__instance, fileName);
    Editor.EditorFont.Apply();
  }

  public static void RemoveWindowPostfix(object __instance, object window)
  {
    EditorWindows.OnWindowRemoved(window);
  }

  public static void RenameWindowPostfix(object __instance, object window, string newWindowName)
  {
    EditorWindows.OnWindowRenamed(window, newWindowName);
  }

  public static bool GetWorldWordRectPrefix(int start, int end, CodeWindow codeWindow, RectTransform topWindowRect)
  {
    return codeWindow == null || codeWindow.gameObject.activeInHierarchy;
  }

  public static bool GetWorldLineRectPrefix(int stringIndex, CodeWindow codeWindow, RectTransform topWindowRect)
  {
    return codeWindow == null || codeWindow.gameObject.activeInHierarchy;
  }

  public static void GetOpenWindowPostfix(ref object __result)
  {
    if (__result is Component component && !component.gameObject.activeInHierarchy)
      __result = null;
  }
}
