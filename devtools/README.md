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
    wizard/     April.Ide.Wizard           NewProjectWizard (File > New Project..., Ctrl+Shift+N): templates, name and place, languages
    output/     April.Ide.Output           OutputPanel (output and problems)
    shell/      April.Ide.Shell            IdeShell: the window, the menus, the commands, the status; ShellDialogs; GoToBar; SolutionCommands (open/close solution,
                                           the menus of the right button of the explorer, rebuild = clear the caches of the projects then build)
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

Run the IDE with `APRIL_EXE` set to the path of `april.exe` (or have `april` on the PATH): the checks, the build and the run use it.

While you write, the code is checked (800 ms after the typing stops, on open and on save, or F6): the errors are underlined, the message is the tip of the underline,
and they are listed in Problems. The texts that are not saved are given to the compiler as an overlay (`APRIL_OVERLAY`, see `april check`). "Auto check" is the
setting `editor.autoCheck`.

Keys: Ctrl+N/O/S/W, Ctrl+Shift+O (folder), Ctrl+Shift+S (save as), Ctrl+Alt+S (save all), Ctrl+F / Ctrl+H (find, replace), Ctrl+G (go to line), Ctrl+Space
(completion), Ctrl+B / Ctrl+J (explorer, output), Ctrl+Shift+F (find in files), F12 (go to definition), Ctrl+T (go to symbol), F6 (check), F7 (build), F5 (run).
Right click: the menu of the editor (undo, cut, copy, paste, select all) and of the explorer (new file or folder, rename, delete, refresh). The explorer shows the solution
(projects and their files) when the folder has projects: View > Solution View.

Go to definition and symbols are lexical (they know the shape of the declarations of C# and C, not what the names mean).

## Tests

`test/unittest/test_devtools.py` runs the programs of `test/unittest/devtools/` (null backend, built-in font) against the libraries built from the solutions.

## Notes for writing code here

* A program or project must `import` every assembly whose types it touches, also the ones that only come out of a property of another assembly
  (`document.Language` needs `import April.DevTools.Languages;`); without it the compiler stops with `assembly '0x...' not found`.
* `x!.Method();` as a statement does not compile (`the stack has 0 values`): take `x!` into a local first.
* An event of a base class is subscribed with `this.Event += ...` in a derived class.
* A read of a property that has no getter stops the compiler with an assert (`method != nullptr`).

## Semantic features (from the compiler)

`april check` writes what the names mean when the environment variable `APRIL_SYMBOLS` names a file (an object a line: kind, type,
signature, place, place of the declaration; and `{"kind":"members"}` lines for the name `__april_complete__` after a point).
The IDE uses it for: the tip of a name when the pointer rests on it, F12 (the declaration the compiler means; the lexical index is
the fallback), and the members after `.` (the compiler runs once with the marker, about half a second).

## Project files

A project file may say `<type>console|forms|library</type>` (forms: a native program has no console window) and
`<imports><import>System.Forms</import></imports>`: the assemblies that every file imports, so the sources have no `import` lines
(System is always there). `<usings>`, `<languages>` and `<packages>` (language packages) are in the project file too.

## Completion and the compiler in the IDE's process

The IDE does not start `april` to check the code while it is written: `april_cli.dll` has `april_session_run` (modules/april/april.cpp), and the IDE calls it with a
DllImport (`AprilSession`, devtools/common/processes). The texts of the editors are given in memory, the answer is the diagnostics and the symbol query as text. The
analyses run one at a time on a thread of their own; one that does not end in 30 s is given up. The interpreter of the languages that are written in April stays
between the analyses. When the library cannot be loaded (or `APRIL_IDE_PROCESS=1`), the process of `april check` is used with the same interface.

What can be written at a place (`CodeEditor.ContextRequest`, `CompletionContext`, `ContextCompletion`):

* the editor puts the name `__april_complete__` where the word starts and asks the compiler;
* where the grammar of a language does not take a name there, the analyzer tells what it takes: the tokens and the names of the rules (`{"kind":"expected","lang":"cs",...}`
  in the symbol query), for every language that has the place (the C# code, a `<%lq ...%>` block ...);
* a language that is written in April can add or take away: `Language.AdjustCompletion(String items)`;
* after a point the members of the type come as before; the lexical lists (keywords, type names, words of the text) are the base that the grammar chooses from;
* a space, `(`, `,`, `<`, `:` and `=` ask after 200 ms (`CodeEditor.ContextDelay`), Ctrl+Space asks at once.

Where a name is taken (the start of an expression, a statement) the grammar says nothing, and the lexical list is shown as it was. The rules of the grammar that stand for
kinds of things (`type`, `expression` ...) are mapped by their names (ContextCompletion); a rule that has a mark `[complete: type, name]` (a line before the `$rule:` in `text.src`/`common.src`; kinds `type`, `name`, `member`, `none`) is read by that mark first (the `as` of the expected item, `ExpectedItem.As`), and by its name only when it has none. The public rules of `common.src` are marked, a language marks its own the same way. A grammar that is wider than the language (the modifiers are one rule for members and for what is in a body) keeps accepting a word and says it is not offered: `[hide: abstract, override]` before a rule (the words are hidden in that rule and in the rules it takes, unless another place offers them), or `[complete: hidden]` for a whole rule; the later step reports the error. cs uses it for the typedef statement, the accessors, types, typedefs and the attribute type name. The mark can be in a named group too, `($__name: [hide: add, remove] $rule)` (a group without a name is flattened when the tree is made, so it cannot hold it). A hidden word also has no priority: when another rule (of any language) takes the same code, the reading that went through a hidden word loses, before the weights and the order of the languages (the tolerance of the leaf, `__leaf_less`).
