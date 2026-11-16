namespace TheEditorWasReplaced.Output;

internal static class OutputPatches
{
  private const string _outputDocsPage = "docs/output.md";

  // both routes into the game's output page land here: the warning icon
  // opens it through Workspace.OpenAndGoTo, links inside an already-open
  // docs window load through DocsWindow.LoadDoc. With the bar available
  // they expand it instead; otherwise the game's page still works.
  public static bool OpenAndGoToPrefix(string doc)
  {
    if (doc != _outputDocsPage || !OutputBar.CanHandle)
      return true;
    OutputBar.Show();
    return false;
  }

  public static bool LoadDocPrefix(string doc)
  {
    if (doc != _outputDocsPage || !OutputBar.CanHandle)
      return true;
    OutputBar.Show();
    return false;
  }
}
