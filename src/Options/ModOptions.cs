namespace TheEditorWasReplaced.Options;

internal static class ModOptions
{
  public const string HideDefaultFileWindows = "hide default file windows";

  public const string FocusSidebarSearch = "focus sidebar search";

  public const string ToggleOutputBar = "toggle output bar";

  public const string OutputScrollback = "output scrollback";

  public const string ConsoleFont = "console font";

  public const string EditorFont = "editor font";

  // a labeled pseudo-entry in the dropdowns: selecting it reverts to the
  // previous font (see the option-changed handlers)
  public const string ConsoleFontSeparator = "--- System Fonts ---";

  public const string SidebarIndent = "sidebar indent";

  public const string ShowFilePaths = "show file paths";

  public const string ShowDeleteButtons = "show delete buttons";

  public const string CodeIndent = "code indent";
}
