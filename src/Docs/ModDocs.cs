using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Shared;

namespace TheEditorWasReplaced.Docs;

internal static class ModDocs
{
  public const string Page = "docs/tewr.md";

  public const string HomePage = "docs/home.md";

  private const string _linkLabel = "[The Editor Was Replaced](docs/tewr.md)";

  private const string _resourceName = "TheEditorWasReplaced.assets.tewr.md";

  // the game's own General Info links, tried in order as injection anchors;
  // a game update that rewords its docs can retire any of them
  private static readonly string[] _homeAnchors =
  {
    "[Loading Backups](docs/backup.md)",
    "[External Editor](docs/external_editor.md)",
    "[Getting Started](docs/getting_started.md)",
  };

  private static bool _anchorWarned;

  private static string _markdown;

  public static string Markdown
  {
    get
    {
      DocsIcons.EnsureSpriteAsset();
      return _markdown ??= EmbeddedResources.ReadText(_resourceName);
    }
  }

  public static string InjectHomeLink(string home)
  {
    if (home.Contains(_linkLabel))
      return home;
    foreach (string anchor in _homeAnchors)
    {
      if (home.Contains(anchor))
        return home.Replace(anchor, anchor + "\n" + _linkLabel);
    }
    if (!_anchorWarned)
    {
      _anchorWarned = true;
      Plugin.Logger.LogWarning("Docs home page has no known link to anchor the mod's page behind; the mod's docs link is missing this session.");
    }
    return home;
  }
}
