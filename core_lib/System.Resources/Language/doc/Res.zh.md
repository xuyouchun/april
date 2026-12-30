# res 语言 {#summary}

`res` 用文本记录一个类（通常是窗体）的资源：图片、字节数据和文字。文件 `Form1.form.res` 会生成类 `Form1` 的一部分，里面有嵌套类 `Resources`；代码用 `Resources.Logo` 读取资源。编译器把文件翻译成 C#，所以资源就在程序里，不需要另外携带文件。

名字：`res`（名称）、`System.Resources.ResLanguage`（全名）。这门语言的文件扩展名是 `.res`；库需要 `import System.Resources;`（图片用到 System.Drawing），项目的 `<files>` 里要有这些文件（`<path>*.res</path>`）。用 `april lang document res` 读这份文档，`--lang zh` 是中文版。

## 文件 {#file}

```res
namespace Demo;                                   // 可选

resources Form1                                   // 资源所属的类
{
    logo    image  base64 "iVBORw0KGgo..."        // PNG 或 BMP：Bitmap
                          "AAAB..."               // 连续的文本是同一段文本
    banner  image  hex    "424D3600"              // 十六进制
    blob    bytes  base64 "AAECAw=="              // 字节：byte[]
    hello   string "Hello"                        // 文字
}
```

条目是 `名字 种类 [编码] 数据`。种类有 `image`、`bytes`、`string`；编码有 `base64`（默认）和 `hex`；数据是一段或多段文本（`string` 种类的文本就是内容本身，转义同 C#）。图片的格式由开头的几个字节判断（PNG 或 BMP）。

## 生成的内容 {#made}

```csharp
public partial class Form1
{
    public static partial class Resources
    {
        public static Bitmap logo { get; }     // 第一次读取时生成，之后一直保留
        public static byte[] blob { get; }
        public static String hello { get; }

        public static ResourceItem? Get(String name);               // by the name in the file; null when there is none
        public static IEnumerable<ResourceItem> GetAll();           // all of them, in the order of the file
    }
}
```

资源名保持原样。代码里的名字由它生成：C# 名字里不能有的字符换成 `_`；以数字开头的名字，前面加 `_`；与关键字、`Resources`、`Get` 或 `GetAll` 相同的名字，后面加 `_`；如果两个资源生成的名字相同，第二个加 `_1`，第三个加 `_2`，依此类推。例如 `my-name` 是 `my_name`，`1st` 是 `_1st`，`class` 是 `class_`，第二个 `my_name` 是 `my_name_1`。

不是单词的名字（有 `-`、空格等），或与语言自己的词（`image`、`bytes`、`string`、`base64`、`hex`、`resources`、`namespace`）相同的名字，写在反引号里：``` `my-name` string "Hello" ```（里面用反斜杠转义反引号和反斜杠）。

`ResourceItem` 有 `Name`（文件里的名字）、`Variable`（代码里的名字）、`Kind`（`ResourceKind.String`、`Image` 或 `Bytes`）和 `Value`（String、Bitmap 或 byte[]）；值在第一次读取时才生成，与属性得到的是同一个对象。位图是所有读取者共用的一个对象（不要释放它）。form 语言用 `@logo` 引用资源（`image: @logo` 即 `Image = Resources.logo`），代码里的名字用同一条规则（引用得到的是名字相同的资源里的第一个）。

## 错误 {#errors}

语法错误会报在文件里的对应位置。文件生成的 C# 里的错误会报在该条目所在的行：语言给出的文本保持了文件的行号。

## 限制 {#limits}

- 数据就在文件的文本里：大图片会让文件很大。添加图片请用设计器（它会把 base64 文本按行写进来）。
- 种类只有 `image`、`bytes`、`string`；还没有多语言区域（`Form1.form.zh.res` 是预留的位置）。
