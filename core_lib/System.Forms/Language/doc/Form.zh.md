# form 语言 {#summary}

`form` 用一棵控件树描述窗口（或控件）的布局：控件的类型、名字、属性和事件。文件 `MainForm.form` 生成类 `MainForm` 的一部分；事件处理和类的其余部分写在同一个项目的 `MainForm.form.cs`（或 `.vb`）里，那是这个类的另一部分。编译器把文件翻译成创建控件的 C# 代码，所以运行时没有额外开销，也不用反射。

名字：`form`（名称）、`System.Forms.FormLanguage`（全名）。这门语言的文件扩展名是 `.form`；库只需要一行 `import System.Forms;`，项目的 `<files>` 里要有这些文件（`<path>*.form</path>`）。用 `april lang document form` 读这份文档，`--lang zh` 是中文版。

## 窗体 {#form}

```form
namespace Demo;                                 // 可选：本文件各个类所在的命名空间

form MainForm : Window                          // 类，以及它的基类
{
    title: "Settings"                           // 窗体自己的属性
    size: 480 x 320

    Panel top (dock: top, height: 40, padding: 8 4)       // 类型 [名字] ( 属性 ) { 子控件 }
    {
        Label (text: "Name:", dock: left)
        TextBox name (dock: fill, placeholder: "Your name")   // 有名字就生成字段 `name`
    }

    Button ok (text: "OK", dock: bottom, onClick: OkClicked)  // onX：事件 X，值是一个方法
}
```

类的另一部分用 C# 写，可以直接使用带名字的控件字段：

```csharp
namespace Demo;

public partial class MainForm
{
    void OkClicked() { Console.WriteLine(name.Text); Close(); }
}
```

一个文件里可以有多个 `form`。基类是 `Window` 的窗体会得到构造函数 `MainForm()`，它调用 `InitializeComponent()`，`title` 和 `size` 是基类构造函数的参数。基类是别的类（`Panel`，或你自己的控件）时，生成无参构造函数。窗体体内写 `constructor: manual`，表示构造函数由你自己写：只生成（公开的）`InitializeComponent()`，由你来调用。

## 节点 {#nodes}

节点就是一个控件：`类型 [名字] ( 属性 ) { 子控件 }`。必须有括号或大括号（里面什么也没有的控件写成 `Label ()`），否则类型后面的名字会被当成控件的名字。`类型` 是 C# 的类型（`Button`、`System.Forms.Panel`、你自己的控件）。有名字的节点在类里有同名字段，没有名字的只创建、不留字段。子控件按书写顺序加入父控件（这也是 dock 的顺序）。

逗号和分号当作空白，`//` 和 `/* */` 是注释。

## 属性 {#properties}

`键: 值`。键是 C# 属性名的首字母小写（`text` 是 `Text`，`backColor` 是 `BackColor`）；用点连接单词（`grid.row` 就是 `GridRow`，`gridRow` 也一样）。写在窗体体内的属性是窗体自己的属性。

| 值 | 例子 | 含义 |
|---|---|---|
| 文本 | `"Hello"` | `String`，转义同 C# |
| 数字 | `42`、`-3`、`1.5` | 数字；两个或四个数字是 `Thickness`（`8 4`：水平和垂直；`1 2 3 4`：左、上、右、下） |
| 尺寸 | `480 x 320` | `Size` |
| 颜色 | `#336699`、`#369`、`#80336699` | `Color`（3、6 或 8 位） |
| 列表 | `["A" "B" "C"]` | 数组 |
| 名字 | `top`、`left \| right`、`true`、`Dock.Top` | 属性对应的枚举值（`dock`、`anchor`、`orientation`、`textAlign`），否则原样当作名字（`true`、常量、带类型的名字） |
| 代码 | `{= Colors.Red =}` | 原样的 C# 代码 |
| 资源 | `@logo` | 窗体的 `res` 文件里的资源（`Resources.Logo`，见 res 语言） |

有些键不是属性：`width`、`height`、`x`、`y`（`SetSize`、`SetLocation`），`size: 480 x 320` 和 `bounds: x y width height`（`SetSize`、`SetBounds`），`items: [...]`（对每一项调用 `Add`，如 `ComboBox`），`selected`（`SelectedIndex`）。以 `on` 加大写字母开头的键是事件：`onClick: Handler` 即 `Click += Handler`，值是方法，也可以是代码里的 lambda：`onClick: {= () => Count++ =}`。

## 布局 {#layout}

`dock`、`anchor`、`margin`、`padding` 是所有控件都有的属性。`Grid` 有 `rows` 和 `columns`（`"auto *"`、`"30 * 2*"`），它的子控件写 `gridRow`、`gridColumn`、`gridRowSpan`、`gridColumnSpan`：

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

## 错误 {#errors}

语法错误会报在文件里的对应位置。文件生成的 C# 里的错误（控件没有这个属性、类型不认识）会报在 `.form` 文件里该节点或该属性所在的行：语言给出的文本保持了文件的行号。

## 限制 {#limits}

- 节点必须带 `( )` 或 `{ }`。
- 属性值不由语言检查，由 C# 编译器按属性类型检查（所以 `dock: top` 是 `System.Forms.Dock.Top`；上面四个之外的枚举值要连类型一起写）。
- 没有数据绑定。
