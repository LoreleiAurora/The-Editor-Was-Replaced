namespace TheEditorWasReplaced.Docs;

internal static class DocsPatches
{
  public static void LoadDocPostfix(string doc, ref string __result)
  {
    if (doc == ModDocs.Page)
    {
      __result = ModDocs.Markdown;
    }
    else if (doc == ModDocs.HomePage)
    {
      __result = ModDocs.InjectHomeLink(__result);
    }
  }
}
