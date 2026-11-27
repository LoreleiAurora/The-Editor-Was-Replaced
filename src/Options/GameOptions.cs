using System.Collections.Generic;
using System.Linq;
using TheEditorWasReplaced.Core;
using TheEditorWasReplaced.Output;

namespace TheEditorWasReplaced.Options;

internal static class GameOptions
{
  public const string Category = "The Editor\nWas Replaced";

  private static readonly List<OptionSO> _options = new();

  internal static List<OptionSO> All => _options;

  private static DropdownOptionUI _dropdownTemplate;

  internal static void Init()
  {
    var all = UnityEngine.Resources.LoadAll<OptionSO>("Options/");
    var cycleTemplate = all.FirstOrDefault(o => o.optionName == "file watcher");
    var keybindTemplate = all.FirstOrDefault(o => o.optionName == "menu");
    if (cycleTemplate == null || keybindTemplate == null)
    {
      Plugin.Logger.LogWarning("Option templates not found; settings menu integration inactive.");
      return;
    }
    var sliderTemplate = all.Select(o => o.optionUI).OfType<SliderOptionUI>().FirstOrDefault();
    var dropdownTemplate = _dropdownTemplate ??= all.Select(o => o.optionUI).OfType<DropdownOptionUI>().FirstOrDefault();

    var hide = UnityEngine.ScriptableObject.CreateInstance<CycleOptionSO>();
    hide.optionUI = cycleTemplate.optionUI;
    // OptionMenu keys its UIs by the SO asset name; runtime SOs start unnamed
    hide.name = ModOptions.HideDefaultFileWindows;
    hide.optionName = ModOptions.HideDefaultFileWindows;
    hide.tooltip = "Hide the game's default floating file windows; they fold into the sidebar instead.";
    hide.defaultValue = "enabled";
    hide.category = Category;
    hide.importance = 3f;
    hide.options = new List<string> { "enabled", "disabled" };
    _options.Add(hide);

    var focus = UnityEngine.ScriptableObject.CreateInstance<KeyBindOptionSO>();
    focus.optionUI = keybindTemplate.optionUI;
    focus.name = ModOptions.FocusSidebarSearch;
    focus.optionName = ModOptions.FocusSidebarSearch;
    focus.tooltip = "Focus the sidebar's search box.";
    focus.defaultValue = "Ctrl K";
    focus.category = Category;
    focus.importance = 2f;
    _options.Add(focus);

    var toggleOutput = UnityEngine.ScriptableObject.CreateInstance<KeyBindOptionSO>();
    toggleOutput.optionUI = keybindTemplate.optionUI;
    toggleOutput.name = ModOptions.ToggleOutputBar;
    toggleOutput.optionName = ModOptions.ToggleOutputBar;
    toggleOutput.tooltip = "Show or hide the output console bar at the bottom of the screen.";
    toggleOutput.defaultValue = "Ctrl J";
    toggleOutput.category = Category;
    toggleOutput.importance = 2.5f;
    _options.Add(toggleOutput);

    // stepSize must be 1: the slider UI builds its number format from
    // log10(1/step), so a coarser step would produce an invalid format
    if (sliderTemplate != null)
    {
      var scrollback = UnityEngine.ScriptableObject.CreateInstance<SliderOptionSO>();
      scrollback.optionUI = sliderTemplate;
      scrollback.name = ModOptions.OutputScrollback;
      scrollback.optionName = ModOptions.OutputScrollback;
      scrollback.tooltip = "How many output lines the console keeps before dropping the oldest.";
      scrollback.defaultValue = "100";
      scrollback.category = Category;
      scrollback.importance = 2.4f;
      scrollback.min = 10f;
      scrollback.max = 5000f;
      scrollback.stepSize = 1f;
      _options.Add(scrollback);
    }
    else
    {
      Plugin.Logger.LogWarning("Slider option template not found; output scrollback stays at the game's default.");
    }

    // recommended fonts first (bundled so they render identically on every
    // OS), then a labeled separator, then every monospaced font installed
    // on this system, discovered by parsing its font files. Both dropdowns
    // share the list.
    if (dropdownTemplate != null)
    {
      var recommended = new List<string>
      {
        "FiraCode", "JetBrains Mono", "Cascadia Mono", "IBM Plex Mono", "Noto Mono",
      };
      var fontOptions = new List<string>(recommended) { ModOptions.ConsoleFontSeparator };
      fontOptions.AddRange(SystemFonts.MonospacedNames(recommended));
      _options.Add(CreateFontDropdown(ModOptions.ConsoleFont, fontOptions,
        "The monospaced font the output console renders in. System fonts are " +
        "discovered from the files installed on this machine."));
      _options.Add(CreateFontDropdown(ModOptions.EditorFont, fontOptions,
        "The monospaced font the builtin editor renders code in. Applies to " +
        "every open editor window."));
    }
    else
    {
      Plugin.Logger.LogWarning("Dropdown option template not found; the font settings are unavailable.");
    }

    var indent = UnityEngine.ScriptableObject.CreateInstance<CycleOptionSO>();
    indent.optionUI = cycleTemplate.optionUI;
    indent.name = ModOptions.SidebarIndent;
    indent.optionName = ModOptions.SidebarIndent;
    indent.tooltip = "Sidebar tree indent per directory level.";
    indent.defaultValue = "2 spaces";
    indent.category = Category;
    indent.importance = 1f;
    indent.options = new List<string> { "2 spaces", "4 spaces", "tab" };
    _options.Add(indent);

    var showPaths = UnityEngine.ScriptableObject.CreateInstance<CycleOptionSO>();
    showPaths.optionUI = cycleTemplate.optionUI;
    showPaths.name = ModOptions.ShowFilePaths;
    showPaths.optionName = ModOptions.ShowFilePaths;
    showPaths.tooltip = "Show full dotted paths on file rows instead of bare names.";
    showPaths.defaultValue = "disabled";
    showPaths.category = Category;
    showPaths.importance = 0.5f;
    showPaths.options = new List<string> { "disabled", "enabled" };
    _options.Add(showPaths);

    var deleteButtons = UnityEngine.ScriptableObject.CreateInstance<CycleOptionSO>();
    deleteButtons.optionUI = cycleTemplate.optionUI;
    deleteButtons.name = ModOptions.ShowDeleteButtons;
    deleteButtons.optionName = ModOptions.ShowDeleteButtons;
    deleteButtons.tooltip = "Show delete buttons on file rows in the sidebar.";
    deleteButtons.defaultValue = "disabled";
    deleteButtons.category = Category;
    deleteButtons.importance = 0.4f;
    deleteButtons.options = new List<string> { "disabled", "enabled" };
    _options.Add(deleteButtons);

    var codeIndent = UnityEngine.ScriptableObject.CreateInstance<CycleOptionSO>();
    codeIndent.optionUI = cycleTemplate.optionUI;
    codeIndent.name = ModOptions.CodeIndent;
    codeIndent.optionName = ModOptions.CodeIndent;
    codeIndent.tooltip = "What the code editor inserts when indenting.";
    codeIndent.defaultValue = "2 spaces";
    codeIndent.category = Category;
    codeIndent.importance = 0.3f;
    codeIndent.options = new List<string> { "2 spaces", "4 spaces", "tab" };
    _options.Add(codeIndent);

    OptionHolder.OnOptionChanged += onOptionChanged;
  }

  private static DropdownOptionSO CreateFontDropdown(string name, List<string> options, string tooltip)
  {
    var dropdown = UnityEngine.ScriptableObject.CreateInstance<DropdownOptionSO>();
    dropdown.optionUI = _dropdownTemplate;
    dropdown.name = name;
    dropdown.optionName = name;
    dropdown.tooltip = tooltip;
    dropdown.defaultValue = "FiraCode";
    dropdown.category = Category;
    dropdown.importance = 2.3f;
    dropdown.options = options;
    return dropdown;
  }

  private static void onOptionChanged(string optionName)
  {
    if (optionName == ModOptions.CodeIndent)
      syncTabsToSpaces();
    if (optionName == ModOptions.OutputScrollback)
      Output.LoggerPatches.TrimCurrent();
  }

  private static void syncTabsToSpaces()
  {
    string indent = OptionHolder.GetString(ModOptions.CodeIndent, "2 spaces");
    OptionHolder.SetOption("tabs to spaces", indent == "tab" ? "disabled" : "enabled");
  }
}
