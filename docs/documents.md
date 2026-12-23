# 文档注释（/// <summary>）

类型、成员上的 `///` 注释是它们的文档。编译时收集，可以写进程序集（资源）或旁边的 XML 文件；IDE 等工具通过符号查询（`APRIL_SYMBOLS`）读到。

## 写法

```cs
/// <summary>Doubles a number.</summary>
/// <summary lang="zh">把数加倍。</summary>
/// <param name="k">The number to double.</param>
/// <returns>Twice <paramref name="k"/>.</returns>
public int Twice(int k) { ... }
```

- 标签：`summary`、`remarks`、`returns`、`value`、`example`、`param name=`、`typeparam name=`、`exception cref=`；行内 `see cref=`、`paramref`、`para`、`c`。
- 注释和声明之间可以有属性行（`[Obsolete]`）；有空行就不算它的注释。
- 没有标签的纯文字是 summary。
- 没有 `lang` 的部分是默认语言（英文）；`lang="zh"` 的部分是中文，读 `zh-CN` 时先找 `zh-cn`，再 `zh`，再默认语言（每个部分各自找）。

## 命令行

| 选项 | |
|---|---|
| `april build --doc none` | 默认，不生成 |
| `april build --doc embed` | 资源 `<程序集>.xmldoc`（默认语言）和 `<程序集>.xmldoc.<lang>`（其它语言），生成 System.apl 时用它 |
| `april build --doc xml` | 程序集旁的 `<名>.xml`、`<名>.<lang>.xml` |
| `--doc-lang <标签>` / 环境 `APRIL_DOC_LANG` | 读文档用的语言 |

`april check` 不写文档，但 IDE 的符号查询里总有（当前工程的注释在内存里收集）。

## 工程文件

```xml
<project>
    <doc>embed</doc>                       <!-- none | embed | xml；命令行的 --doc 优先 -->
    <docs>                                 <!-- 别人写的翻译文件 -->
        <doc><lang>fr</lang><path>docs/fr.xml</path></doc>
    </docs>
    ...
</project>
```

翻译文件的格式和生成的 xml 一样（`<doc><members><member name="id"><summary>…`），里面没有 `lang` 属性的部分算这个文件的语言。它的内容并进工程的文档；文件里有而代码里已经没有的 id（改名、删除了）报警告 AP4041，读不了的文件报 AP4040。

## 读别人的文档

程序集里的资源 `<名>.xmldoc[.lang]` 和程序集旁边的 `<名>.xml`、`<名>.<lang>.xml`（`--doc xml` 写的，或者别人写的翻译）都会读，同一部分后者盖住前者。

## 格式

```xml
<?xml version="1.0" encoding="utf-8"?>
<doc>
  <assembly><name>System</name></assembly>
  <members>
    <member name="M:Console.ReadLine()">
      <summary>…</summary>
    </member>
  </members>
</doc>
```

id：`T:`类型、`F:`字段、`P:`属性、`E:`事件、`M:`方法（构造函数是 `#ctor`），后面是类型的全名（`Type.to_full_name()`），方法和索引器再加 `(参数类型,参数类型)`，ref/out 参数后加 `&`。

## 代码

- `modules/docs/`（`april_docs.dll`，`include/modules/docs.h`）：文本的事——提取 `///`、XML 的读写、语言的选择、压成纯文本。不依赖编译器。
- `modules/compile/doc_support.cpp`（`include/modules/compile_docs.h`）：编译器的事——声明上的注释（`ast.cpp` 里五处 `doc_note_*`）、id、写进程序集（`doc_embed`、`doc_write_files`）、查询（`doc_find`）。
- `modules/core/assembly_reader.cpp`：加载程序集时把名字符合 `*.xmldoc[.lang]` 的资源留在 `assembly->resources`（别的资源不读）。
- `symbol_query.cpp`：`members` 记录里每项的 `doc`：`summary`、`params`、`returns`、`typeparams`、`value`、`remarks`、`exceptions`、`example`。

测试：`test/unittest/test_docs.py`。
