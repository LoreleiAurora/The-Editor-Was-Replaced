# Changelog

## 1.2.0

- Configurable output scrollback: a new "output scrollback" slider in the
  mod's settings category sets how many output lines the console keeps
  (10-5000, default 100). Lowering it trims the existing buffer too.
- Preserve output checkbox: next to the clear button, a Chrome-devtools
  style "Preserve output" checkbox keeps the output (and output.txt)
  when a new script starts; the clear button still clears manually. The
  choice is remembered per save.
- Open output.txt: a new button on the console strip opens the log file
  in the system text editor.
- The console's text uses the code editor's monospaced font.
- Console font setting: a dropdown of monospaced faces for the output
  console. FiraCode (default), Noto Mono, and the bundled JetBrains
  Mono, Cascadia Mono, and IBM Plex Mono render identically on every
  system; below a separator, every monospaced font installed on the
  machine is offered, discovered by reading the system's font files.
  Missing fonts fall back to FiraCode.
- Editor font setting: the same dropdown drives the font of the builtin
  editor windows; applies to every open editor immediately and to new
  windows as they open.
- Fixed the console collapsing consecutive spaces, which scattered
  ASCII tables; whitespace runs now render as printed and long lines
  still wrap.
- Smoother output streaming: while output floods in, the expanded bar
  rebuilds its text at most every 100ms instead of every frame, so large
  scrollback settings stay lag-free.

## 1.1.0

- Output console bar: the game's output docs page is replaced by a
  Chrome-style console docked at the bottom edge of the screen, beside
  the sidebar. An always-present strip expands into a scrollable,
  selectable read-only view of everything the game prints - with clear
  and collapse buttons, an unread dot while collapsed, wheel scrolling,
  a drag-to-resize top edge, and a Ctrl+J toggle keybind. The warning
  icon and docs/output.md links expand the bar instead of opening the
  old floating page (which still works as a fallback), and the bar's
  size and expanded state are remembered per save.
- Sidebar resizer: drag the sidebar's right edge to widen it (from the
  400-unit default up to half the screen). The top button row re-spreads
  to fit, the output bar tracks the new width, and it is remembered per
  save.
- Fixed the docs page's stop icon: the atlas builder drew it one cell
  off from where the docs sprite table reads it.

## 1.0.1

First Thunderstore release. Links the repository and adds a screenshot
of the mod to the README.

## 1.0.0

First release.

- Sidebar file tree for the game's floating editor windows: one row per code
  file, grouped into collapsible folders, with search, run/stop, delete, and
  show/hide controls on each row.
- Real subdirectories: dotted file names become folders on disk and in the
  sidebar, and plain `import a.b` binds like Python, so `a.b.f()` works.
- Recursive, delete-aware external file watching: files created, changed,
  deleted, or renamed outside the game stay in sync.
- Per-window rename, hide buttons, and delete confirmation on the window
  chrome; windows can be docked and restored across sessions.
- Settings that ride the game's own options menu.
- In-game documentation page with illustrated controls.
- Smart indenting and completion for dotted imports in the code editor.

## Credits

- Font Awesome Free icons (Solid set) - [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
