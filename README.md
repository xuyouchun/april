# A new language: April

文档地址：https://github.com/xuyouchun/april/wiki

核心算法：https://github.com/xuyouchun/april/wiki/Algorithms

源码导读：https://github.com/xuyouchun/april/wiki/Source-guidance

诊断信息（错误码 AP0001…、信息风格）：[docs/diagnostics.md](docs/diagnostics.md)，由 `tools/gen_diagnostics.py` 从源码生成

## 构建

依赖：g++ (C++20)、CMake ≥ 3.16、Python3、Boost (log/system/filesystem)。

```sh
# CMake（推荐）
cmake -B build -DCMAKE_BUILD_TYPE=Debug
cmake --build build -j        # 产物: bin/april，以及同目录的 april_base / april_compiler / april_runtime / april_exec / april_native 共享库
                              # (和 april_jit，找到 LLVM 时)；-DAPRIL_SHARED_MODULES=OFF 则全部静态链接进 april

# 运行单元测试（需先构建，并把 System.apl 放在 bin/lib/ 下）
ctest --test-dir build --output-on-failure

# 命令行：System.apl 默认包含（不要在命令行里写）
bin/april run hello.cs                      # JIT / native 构建（缓存）并运行；-i 解释器，-j 只用 JIT，-n 只用 native 可执行文件
bin/april run app.cs -- a "b c"            # -- 之后是程序的参数: Main(String[] args)；Main 返回 Int32 即退出码
                                            # 退出码: 0 成功，1 构建/程序失败，2 命令行错误，3 编译器内部错误，70 程序未捕获异常
bin/april build --native -o hello hello.cs # 生成可执行文件
bin/april build                             # 不给文件: 用当前目录里唯一的 .solution，否则唯一的 .project
bin/april check hello.cs                    # 只编译、报错，不写任何文件
bin/april dump xil -m Main hello.cs         # 看 xil（-m: 方法名包含的文字；给 .apl 则直接读程序集里的 xil，不编译）；dump ir [-o file.ll] 看 LLVM IR
bin/april dump meta hello.cs [--filter Foo]  # 看程序集元数据：类型、成员、属性、引用、资源；也可直接给 x.apl（含 System.apl）
bin/april env                               # april、System.apl、JIT、native 库、clang、缓存目录和 APRIL_* 变量
bin/april cache [list|path|clean [--older-than 天数]]   # 管理 run 的构建缓存
bin/april lang [list|check|info <语言>|document <语言>] [库.apl ...]   # 可嵌入的语言(<%名字 ... %>)：名字、详情、说明文档(--lang zh, --section id)；check 检查各语言声明的文档资源是否齐全
bin/april lang new <命名空间.类名> [--dir 目录] [--name 名字] [--kind dialect|csharp]   # 生成一个可用的语言项目(dialect，或 C# 写的 Language 类)：.dialect、.project、中英文档(标准章节)、带 EXPECT 的测试
bin/april lang translate|eval|tokens <语言> "<代码>" [库.apl ...] # 一个块的译文、运行结果、词法单元(--file 文件 或 -，--with "C# 语句"，--statement)
bin/april hello.cs -- a b                   # april run hello.cs 的简写 (第一个词是源文件/项目/程序集时)
bin/april check --diagnostics=json x.cs     # 错误写到 stderr；json: 每行一个对象 {level, code, message, file, line, column}
                                            # --color=auto|always|never (auto: stderr 是终端且没有 NO_COLOR)
bin/april run -Xgc-threshold=64K x.cs       # -X 名字[=值]: 调整编译器/运行时 (gc, gc-threshold, gc-stress, gc-poison, gc-spans,
                                            # xil-opt, no-xil-opt, verify-xil, xil-stats, dump-ir, cache, system)，等价于 APRIL_* 环境变量
bin/april build core_lib/System/System.project -c Release -o .   # 编译 System.apl（Release；工程里的 <doc>embed</doc> 把 /// 文档写进 apl）

# 传统 Makefile 方式仍然可用
./make
```
