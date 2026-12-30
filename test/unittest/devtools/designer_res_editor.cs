/* EXPECT
empty 0 0 resources
add-image logo 1
shown logo 2 2
add-text hello 2
text hello "Hi "there""
second logo2 3
remove True 2
remove-none False
selected logo2
undo 3
missing-block True
add-file data bytes 1
file-size 5 5 bytes
replace True 3
rename True newname
rename-used False
rename-odd True string True
rename-keyword True True True
identifiers a|a_1|_1x|class_|Resources_|my_name|my_name_1|a_1_1
set-value True 7
export 3 True
tool True 11
columns 3 2
big-add True 3 True
big-text-lines True
multi 1 True 1
name-window  320 True
name-resize True True True True
menus item blank
clear-resource 2 True
copy-value True True
blank-click -1
split True True
column-drag True
column-fit True True
owner True
icons string bytes
multi-select True 2 2 2
ctrl-click 3 True
shift-click True True
select-all True
multi-menu 2
remove-many 2 True
undo-many True
res words False True True
string list 3 a "b" 2 ["x" "y z"]
*/

import System;
import System.Drawing;
import System.Forms;
import System.Resources;
import April.Ide.Core;
import April.Ide.Designer;
import April.DevTools.Languages;

using System;
using System.Collections;
using System.Drawing;
using System.IO;
using System.Forms;
using System.Forms.Platform;
using System.Resources;
using April.Ide.Core;
using April.Ide.Designer;
using April.DevTools.Languages;

// The editor of resources of a .res file: the list, the preview, and the edits (one step of the undo each) of the text of the document.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("res-editor", "null");

        String dir = Path.GetFullPath("april_res_editor_test");
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(dir + "/logo.png", Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAEUlEQVR4nGP4z8DwH4QZYAwAR8oH+WdZbrcAAAAASUVORK5CYII="));
        File.WriteAllText(dir + "/F.form.res", "resources F\n{\n}\n");

        Document document = Document.Open(dir + "/F.form.res");
        ResEditorView view = new ResEditorView(document);
        view.SetBounds(0, 0, 800, 500);
        view.LayoutChildren();
        Console.WriteLine("empty " + view.Names().Count + " " + view.File.Entries.Count + " " + view.Status.Substring(2));

        Console.WriteLine("add-image " + view.AddImage(dir + "/logo.png") + " " + view.Names().Count);
        Console.WriteLine("shown " + view.Selected + " " + view.Image!.Width + " " + view.Image.Height);
        Console.WriteLine("add-text " + view.AddText("hello", "Hi \"there\"") + " " + view.Names().Count);
        Console.WriteLine("text " + view.Selected + " \"" + view.Value + "\"");
        Console.WriteLine("second " + view.AddImage(dir + "/logo.png") + " " + view.Names().Count);
        Console.WriteLine("remove " + view.Remove("logo") + " " + view.Names().Count);
        Console.WriteLine("remove-none " + view.Remove("nothing"));
        Console.WriteLine("selected " + view.Selected);
        document.Buffer.Undo();
        Console.WriteLine("undo " + view.Names().Count);

        document.Buffer.Replace(0, document.Text.Length, "nothing here\n");
        Console.WriteLine("missing-block " + view.Status.Contains("no `resources`"));

        // a file of any kind is data (bytes)
        document.Buffer.Replace(0, document.Text.Length, "resources F\n{\n}\n");
        File.WriteAllBytes(dir + "/data.bin", new byte[] { 1, 2, 3, 4, 5 });
        String added = view.AddFile(dir + "/data.bin");
        Console.WriteLine("add-file " + added + " " + view.File.Find(added)!.Kind + " " + view.File.Entries.Count);
        Console.WriteLine("file-size " + view.File.Find(added)!.Size + " " + view.Info);
        File.WriteAllBytes(dir + "/data2.bin", new byte[] { 9, 8, 7 });
        Console.WriteLine("replace " + view.ReplaceFile(added, dir + "/data2.bin") + " " + view.File.Find(added)!.Size);
        view.AddText("hi", "x");
        Console.WriteLine("rename " + view.Rename("hi", "newname") + " " + view.Selected);
        Console.WriteLine("rename-used " + view.Rename("newname", added));
        Console.WriteLine("rename-odd " + view.Rename("newname", "my-name") + " " + view.File.Find("my-name")!.Kind + " " + view.File.Text.Contains("`my-name`"));
        Console.WriteLine("rename-keyword " + view.Rename("my-name", "image") + " " + view.File.Text.Contains("`image`") + " " + (view.File.Find("image") != null));
        view.Rename("image", "my-name");
        view.Rename("my-name", "newname");
        List<String> raw = new List<String>();
        raw.Add("a"); raw.Add("a"); raw.Add("1x"); raw.Add("class"); raw.Add("Resources"); raw.Add("my-name"); raw.Add("my_name"); raw.Add("a_1");
        List<String> ids = ResNames.Identifiers(raw);
        Console.WriteLine("identifiers " + String.Join("|", ids.ToArray()));
        Console.WriteLine("set-value " + view.SetValue("newname", "changed") + " " + view.Value.Length);
        view.Export(added, dir + "/out.bin");
        Console.WriteLine("export " + File.ReadAllBytes(dir + "/out.bin").Length + " " + view.Status.StartsWith("exported"));
        Console.WriteLine("tool " + (view.Tool.Count > 5) + " " + view.Tool.Count);
        Console.WriteLine("columns " + view.List.Columns.Count + " " + view.List.Items[0].SubItems.Count);

        // a file of 2 MB is added in a moment (the text was joined by `+=` before, which took minutes)
        byte[] big = new byte[2 * 1024 * 1024];
        for (int i = 0; i < big.Length; i++)
            big[i] = (byte)(i * 31 + (i >> 8));
        File.WriteAllBytes(dir + "/big.bin", big);
        long t0 = Environment.TickCount64;
        String bigName = view.AddFile(dir + "/big.bin");
        long took = Environment.TickCount64 - t0;
        Console.WriteLine("big-add " + (view.File.Find(bigName)!.Size == big.Length) + " " + view.File.Entries.Count + " " + (took < 20000));
        Console.WriteLine("big-text-lines " + (document.Text.Length > 2 * 1024 * 1024));

        // a text of many lines is one resource (the new lines are escaped in the file), and is read back as it was
        document.Buffer.Replace(0, document.Text.Length, "resources F\n{\n}\n");
        String many = "line1\nline \"2\" \\ end\r\n\ttab";
        view.AddText("multi", many);
        Console.WriteLine("multi " + view.File.Entries.Count + " " + (view.File.GetString("multi") == many) + " " + (view.Value.Replace("\r", "") == many.Replace("\r", "") ? 1 : 0));

        // the window that asks for a name has none by default, and a smallest size
        ResNameWindow ask = new ResNameWindow("Add a text", "", true);
        Console.WriteLine("name-window " + ask.NameText + " " + ask.MinimumSize.Width + " " + (ask.MinimumSize.Height > 100));

        // the controls of the window follow its size: the name and the text grow with the width, the text with the height, the button keeps its corner
        Application.Step(0);
        Rectangle name0 = ask.NameField.Bounds, text0 = ask.TextField.Bounds, ok0 = ask.OkButton.Bounds;
        Int32 askW = ask.Width, askH = ask.Height;
        PlatformEvent size = new PlatformEvent();
        size.Kind = EventKind.Resize; size.Window = ask.Handle; size.A = askW + 200; size.B = askH + 120;
        Host.PostEvent(size);
        Application.Step(0);
        Rectangle name1 = ask.NameField.Bounds, text1 = ask.TextField.Bounds, ok1 = ask.OkButton.Bounds;
        Console.WriteLine("name-resize " + (name1.Width == name0.Width + 200 && name1.Y == name0.Y) + " " + (text1.Width == text0.Width + 200 && text1.Height == text0.Height + 120)
            + " " + (ok1.X == ok0.X + 200 && ok1.Y == ok0.Y + 120) + " " + (ok1.Y + ok1.Height <= ask.GripBounds().Y + 3));

        // the menu of the list: one for an item, one for the empty part
        view.Select("multi");
        String itemKind = view.MenuKind;
        view.Select("nothing");
        Console.WriteLine("menus " + itemKind + " " + view.MenuKind);

        // the properties of a form that name a removed resource go
        String formText = "form F : Window\n{\n    PictureBox p (image: @logo, x: 1)\n    PictureBox q (image: @other)\n}\n";
        String cleared = FormRefs.ClearResource(formText, "logo", "");
        Console.WriteLine("clear-resource " + FormSyntax.Parse(cleared).Forms[0].Children.Count + " " + (cleared.IndexOf("@logo") < 0 && cleared.IndexOf("@other") > 0 && cleared.IndexOf("x: 1") > 0));

        // Copy Value: a text is copied as it is, data as base64
        view.AddText("note", "a\nb");
        String copiedText = view.CopyValue();
        Boolean textOk = copiedText == "a\nb" && System.Forms.Platform.Host.GetClipboardText() == "a\nb";
        view.Select("note");
        String addedFile = view.AddFile(dir + "/data.bin");
        Console.WriteLine("copy-value " + textOk + " " + (view.CopyValue() == Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5 })));

        // a click on the empty part of the list takes the selection away
        view.SetBounds(0, 0, 800, 500);
        view.LayoutChildren();
        view.List.SelectedIndex = 0;
        Control rowsView = view.List.Controls[0];
        rowsView.OnMouseDown(new MouseEvent(20, rowsView.Height - 5, System.Forms.Platform.MouseButton.Left, 1, System.Forms.Platform.Modifiers.None));
        Console.WriteLine("blank-click " + view.List.SelectedIndex);

        // the bar between the list and the preview: the list is the first part of the container
        Console.WriteLine("split " + (view.Split.SplitterDistance > 0) + " " + (view.Split.Panel1.Controls.Count == 1 && view.Split.Panel2.Controls.Count == 1));

        // the edge between two headers is dragged: the column gets wider by what the pointer moved
        ListView list = view.List;
        list.LayoutChildren();
        Int32 before = list.Columns[0].Width;
        Rectangle h0 = list.ColumnBounds(0);
        Int32 edge = h0.X + h0.Width;
        System.Forms.Platform.MouseButton left = System.Forms.Platform.MouseButton.Left;
        System.Forms.Platform.Modifiers none = System.Forms.Platform.Modifiers.None;
        list.OnMouseDown(new MouseEvent(edge, 3, left, 1, none));
        list.OnMouseMove(new MouseEvent(edge + 30, 3, left, 1, none));
        list.OnMouseUp(new MouseEvent(edge + 30, 3, left, 1, none));
        Console.WriteLine("column-drag " + (list.Columns[0].Width == before + 30));

        // a double click on the edge fits the column to its text
        Rectangle h1 = list.ColumnBounds(0);
        list.OnMouseDown(new MouseEvent(h1.X + h1.Width, 3, left, 2, none));
        Console.WriteLine("column-fit " + (list.Columns[0].Width == list.FitWidth(0)) + " " + (list.Columns[0].Width < before + 30));

        // the windows that the editor opens belong to its window
        Window host = new Window("host", 600, 400);
        ResNameWindow owned = new ResNameWindow("Add", "", true, host);
        Console.WriteLine("owner " + (owned.Owner == host));

        // an icon for each type (the kind is not a column)
        String iconKinds = "";
        for (int i = 0; i < list.Items.Count; i++)
        {
            String key = list.Items[i].ImageKey;
            if (iconKinds.IndexOf(key) < 0 && iconKinds.Length < 20)
                iconKinds += (iconKinds.Length > 0 ? " " : "") + key;
        }
        Console.WriteLine("icons " + iconKinds);

        // more than one item is selected: the list has MultiSelect, the editor knows the names, and the menu is the one of many
        list.SelectedIndex = 0;
        list.SetSelected(1, true);
        Console.WriteLine("multi-select " + list.MultiSelect + " " + list.SelectedCount + " " + view.SelectedNames().Count + " " + list.SelectedIndices.Count);

        // Ctrl+click turns an item, Shift+click takes a range, Ctrl+A all of them
        list.ItemClick(2, System.Forms.Platform.Modifiers.Control, false);
        Console.WriteLine("ctrl-click " + list.SelectedCount + " " + (list.IsSelected(0) && list.IsSelected(1) && list.IsSelected(2)));
        list.ItemClick(1, none, false);
        list.ItemClick(list.Items.Count - 1, System.Forms.Platform.Modifiers.Shift, false);
        Console.WriteLine("shift-click " + (list.SelectedCount == list.Items.Count - 1) + " " + (list.IsSelected(1) && !list.IsSelected(0)));
        list.SelectAll();
        Console.WriteLine("select-all " + (list.SelectedCount == list.Items.Count));

        // Delete takes out all the selected ones in one change
        list.SelectedIndex = 0;
        list.SetSelected(1, true);
        Int32 entries = view.File.Entries.Count;
        Int32 removed = view.RemoveSelected();
        Console.WriteLine("multi-menu " + removed);
        Console.WriteLine("remove-many " + removed + " " + (view.File.Entries.Count == entries - removed));
        view.Document.Buffer.Undo();
        view.Rebuild();
        Console.WriteLine("undo-many " + (view.File.Entries.Count == entries));

        // a name of a resource is a new one: the words of the text are not offered, the keywords are, and the lexer's words stay colored
        LanguageSupport resl = new ResSupport();
        String resText = "resources A { Text1 string \"x\" Te";
        CompletionResult resWords = CompletionProvider.Complete(resl, resText, resText.Length);
        CompletionResult resKeys = CompletionProvider.Complete(resl, "resources A { Text1 st", 22);
        Console.WriteLine("res words " + (resWords.Items.Count > 0 && resWords.Items[0].Text == "Text1") + " " + (resKeys.Items.Count > 0 && resKeys.Items[0].Text == "string") + " " + resl.TrustLexer);
        List<string> tx = StringLists.FromSource("[\"a\" \"a \\\"b\\\"\" \"\"]");
        List<string> again = StringLists.FromLines("x\ny z\n\n");
        Console.WriteLine("string list " + tx.Count + " " + tx[0] + " " + tx[1].Substring(2) + " " + again.Count + " " + StringLists.ToSource(again));
    }
}
