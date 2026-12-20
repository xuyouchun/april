# devtools

Programs for developers, written in April: the IDE (`ide/`) and the libraries that it and other tools share (`common/`).

```
devtools/
  common/                         Common.solution
    languages/  April.DevTools.Languages   Token, Lexer (a line at a time, with a state), the languages by extension, the completion
    workspace/  April.DevTools.Workspace   PathUtil, .project and .solution files, the file tree, the recent list
    settings/   April.DevTools.Settings    SettingsStore (JSON), KeyGesture / KeyBindings, ColorScheme (light, dark)
    processes/  April.DevTools.Processes   ToolRunner (runs a program, gives its lines), AprilTool, the diagnostics of the compiler
    controls/   April.DevTools.Controls    CodeEditor, FindBar, FileTreeView, OutputView, TextSearch
  ide/                            Ide.solution (the five projects of common first)
    core/       April.Ide.Core             Document, DocumentManager, CommandRegistry, WorkspaceModel, BuildService, IdeOptions (no window)
    editor/     April.Ide.Editor           DocumentView (find bar + editor), EditorTabs
    explorer/   April.Ide.Explorer         ExplorerPanel
    output/     April.Ide.Output           OutputPanel (output and problems)
    shell/      April.Ide.Shell            IdeShell: the window, the menus, the commands, the status; ShellDialogs; GoToBar
    app/        April.Ide                  Program.Main: the executable april-ide
```

## Build

Both solutions need System.Drawing.apl and System.Forms.apl (in `bin/lib`), given on the command line:

```
april build devtools/ide/Ide.solution bin/lib/System.Drawing.apl bin/lib/System.Forms.apl -o bin/devtools
april build --native devtools/ide/Ide.solution bin/lib/System.Drawing.apl bin/lib/System.Forms.apl -o bin/devtools/april-ide.exe
```

The outputs go to `bin/devtools/` (not `bin/lib/`).

## Run

`april-ide [folder or file ...]`; without arguments the folder and the files of the last session are opened. The settings are in `~/.april-ide/settings.json`
(`theme`, `editor.*`, `keys`: `{ "file.save": "Ctrl+Alt+S" }`, the session and the recent lists).

Keys: Ctrl+N/O/S/W, Ctrl+Shift+O (folder), Ctrl+Shift+S (save as), Ctrl+Alt+S (save all), Ctrl+F / Ctrl+H (find, replace), Ctrl+G (go to line), Ctrl+Space
(completion), Ctrl+B / Ctrl+J (explorer, output), F7 (build), F5 (run).

## Tests

`test/unittest/test_devtools.py` runs the programs of `test/unittest/devtools/` (null backend, built-in font) against the libraries built from the solutions.

## Notes for writing code here

* A program or project must `import` every assembly whose types it touches, also the ones that only come out of a property of another assembly
  (`document.Language` needs `import April.DevTools.Languages;`); without it the compiler stops with `assembly '0x...' not found`.
* `x!.Method();` as a statement does not compile (`the stack has 0 values`): take `x!` into a local first.
* An event of a base class is subscribed with `this.Event += ...` in a derived class.
* A read of a property that has no getter stops the compiler with an assert (`method != nullptr`).
