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

# 运行单元测试（需先构建，并在仓库根目录准备好 System.apl）
ctest --test-dir build --output-on-failure

# 命令行：System.apl 默认包含（不要在命令行里写）
bin/april run hello.cs                      # JIT / native 构建（缓存）并运行；-i 解释器，-j 只用 JIT，-n 只用 native 可执行文件
bin/april run app.cs -- a "b c"            # -- 之后是程序的参数: Main(String[] args)；Main 返回 Int32 即退出码
                                            # 退出码: 0 成功，1 构建/程序失败，2 命令行错误，3 编译器内部错误，70 程序未捕获异常
bin/april build --native -o hello hello.cs # 生成可执行文件
bin/april build core_lib/System/System.project -o .   # 编译 System.apl

# 传统 Makefile 方式仍然可用
./make
```
