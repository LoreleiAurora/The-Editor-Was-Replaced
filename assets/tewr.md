## The Editor Was Replaced

This mod enhances the game's floating file windows with a sidebar on the
left edge of the screen. This page explains everything it adds, button
by button.

## The File Tree

Each of your files is a row in the tree; folders group related files
together and start collapsed.

<sprite name="tewr-folder"> **Folders** - Click a folder row to expand or collapse it.
<sprite name="tewr-chevron-right"> **Folder Folder** - Sits on every folder row: pointing right while the folder is
closed, rotating down once it is open.
<sprite name="tewr-run"> **Run** - Runs the file's program, even while its window is closed - keep the
screen clean and still run it.
<sprite name="tewr-stop"> **Stop** - While code runs, the run button becomes the red stop button; click
it again to stop, even if the game is paused between steps.
<sprite name="tewr-trash"> **Delete** - Opens the game's own delete confirmation and removes the file from
the save. Hidden until you enable "show delete buttons" in the options.

Open files have a brighter row, closed files are dimmed. Closing a file
does not delete it - it stays in the tree.

Drag the sidebar's right edge to widen it; the tree, the search box and
the button row re-flow to fit, and the width is remembered per save.

## The Top Button Row

Six buttons sit above the list, right below the game's resource bar.
From right to left:

<sprite name="tewr-search"> **Search** - Shows or hides the search box below the button row.
<sprite name="tewr-plus"> **New file** - Adds a new code window with a generated name, through the game's own add-window
flow.
<sprite name="tewr-caret-down"> **Expand all** - Opens every folder in the tree at once.
<sprite name="tewr-caret-up"> **Collapse all** - Folds every folder back up.
<sprite name="tewr-xmark"> **Close all windows** - Hides every open file window in one click.
<sprite name="tewr-rotate"> **Refresh** - Rescans the save directory by hand: external changes reappear, new files get
windows, stale files clean up.

## Search

Click the search box - or press the focus-search keybind (Ctrl+K by
default) - and type part of a name to filter the tree. While the box
holds text, Escape clears it first instead of opening the pause menu.
The search button on the top row shows or hides the box entirely.

## The Output Bar

The game's output page became a console bar pinned to the bottom edge of
the screen, beside the sidebar. Everything your programs print lands
here, plus the game's warnings and errors - newest at the bottom, just
like a browser console.

<sprite name="tewr-terminal"> **Output** - The strip at the bottom is always there. Click it - or the
game's warning icon - to expand the console. While collapsed, a red dot
on the strip marks new output. The docs links that used to open the
game's output page expand the console too.
<sprite name="tewr-trash"> **Clear** - Empties the output log.
<sprite name="tewr-caret-up"> **Expand** - Grows the console out of the strip; once expanded the
same button folds it back down.

The strip also has two console helpers:

**Open output.txt** - Opens the console's log file, output.txt, in your
system text editor. It lives next to the save folder and also holds
every line since the last time the log was cleared - even lines that
have already scrolled out of the console.

**Preserve output** - Normally the console empties when a script starts.
With the checkbox ticked, the log keeps growing across runs, like
Chrome's "preserve log". The choice is remembered per save.

Drag the bar's top edge to resize it, and scroll inside it with the mouse
wheel. The console remembers its size and expanded state per save. Press
the toggle-output keybind (Ctrl+J by default) to show or hide it.

## Files On Disk

Folder names are part of the file name, separated by dots: renaming a
file to utils.helpers moves it into a folder named utils. The same
folder appears in the save directory as a real subdirectory, so your
external editor sees a normal project layout. To use code from a file
inside a folder, import it by its dotted path and call through it,
just like Python:

import utils.helpers

utils.helpers.clamp(value, 0, 100)

The `from` form works too: `from utils.helpers import clamp`.

The save folder is a plain folder of Python files - edit them with any
editor or tool. Changes are pushed into the open windows, new files
appear in the tree automatically, deleted files close their windows,
and renamed files close the window under its old name.

## Settings

The game's options menu has a "The Editor Was Replaced" tab:

**Hide default file windows** - On by default: new floating file
windows stay hidden and fold into the sidebar instead.

**Focus sidebar search** - The keybind that jumps straight to the search
box; Ctrl+K by default.

**Toggle output bar** - The keybind that expands or collapses the output
console; Ctrl+J by default.

**Output scrollback** - How many output lines the console keeps before
dropping the oldest: 10 to 5000, 100 by default.

**Console font** - The monospaced face the output console renders in.
Recommended fonts come bundled and render identically on every system:
FiraCode (default), JetBrains Mono, Cascadia Mono, IBM Plex Mono, and
Noto Mono. Below the separator, every monospaced font installed on
this machine is offered too - the mod reads font files directly, so a
missing system font simply falls back to FiraCode.

**Editor font** - The same choice, for the builtin editor windows that
render your code. Applies to every open editor window immediately;
newly opened windows pick it up too.

**Sidebar indent** - How far the tree indents per folder: 2 spaces, 4
spaces, or tab.

**Show file paths** - Shows full dotted paths on file rows instead of
bare names. Off by default.

**Show delete buttons** - Shows the delete button on file rows. Off by
default.

**Code indent** - What the editor inserts when indenting: 2 spaces, 4
spaces, or tab. In 2-space mode the editor also handles multi-line
indent and unindent, and converts any typed tabs.

## Troubleshooting

If windows are docked together, hiding the parent window also hides the
windows docked into it, even though the sidebar lists them as open.
Show the parent again to bring the whole stack back.

If something behaves oddly, use the refresh button to rescan the save
directory. The game's own docs stay available from the i button; this
page is always one click away in General Info.

[Back to the docs home](docs/home.md)
