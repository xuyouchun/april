# layout 语言 {#summary}

`layout` 在声明类型的地方声明 C 的结构体(struct)和联合体(union),并支持位域:`union Value { Int32 i; Single f; }`、`struct Flags { UInt32 mode : 3; }`。用它可以在 April 里写出一个 C 结构的内存布局(文件头、动态库的记录)。

名字:`layout`(名称)、`lay`(别名)、`System.Compiler.Languages.Layout`(全名)。语言是内置的:文件头写 `using language csharp; using language layout;`(文件本身的语言放在前面)即可,不需要别的引用。用 `april lang document layout` 阅读本文档。

## 快速开始 {#quickstart}

```text
import System;

using System;
using language csharp; using language layout;

union Value { Int32 i; Single f; Int64 l; }

struct Flags { UInt32 ready : 1; UInt32 mode : 3; UInt32 : 4; UInt32 count : 8; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Flags f = new Flags();
        f.mode = 5;
        Console.WriteLine(f.mode);              // 5
    }
}
```

## 声明 {#declarations}

```text
[特性] [public | internal | ...] [packed | align(n)] struct 名字 { 成员 }
[特性] [public | internal | ...] [packed | align(n)] union  名字 { 成员 }
```

- **struct** 的字段按声明顺序排列,每个字段按 C 编译器的方式对齐(`[StructLayout(LayoutKind.Sequential)]`)。`packed` 等于 `Pack = 1`,`align(n)` 等于 `Pack = n`(1、2、4、8 或 16)。
- **union** 的所有字段都在偏移 0(`[StructLayout(LayoutKind.Explicit)]` 加 `[FieldOffset(0)]`),大小等于最大字段的大小。
- 声明可以是文件、命名空间的项,也可以是类的成员。结果就是一个 April 的 struct,和用 `System.Runtime.InteropServices` 的特性手写的完全一样(见 `docs/struct-layout.md`):可以传给 C 函数,也可以用 `Ptr<T>` 读取。
- 字段是数字、枚举、`Ptr`、内联数组和同类的 struct:带布局的 struct 不能有引用(AP2118)。
- 字段的类型就是 C# 的类型名(`Int32`、`System.UInt8`、`Ptr<Int32>`、`Int32[4]`)。

## 成员 {#members}

| 成员 | 含义 |
|---|---|
| `Int32 a;` | 字段 |
| `Byte tag[4];` | 4 个元素的数组字段(内联数组) |
| `UInt32 mode : 3;` | 3 位的位域 |
| `UInt32 : 4;` | 4 位的填充(没有名字) |
| `Int32 : 0;` | 位单元的结束:下一个位域另起新单元 |
| `pad 4;` | 等同于 `UInt32 : 4;`:空出 4 位(类型取前一个位域的类型) |
| `next Int32;` | 等同于 `Int32 : 0;`:位单元的结束,用单词书写 |
| `union { ... } name;` `struct { ... } name;` | 嵌套类型,以及它的一个字段 |
| `union { ... };` `struct { ... };` | 匿名的:它的名字就是外层 struct 的名字(是转到字段 `__anonymousN` 的属性;数组要通过这个字段访问) |

## 位域 {#bits}

相同大小的字段的位依次排列,低位在前,放在一个*单元*(`UInt8`、`UInt16`、`UInt32` 或 `UInt64`)里:和 Windows 上 C 编译器的做法一致。大小不同的字段、放不下的字段和 `: 0` 会另起新单元。union 中的位域各自从自己单元的第 0 位开始。位域的类型是整数(或 `Boolean`);有符号类型按符号读出(`Int32 a : 3` 的范围是 -4 到 3);超过位数的值被截断。 写 `using language layout(abi: gcc);` 则 struct 改用 GCC 规则:连续位域的位不论类型都依次排列,字段不跨越自己类型的边界,`: 0` 对齐到自己类型的下一个边界,存储由这一串位域中最大类型的单元组成(这一串按从单元边界开始计算)。

位域是编译器生成的属性(`[BitField("单元", 起始位, 位数)]`,见 `System.Runtime.InteropServices.BitFieldAttribute`):可以赋值,可以用 `+=`、`++`,但不能作为 `ref` 或 `out` 传递,也没有地址。

## 错误 {#errors}

位域的类型不是整数,或位数超过类型,是 AP2117,在属性处报告。
