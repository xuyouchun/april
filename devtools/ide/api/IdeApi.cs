/*
 *  April.Ide.Api.dll
 *
 *  What the IDE offers to its plugins, and what a plugin is. A plugin is an assembly (an apl) in the folder `plugins` of the IDE (bin/devtools/plugins) with a file
 *  `Name.plugin` that has one line, "File.apl:ClassName": the class derives from IdePlugin and has a constructor without parameters. The IDE loads it when it starts
 *  (Assembly.Load) and calls Start with the host. The interfaces are small and use the types of the language only, so that a plugin does not depend on the
 *  libraries of the IDE: they can change without a plugin to be built again.
 */

using System;

public interface IIdeHost
{
    // The version of this interface: a plugin can refuse a host that is older than the one it was written for.
    Int32 ApiVersion { get; }

    // The text of the status bar.
    void ShowMessage(String text);

    // The full path of the file of the active document; "" when there is none.
    String ActiveFile { get; }

    // The folder of the open solution or folder; "" when there is none.
    String WorkspaceFolder { get; }

    // Opens a file in the editor that its kind opens by default (a form: the designer).
    void OpenFile(String path);

    // Opens a file in a kind of editor: "code" is the text, the others are what libraries add ("form.designer", "res.editor").
    void OpenFileAs(String path, String editor);

    // Shows the properties and the events of any object in the Properties window (an object of the plugin: it is edited there). onEvent is told the name of an event
    // when the user presses its button.
    void ShowProperties(Object target, String title, Action<String> onEvent);

    // A command of the menu "Plugins" (the id is unique: "myplugin.doSomething").
    void AddCommand(String id, String title, Action run);
}

public abstract class IdePlugin
{
    public const Int32 CurrentApiVersion = 1;

    public abstract String Name { get; }

    // Called once, when the IDE has started.
    public abstract void Start(IIdeHost host);
}
