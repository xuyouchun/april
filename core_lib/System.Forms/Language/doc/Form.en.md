# The language form {#summary}

`form` describes the layout of a window (or of a control) as a tree of controls: their types, names, properties and events. A file `MainForm.form` makes a part of the class `MainForm`; the code of the events and the rest of the class is in a file of the same project, `MainForm.form.cs` (or `.vb`), that is the other part of it. The compiler turns the file into C# that makes the controls, so there is no run time cost and no reflection.

Names: `form` (the name), `System.Forms.FormLanguage` (the full name). The files of the language are the ones with the extension `.form`; the library needs one line, `import System.Forms;`, and the project has the files in its `<files>` (`<path>*.form</path>`). Read this document with `april lang document form`; `--lang zh` is the Chinese one.

## A form {#form}

```form
namespace Demo;                                 // optional: the namespace of the classes of the file

form MainForm : Window                          // the class, and the class that it derives from
{
    title: "Settings"                           // the properties of the form itself
    size: 480 x 320

    Panel top (dock: top, height: 40, padding: 8 4)       // Type [name] ( properties ) { children }
    {
        Label (text: "Name:", dock: left)
        TextBox name (dock: fill, placeholder: "Your name")   // a name makes a field: `name`
    }

    Button ok (text: "OK", dock: bottom, onClick: OkClicked)  // onX: the event X, the value is a method
}
```

The other part of the class is written in C#, and sees the fields of the named controls:

```csharp
namespace Demo;

public partial class MainForm
{
    void OkClicked() { Console.WriteLine(name.Text); Close(); }
}
```

A file can have more than one `form`. A form that derives from `Window` gets a constructor `MainForm()` that calls `InitializeComponent()`, and the `title` and the `size` are the arguments of the base constructor. A form of another class (a `Panel`, a control of your own) gets the constructor without arguments. `constructor: manual` in the body of the form says that the constructor is yours: only `InitializeComponent()` (public) is made, and you call it.

## Nodes {#nodes}

A node is a control: `Type [name] ( properties ) { children }`. It needs the brackets or the braces (a control with nothing in it is `Label ()`), because a name after the type would be read as the name of the control. `Type` is a type of C# (`Button`, `System.Forms.Panel`, a control of your own). A node with a name has a field of that name in the class; the others are only made. The children are put in the control in the order that they are written (it is the order of the docks).

The commas and the semicolons are blanks, and `//` and `/* */` are comments.

## Properties {#properties}

`key: value`. The key is the name of the property of C# with its first letter in lower case (`text` is `Text`, `backColor` is `BackColor`); a point joins words (`grid.row` is `GridRow`; `gridRow` is the same). The properties that are written in the body of the form are the ones of the form itself.

| value | example | what it is |
|---|---|---|
| text | `"Hello"` | a `String`, with the escapes of C# |
| number | `42`, `-3`, `1.5` | a number; two or four numbers are a `Thickness` (`8 4`: horizontal and vertical; `1 2 3 4`: left, top, right, bottom) |
| size | `480 x 320` | a `Size` |
| color | `#336699`, `#369`, `#80336699` | a `Color` (3, 6 or 8 digits) |
| list | `["A" "B" "C"]` | an array |
| name | `top`, `left \| right`, `true`, `Dock.Top` | the value of an enum of the property (`dock`, `anchor`, `orientation`, `textAlign`), else the name as it is (`true`, a constant, a name with its type) |
| code | `{= Colors.Red =}` | C# code, as it is |
| resource | `@logo` | a resource of the `res` file of the form (`Resources.logo`, see the language `res`) |

Some keys are not properties: `width`, `height`, `x` and `y` (`SetSize`, `SetLocation`), `size: 480 x 320` and `bounds: x y width height` (`SetSize`, `SetBounds`), `items: [...]` (a call of `Add` for each item, as `ComboBox` has), `selected` (`SelectedIndex`). The keys that start with `on` and a capital letter are events: `onClick: Handler` is `Click += Handler`, and the value is a method, or a lambda in a code: `onClick: {= () => Count++ =}`.

## Layout {#layout}

`dock`, `anchor`, `margin` and `padding` are properties of every control. A `Grid` has `rows` and `columns` (`"auto *"`, `"30 * 2*"`) and its children say `gridRow`, `gridColumn`, `gridRowSpan`, `gridColumnSpan`:

```form
form Dialog : Window
{
    Grid (dock: fill, columns: "auto *", rows: "auto auto *")
    {
        Label (text: "Name:", gridRow: 0)
        TextBox name (gridRow: 0, gridColumn: 1)
        Label (text: "Notes:", gridRow: 1)
        TextBox notes (gridRow: 1, gridColumn: 1, multiline: true)
    }
}
```

## Errors {#errors}

A mistake of the grammar is told at its place in the file. A mistake of C# in what the file makes (a property that the control does not have, a type that is not known) is told at the line of the node or the property in the `.form` file: the text that the language gives has the lines of the file.

## Limits {#limits}

- A node needs `( )` or `{ }`.
- The value of a property is not checked by the language: the compiler of C# checks it for the type of the property (so `dock: Top` is `System.Forms.Dock.Top`, and a value of an enum that is not one of the four above is written with its type).
- There is no data binding.
