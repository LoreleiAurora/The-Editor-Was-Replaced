# Changelog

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
