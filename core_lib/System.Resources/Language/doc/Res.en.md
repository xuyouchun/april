# The language res {#summary}

`res` writes the resources of a class (usually of a form) as text: images, bytes and texts. A file `Form1.form.res` makes a part of the class `Form1` with a nested class `Resources`; the code reads a resource as `Resources.Logo`. The text of the file is made into C# by the compiler, so the resources are in the program, with no file to carry.

Names: `res` (the name), `System.Resources.ResLanguage` (the full name). The files of the language have the extension `.res`; the library needs `import System.Resources;` (it uses System.Drawing for the images), and the project has the files in its `<files>` (`<path>*.res</path>`). Read this document with `april lang document res`; `--lang zh` is the Chinese one.

## A file {#file}

```res
namespace Demo;                                   // optional

resources Form1                                   // the class that the resources belong to
{
    logo    image  base64 "iVBORw0KGgo..."        // a PNG or a BMP: a Bitmap
                          "AAAB..."               // texts that follow each other are one text
    banner  image  hex    "424D3600"              // hex digits
    blob    bytes  base64 "AAECAw=="              // bytes: a byte[]
    hello   string "Hello"                        // a text
}
```

An entry is `name kind [encoding] data`. The kinds are `image`, `bytes` and `string`; the encodings are `base64` (the default) and `hex`; the data is one or more texts (a text of `string` is the text itself, with the escapes of C#). The format of an image is found by its first bytes (PNG or BMP).

## What it makes {#made}

```csharp
public partial class Form1
{
    public static partial class Resources
    {
        public static Bitmap logo { get; }     // made the first time it is read, then kept
        public static byte[] blob { get; }
        public static String hello { get; }

        public static ResourceItem? Get(String name);               // by the name in the file; null when there is none
        public static IEnumerable<ResourceItem> GetAll();           // all of them, in the order of the file
    }
}
```

The name of a resource stays as it is written. The name in the code is made from it: a character that a name of C# cannot have becomes `_`; a name that begins with a digit gets `_` before it; a name that is a keyword, or `Resources`, `Get`, `GetAll`, gets `_` after it; and when two resources come out with the same name in the code, the second one gets `_1`, the third `_2`, and so on. So `my-name` is `my_name`, `1st` is `_1st`, `class` is `class_`, and a second `my_name` is `my_name_1`.

A name that is not a word (it has a `-`, a blank...), or is a word of the language (`image`, `bytes`, `string`, `base64`, `hex`, `resources`, `namespace`), is written between backticks: ``` `my-name` string "Hello" ``` (a backslash escapes a backtick or a backslash in it).

`ResourceItem` has `Name` (as in the file), `Variable` (the name in the code), `Kind` (`ResourceKind.String`, `Image` or `Bytes`) and `Value` (a String, a Bitmap or a byte[]); the value is made when it is first read, and it is the same object that the property gives. The bitmap is one for all the readers (do not dispose it). The form language writes a resource as `@logo` (`image: @logo` is `Image = Resources.logo`); it uses the same rule for the name in the code (a reference gives the first of the resources that came out equal).

## Errors {#errors}

A mistake of the grammar is told at its place in the file. An error of C# in what the file makes is told at the line of the entry: the text that the language gives has the lines of the file.

## Limits {#limits}

- The data is in the text of the file: a big image makes a big file. Use the designer to add an image (it writes the base64 text, in lines).
- The kinds are `image`, `bytes` and `string`; there are no cultures yet (`Form1.form.zh.res` is the place of them).
