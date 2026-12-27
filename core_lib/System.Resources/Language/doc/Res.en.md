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
        public static Bitmap Logo { get; }     // made the first time it is read, then kept
        public static byte[] Blob { get; }
        public static String Hello { get; }
    }
}
```

The name of a resource has its first letter in upper case. The bitmap is one for all the readers (do not dispose it). The form language writes a resource as `@logo` (`image: @logo` is `Image = Resources.Logo`).

## Errors {#errors}

A mistake of the grammar is told at its place in the file. An error of C# in what the file makes is told at the line of the entry: the text that the language gives has the lines of the file.

## Limits {#limits}

- The data is in the text of the file: a big image makes a big file. Use the designer to add an image (it writes the base64 text, in lines).
- The kinds are `image`, `bytes` and `string`; there are no cultures yet (`Form1.form.zh.res` is the place of them).
