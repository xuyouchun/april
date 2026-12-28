#! /usr/bin/python

# Tests of the command line: `april run` builds the program native in the directory of the
# builds (APRIL_CACHE) and builds it again only when something has changed; System.apl is
# not given; `april build --native` makes an executable; `april native` is gone.

import os
import shutil
import subprocess
import sys

import pytest

import common


def _april():
    path = common.get_april_path()
    return path + ".exe" if sys.platform == "win32" else path


def _libs_dir():
    candidates = [os.environ.get("APRIL_LIBS"),
                  common.get_absolute_path("build"),
                  common.get_absolute_path("libs")]

    for path in candidates:
        if path and os.path.isfile(os.path.join(path, "libnative.a")):
            return path

    return None


def _native_available():
    clang = os.environ.get("CLANG") or shutil.which("clang++")
    return clang is not None and _libs_dir() is not None


def _jit_available():
    name = "april_jit.dll" if sys.platform == "win32" else "libapril_jit.so"
    return os.path.isfile(os.path.join(os.path.dirname(_april()), name))


# `april run` is native with the JIT (LLVM), or with clang; the executables need clang.
native = pytest.mark.skipif(not (_native_available() or _jit_available()),
                            reason="neither the JIT (april_jit) nor clang++ and libnative.a")
clang = pytest.mark.skipif(not _native_available(), reason="clang++ or libnative.a not found")

PROGRAM = """import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(%d);
    }
}
"""


def _april_run(args, cache, cwd, env_extra=None):
    env = dict(os.environ)
    env["APRIL_CACHE"] = str(cache)
    env.update(env_extra or {})

    return subprocess.run([_april()] + args, cwd=str(cwd), env=env,
                          stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          universal_newlines=True, errors="replace")


def _entries(cache):
    # The builds (`objects` has the object files that the builds share).
    return sorted(p.name for p in cache.iterdir() if p.is_dir() and p.name not in ("objects", "units")) if cache.exists() else []


def _write(path, value):
    path.write_text(PROGRAM % value)


@native
def test_run_is_native_and_cached(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 41)

    r = _april_run(["run", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "41", r.stdout

    entries = _entries(cache)
    assert len(entries) == 1

    # The program is in the build (the object file of the JIT, or the executable): a second run
    # uses it.
    entry = cache / entries[0]
    if (entry / "program.objects").is_file():
        # (the first line is `#<the units of the build>`, the others are the object files)
        exe = [l for l in (entry / "program.objects").read_text().splitlines() if l and not l.startswith("#")][0]
    else:
        exe = (entry / "native.txt").read_text().strip()

    assert os.path.isfile(exe)
    stamp = os.path.getmtime(exe)

    r = _april_run(["run", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "41", r.stdout
    assert _entries(cache) == entries
    assert os.path.getmtime(exe) == stamp

    # A change of the source makes a new build.
    _write(source, 42)
    r = _april_run(["run", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "42", r.stdout
    assert len(_entries(cache)) == 2


def test_run_interpret(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 7)

    r = _april_run(["run", "--interpret", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "7", r.stdout

    # Only the assemblies were built.
    entry = cache / _entries(cache)[0]
    assert not (entry / "native.txt").exists()
    assert not (entry / "program.objects").exists()

    # The assemblies are not written to the current directory.
    assert not list(tmp_path.glob("*.apl"))


def test_system_assembly_is_not_given(tmp_path):
    source = tmp_path / "main.cs"
    _write(source, 1)

    system_apl = common.get_absolute_path("System.apl")
    r = _april_run(["run", "--interpret", str(source), system_apl], tmp_path / "cache", tmp_path)

    assert r.returncode == 1
    assert "cannot be specified" in r.stdout


def test_exit_code(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    source.write_text(PROGRAM.replace("Console.WriteLine(%d);", "throw new OverflowException();")
                      % ())

    r = _april_run(["run", "--interpret", str(source)], cache, tmp_path)
    assert r.returncode != 0


def test_native_command_is_gone(tmp_path):
    r = _april_run(["native"], tmp_path / "cache", tmp_path)

    # A mistake of the command line ends with 2.
    assert r.returncode == 2
    assert "unknown command" in r.stdout


def test_compile_command_was_renamed(tmp_path):
    r = _april_run(["compile", "x.cs"], tmp_path / "cache", tmp_path)

    assert r.returncode == 2
    assert "renamed to build" in r.stdout


def test_help_and_version(tmp_path):
    cache = tmp_path / "cache"

    # The help is not a mistake.
    for args in ([], ["-h"], ["--help"], ["help"]):
        r = _april_run(args, cache, tmp_path)
        assert r.returncode == 0 and "The commands are" in r.stdout, (args, r.stdout)

    for args in (["run", "-h"], ["run", "--help"], ["help", "run"]):
        r = _april_run(args, cache, tmp_path)
        assert r.returncode == 0 and "--interpret" in r.stdout and "--jit" in r.stdout, (args, r.stdout)

    r = _april_run(["help", "build"], cache, tmp_path)
    assert r.returncode == 0 and "--output" in r.stdout and "--native" in r.stdout, r.stdout

    r = _april_run(["help", "nothing"], cache, tmp_path)
    assert r.returncode == 2 and "unknown command" in r.stdout

    r1 = _april_run(["version"], cache, tmp_path)
    r2 = _april_run(["-V"], cache, tmp_path)
    r3 = _april_run(["--version"], cache, tmp_path)
    assert r1.returncode == r2.returncode == r3.returncode == 0
    assert r1.stdout == r2.stdout == r3.stdout and r1.stdout.strip()


def test_usage_errors_end_with_2(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 1)

    # No source file.
    r = _april_run(["run"], cache, tmp_path)
    assert r.returncode == 2 and "source files missing" in r.stdout

    # An option that does not exist.
    r = _april_run(["run", "--nothing", str(source)], cache, tmp_path)
    assert r.returncode == 2

    # The ways to run exclude each other.
    for args in (["-i", "-j"], ["--jit", "--native"], ["-n", "--interpret"]):
        r = _april_run(["run"] + args + [str(source)], cache, tmp_path)
        assert r.returncode == 2 and "cannot be used together" in r.stdout, (args, r.stdout)

    # The arguments of the program follow `--` in `run` only.
    r = _april_run(["build", str(source), "--", "x"], cache, tmp_path)
    assert r.returncode == 2 and "run" in r.stdout


def test_run_interpret_short_option_and_separator(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 5)

    r = _april_run(["run", "-i", str(source), "--", "--flag", "a b"], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip().endswith("5"), r.stdout


ARGS_PROGRAM = """import System;

using System;

class Program
{
    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        for (Int32 k = 0; k < args.Length; k++)
            Console.WriteLine("[" + args[k] + "]");

        Console.WriteLine("words " + Environment.GetCommandLineArgs().Length);
        return args.Length + 1;
    }
}
"""


def _modes():
    modes = ["--interpret"]
    if _jit_available():
        modes.append("--jit")
    if _native_available():
        modes.append("--native")

    return modes


def test_program_arguments_and_exit_code(tmp_path):
    source = tmp_path / "args.cs"
    cache = tmp_path / "cache"
    source.write_text(ARGS_PROGRAM)

    # What follows `--` is for the program; its result is the exit code, in every way to run it.
    for mode in _modes():
        r = _april_run(["run", mode, str(source), "--", "a", "b c", "--flag"], cache, tmp_path)
        assert r.returncode == 4, (mode, r.returncode, r.stdout)
        assert r.stdout.split() == ["[a]", "[b", "c]", "[--flag]", "words", "4"], (mode, r.stdout)

        r = _april_run(["run", mode, str(source)], cache, tmp_path)
        assert r.returncode == 1 and "words 1" in r.stdout, (mode, r.stdout)


def test_uncaught_exception_exit_code(tmp_path):
    source = tmp_path / "boom.cs"
    cache = tmp_path / "cache"
    source.write_text(PROGRAM.replace("Console.WriteLine(%d);", "throw new OverflowException();") % ())

    for mode in _modes():
        r = _april_run(["run", mode, str(source)], cache, tmp_path)
        assert r.returncode == 70, (mode, r.returncode, r.stdout)


def test_check(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 1)

    # Nothing is written: no assemblies, no build in the cache.
    r = _april_run(["check", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "", r.stdout
    assert not list(tmp_path.glob("*.apl"))
    assert _entries(cache) == []

    # A mistake of the program is reported, and the exit code is 1.
    bad = tmp_path / "bad.cs"
    bad.write_text(PROGRAM.replace("Console.WriteLine(%d);", "Int32 x = \"text\";") % ())
    r = _april_run(["check", str(bad)], cache, tmp_path)
    assert r.returncode == 1 and "error" in r.stdout, r.stdout


def test_check_a_field_of_a_wrong_type(tmp_path):
    # The initial value of a field is checked, it does not crash the compiler.
    bad = tmp_path / "field.cs"
    bad.write_text('using System;\nclass P { Int32 x = "a"; static void Main() { } }\n')
    r = _april_run(["check", str(bad)], tmp_path / "cache", tmp_path)
    assert r.returncode == 1 and "AP5302" in r.stdout, r.stdout + r.stderr


def test_dump(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 1)

    r = _april_run(["dump", "xil", "--method", "Main", str(source)], cache, tmp_path)
    assert r.returncode == 0 and "Main()" in r.stdout and "ret" in r.stdout, r.stdout

    r = _april_run(["dump", "ir", str(source)], cache, tmp_path)
    assert r.returncode == 0 and "define" in r.stdout and "@main" in r.stdout, r.stdout[:200]

    out = tmp_path / "program.ll"
    r = _april_run(["dump", "ir", "-o", str(out), str(source)], cache, tmp_path)
    assert r.returncode == 0 and "@main" in out.read_text(), r.stdout

    r = _april_run(["dump", str(source)], cache, tmp_path)
    assert r.returncode == 2

    r = _april_run(["dump", "frob", str(source)], cache, tmp_path)
    assert r.returncode == 2 and "ir, xil, meta, verify or debug" in r.stdout


META_PROGRAM = """import System;
using System;

class Box<T>
{
    public T value;
}

class Shape
{
    public Int32 sides;
    public String Name { get; set; }

    public Int32 Area(Int32 scale, ref Int32 extra) { return sides * scale + extra; }

    [EntryPoint]
    public static Int32 Main(String[] args) { return 0; }
}
"""


def test_optimize_level_attached(tmp_path):
    # -O1 is the same as -O 1 and --optimize=1: the passes of the xils run, and the jump to the next xil is gone.
    source = tmp_path / "main.cs"
    source.write_text("""import System;
using System;

class Program
{
    static void F(Int32 x)
    {
        if (x > 0) { Console.WriteLine("a"); }
    }

    [EntryPoint]
    public static void Main() { F(1); }
}
""")

    for flags, jumps in ((["-O1"], 0), (["-O", "1"], 0), (["--optimize=1"], 0), ([], 1)):
        r = _april_run(["dump", "xil"] + flags + [str(source)], tmp_path / ("cache" + "".join(flags)), tmp_path)
        assert r.returncode == 0, (flags, r.stdout)
        assert r.stdout.count("jmp 1  ->") == jumps, (flags, r.stdout)

    r = _april_run(["build", "-O1", "-o", str(tmp_path), str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0 and "Built" in r.stdout, r.stdout


def test_dump_meta(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    source.write_text(META_PROGRAM)

    # A source: it is built (cached), and the assembly of the program is shown.
    r = _april_run(["dump", "meta", str(source)], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    for text in ("assembly main", "ref      System", "type     Box<T>", "field   T value",
                 "type     Shape", "field   Int32 sides", "prop    String Name { get set }",
                 "method  Int32 Area(Int32 scale, ref Int32 extra)", "static"):
        assert text in r.stdout, (text, r.stdout)

    # The filter: the types and the members that have the text in their names.
    r = _april_run(["dump", "meta", "--filter", "Area", str(source)], cache, tmp_path)
    assert r.returncode == 0 and "Area(" in r.stdout and "type     Shape" in r.stdout, r.stdout
    assert "Box<T>" not in r.stdout and "sides" not in r.stdout, r.stdout

    # An assembly that is built, and the file of -o.
    out = tmp_path / "out"
    out.mkdir()
    r = _april_run(["build", "-o", str(out), str(source)], cache, tmp_path)
    assert r.returncode == 0, r.stdout

    report = tmp_path / "meta.txt"
    r = _april_run(["dump", "meta", "-o", str(report), str(out / "main.apl")], cache, tmp_path)
    assert r.returncode == 0 and "type     Shape" in report.read_text(), r.stdout

    # The xils of an assembly are read from it, nothing is compiled.
    r = _april_run(["dump", "xil", "-m", "Shape.Area", str(out / "main.apl")], cache, tmp_path)
    assert r.returncode == 0 and "== Shape.Area(" in r.stdout and "ret" in r.stdout, r.stdout
    assert "Main(" not in r.stdout, r.stdout

    # The refs are names: the constructor of the base class (a method of System), the field of the class.
    r = _april_run(["dump", "xil", "-m", "Shape", str(out / "main.apl")], cache, tmp_path)
    assert "call instance Object.Object()" in r.stdout and "push field int32 Shape.sides" in r.stdout, r.stdout
    assert "{" not in r.stdout, r.stdout

    # System.apl is not a program, and has the attributes of its libfuncs.
    r = _april_run(["dump", "meta", "--filter", "Thread_Sleep", common.get_absolute_path("bin/lib/System.apl")], cache, tmp_path)
    assert r.returncode == 0 and "assembly System" in r.stdout and "attr    [InternalAttribute]" in r.stdout, r.stdout


def test_env(tmp_path):
    r = _april_run(["env"], tmp_path / "cache", tmp_path, {"APRIL_GC_STRESS": ""})
    assert r.returncode == 0
    for name in ("version:", "april:", "System.apl:", "cache:", "jit:", "clang:"):
        assert name in r.stdout, r.stdout

    # The native programs are linked by the libs of a build, or by the bundled linker.
    assert "native libs:" in r.stdout or "native:" in r.stdout, r.stdout
    assert str(tmp_path / "cache") in r.stdout.replace("\\", "/") or "cache" in r.stdout


def test_cache(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 3)

    r = _april_run(["cache", "path"], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip().replace("\\", "/") == str(cache).replace("\\", "/")

    # No cache yet.
    r = _april_run(["cache"], cache, tmp_path)
    assert r.returncode == 0 and "0 builds" in r.stdout

    _april_run(["run", "-i", str(source)], cache, tmp_path)
    r = _april_run(["cache", "list"], cache, tmp_path)
    assert r.returncode == 0 and "1 builds" in r.stdout and "main.apl" in r.stdout, r.stdout

    # A directory that is not a build is not touched.
    other = cache / "mine"
    other.mkdir()
    (other / "keep.txt").write_text("x")

    # The build is new: it is not older than a day.
    r = _april_run(["cache", "clean", "--older-than", "1"], cache, tmp_path)
    assert r.returncode == 0 and "removed 0 builds" in r.stdout
    assert len(_entries(cache)) == 2

    r = _april_run(["cache", "clean"], cache, tmp_path)
    assert r.returncode == 0 and "removed 1 builds" in r.stdout
    assert _entries(cache) == ["mine"] and (other / "keep.txt").exists()

    assert _april_run(["cache", "frob"], cache, tmp_path).returncode == 2
    assert _april_run(["cache", "--older-than", "3"], cache, tmp_path).returncode == 2


def test_default_input_is_the_project_of_the_directory(tmp_path):
    cache = tmp_path / "cache"
    project = tmp_path / "app"
    project.mkdir()
    (project / "app.project").write_text(
        '<?xml version="1.0" encoding="utf-8" ?>\n<project><name>app</name>'
        "<files><file><path>*.cs</path></file></files></project>\n")
    _write(project / "main.cs", 12)

    # No file: the only project of the current directory.
    r = _april_run(["run", "-i"], cache, project)
    assert r.returncode == 0 and r.stdout.strip() == "12", r.stdout

    r = _april_run(["check"], cache, project)
    assert r.returncode == 0, r.stdout

    # No project, or two: a mistake of the command line.
    r = _april_run(["run", "-i"], cache, tmp_path)
    assert r.returncode == 2 and "source files missing" in r.stdout

    shutil.copy(str(project / "app.project"), str(project / "other.project"))
    r = _april_run(["run", "-i"], cache, project)
    assert r.returncode == 2 and "more than one" in r.stdout, r.stdout


def _april_split(args, cache, cwd, env_extra=None):
    """Runs april with the standard output and the standard error stream apart."""
    env = dict(os.environ)
    env["APRIL_CACHE"] = str(cache)
    env.update(env_extra or {})

    return subprocess.run([_april()] + args, cwd=str(cwd), env=env, stdout=subprocess.PIPE,
                          stderr=subprocess.PIPE, universal_newlines=True, errors="replace")


def test_diagnostics_go_to_stderr(tmp_path):
    bad = tmp_path / "bad.cs"
    bad.write_text(PROGRAM.replace("Console.WriteLine(%d);", "Int32 x = " + chr(34) + "text" + chr(34) + ";") % ())
    cache = tmp_path / "cache"

    r = _april_split(["check", str(bad)], cache, tmp_path)
    assert r.returncode == 1 and r.stdout == "", r.stdout
    assert "error AP" in r.stderr and "bad.cs" in r.stderr

    # Not a terminal: no colors, unless they are asked.
    assert "[" not in r.stderr

    r = _april_split(["check", "--color=always", str(bad)], cache, tmp_path)
    assert "[" in r.stderr

    r = _april_split(["check", "--color=never", str(bad)], cache, tmp_path, {"NO_COLOR": ""})
    assert "[" not in r.stderr


def test_diagnostics_json(tmp_path):
    import json

    bad = tmp_path / "bad.cs"
    bad.write_text(PROGRAM.replace("Console.WriteLine(%d);", "Int32 x = " + chr(34) + "text" + chr(34) + ";") % ())

    r = _april_split(["check", "--diagnostics=json", str(bad)], tmp_path / "cache", tmp_path)
    assert r.returncode == 1 and r.stdout == ""

    items = [json.loads(line) for line in r.stderr.splitlines() if line.strip()]
    assert items and items[0]["level"] == "error" and items[0]["code"].startswith("AP")
    assert items[0]["file"].endswith("bad.cs") and items[0]["line"] > 0 and items[0]["column"] > 0

    r = _april_split(["check", "--diagnostics=xml", str(bad)], tmp_path / "cache", tmp_path)
    assert r.returncode == 2


def test_check_overlay(tmp_path):
    """APRIL_OVERLAY: the text of a source comes from another file (what an editor holds and the disk does not); the errors tell the path of the source."""
    import json

    good = tmp_path / "good.cs"
    shadow = tmp_path / "shadow.txt"
    overlay = tmp_path / "overlay.map"
    good.write_text("class A { int F() { return 1; } }\n")
    shadow.write_text("class A { int F() { return " + chr(34) + "s" + chr(34) + "; } }\n")
    overlay.write_text(str(good).upper() + chr(9) + str(shadow) + chr(10))

    r = _april_split(["check", "--diagnostics=json", str(good)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0

    r = _april_split(["check", "--diagnostics=json", str(good)], tmp_path / "cache", tmp_path, {"APRIL_OVERLAY": str(overlay)})
    assert r.returncode == 1

    items = [json.loads(line) for line in r.stderr.splitlines() if line.strip()]
    assert items[0]["file"].lower().endswith("good.cs") and items[0]["line"] == 1


def test_check_symbols(tmp_path):
    """APRIL_SYMBOLS: the symbol query: what names mean, where they are declared, the members after a point (the name __april_complete__)."""
    import json

    src = tmp_path / "a.cs"
    out = tmp_path / "symbols.json"
    src.write_text("class Box\n{\n    public int Size;\n    public int Twice(int k) { return k * 2; }\n}\n"
                   "class P\n{\n    static void Main()\n    {\n        Box b = new Box();\n        int n = b.Twice(3);\n"
                   "        b.Size = n;\n        b.__april_complete__;\n    }\n}\n")

    r = _april_split(["check", "--diagnostics=json", str(src)], tmp_path / "cache", tmp_path, {"APRIL_SYMBOLS": str(out)})
    items = [json.loads(line) for line in out.read_text(encoding="utf8").splitlines() if line.strip()]

    def find(kind, name, line):
        return next(i for i in items if i.get("kind") == kind and i.get("name") == name and i.get("line") == line)

    size = find("field", "Size", 12)
    assert size["type"] == "Int32" and size["defLine"] == 3
    twice = find("method", "Twice", 11)
    assert twice["defLine"] == 4 and "Twice" in twice["signature"]
    assert find("local", "b", 12)["defLine"] == 10
    assert find("type", "Box", 10)["defLine"] == 1

    members = next(i for i in items if i.get("kind") == "members")
    names = {m["name"] for m in members["items"]}
    assert members["line"] == 13 and {"Size", "Twice"} <= names and "Box" not in names


def test_project_imports_and_type(tmp_path):
    """<imports> of a project: every file imports the assemblies (no `import` in the files); <type> is console, forms or library."""
    proj = tmp_path / "P.project"
    src = tmp_path / "a.cs"
    src.write_text("using System.Drawing;\nclass A { public static int F() { Point p = new Point(1, 2); return p.X; } }\n")

    def write(extra):
        proj.write_text("<project><name>P</name>" + extra + "<languages><language>c</language></languages>"
                        "<files><file><path>*.cs</path></file></files></project>")

    write("")
    r = _april_split(["check", str(proj)], tmp_path / "cache", tmp_path)
    assert r.returncode == 1

    write("<type>library</type><imports><import>System.Drawing</import></imports>")
    r = _april_split(["check", str(proj)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout + r.stderr

    write("<type>bogus</type>")
    r = _april_split(["check", str(proj)], tmp_path / "cache", tmp_path)
    assert r.returncode != 0


def test_x_options(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 8)

    # -X name=value and -Xname=value, before or after the command.
    for args in (["-Xgc-threshold=64K", "run", "-i", str(source)], ["run", "-i", "-X", "gc=1", str(source)],
                 ["run", "-Xgc-stress", "-i", str(source)]):
        r = _april_run(args, cache, tmp_path)
        assert r.returncode == 0 and r.stdout.strip() == "8", (args, r.stdout)

    # The option sets the variable that the program sees.
    r = _april_run(["env", "-Xdump-ir=somewhere.ll"], cache, tmp_path)
    assert r.returncode == 0 and "APRIL_DUMP_IR" in r.stdout and "somewhere.ll" in r.stdout, r.stdout

    r = _april_run(["run", "-Xfrob", str(source)], cache, tmp_path)
    assert r.returncode == 2 and "unknown option -X frob" in r.stdout

    r = _april_run(["run", "-Xgc", str(source)], cache, tmp_path)
    assert r.returncode == 2 and "needs a value" in r.stdout

    # After `--` it is the program that has it.
    r = _april_run(["run", "-i", str(source), "--", "-Xfrob"], cache, tmp_path)
    assert r.returncode == 0


def test_file_is_run(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    source.write_text(ARGS_PROGRAM)

    # april file.cs is april run file.cs.
    r = _april_run([str(source), "--", "x"], cache, tmp_path)
    assert r.returncode == 2 and r.stdout.split()[:2] == ["[x]", "words"], (r.returncode, r.stdout)

    # A word that is not a command, and not a file: a mistake.
    r = _april_run(["nothing.cs"], cache, tmp_path)
    assert r.returncode == 2 and "no file with the name" in r.stdout


@native
def test_run_jit_or_native_is_strict(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 9)

    if _jit_available():
        r = _april_run(["run", "--jit", str(source)], cache, tmp_path)
        assert r.returncode == 0 and r.stdout.strip() == "9", r.stdout

    if _native_available():
        r = _april_run(["run", "--native", str(source)], cache, tmp_path)
        assert r.returncode == 0 and r.stdout.strip().endswith("9"), r.stdout


@clang
def test_build_native(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 5)

    exe = tmp_path / ("prog.exe" if sys.platform == "win32" else "prog")
    r = _april_run(["build", "--native", "-o", str(exe), str(source)], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    assert exe.is_file()

    out = subprocess.run([str(exe)], stdout=subprocess.PIPE, universal_newlines=True)
    assert out.stdout.strip() == "5"

    # Without -o: the executable is named after the first source file, and written next to it
    # (not to the current directory).
    other = tmp_path / "other"
    other.mkdir()
    exe.unlink()

    r = _april_run(["build", "--native", str(source)], cache, other)
    assert r.returncode == 0, r.stdout
    assert [p for p in tmp_path.iterdir() if p.stem == source.stem and p.suffix != ".cs"]
    assert not list(other.iterdir())


@pytest.mark.skipif(sys.platform != "win32", reason="the launcher of a program of april: windows (a script on the other systems)")
@pytest.mark.skipif(not _jit_available(), reason="no JIT (april_jit)")
def test_build_jit_makes_a_launcher_with_the_name_of_the_program(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 7)

    exe = tmp_path / "prog.exe"
    r = _april_run(["build", "--jit", "-o", str(exe), str(source)], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    assert exe.is_file() and exe.stat().st_size < 200 * 1024

    # The assemblies are next to it (no directory of their own), what it starts is in the program, and it is started with the JIT whatever the directory is: the cache of
    # this build is the one that the program uses.
    assert (tmp_path / "main.apl").is_file() and not (tmp_path / "prog.april").exists()

    out = subprocess.run([str(exe)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True,
                         env=dict(os.environ, APRIL_CACHE=str(cache)), cwd=str(tmp_path / ".."))
    assert out.returncode == 0 and out.stdout.strip() == "7", out.stdout

    # The arguments are those of the program; --native and --jit are not together.
    r = _april_run(["build", "--jit", "--native", "-o", str(exe), str(source)], cache, tmp_path)
    assert r.returncode == 2, r.stdout


@pytest.mark.skipif(sys.platform != "win32", reason="the launcher of a program of april: windows")
@pytest.mark.skipif(not _jit_available(), reason="no JIT (april_jit)")
def test_build_jit_makes_a_program_for_each_executable_project(tmp_path):
    # A solution with two projects that are programs: each has its own program, with the name of the project; a library has none.
    cache = tmp_path / "cache"
    src = tmp_path / "src"
    src.mkdir()
    for name, value, kind in (("Alpha.Tool", 3, "console"), ("Beta.Tool", 4, "console"), ("Gamma.Lib", 5, "library")):
        folder = src / name
        folder.mkdir()
        if kind == "library":
            (folder / "a.cs").write_text("class Lib { public static int V() { return 5; } }")
        else:
            _write(folder / "main.cs", value)
        (folder / (name + ".project")).write_text("<project><name>%s</name><type>%s</type><files><file><path>*.cs</path></file></files></project>" % (name, kind))
    (src / "All.solution").write_text("<solution><name>All</name><projects>" + "".join(
        "<project><path>%s/%s.project</path></project>" % (n, n) for n in ("Gamma.Lib", "Alpha.Tool", "Beta.Tool")) + "</projects></solution>")

    out = tmp_path / "out"
    out.mkdir()
    r = _april_run(["build", "--jit", "-o", str(out), str(src / "All.solution")], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    assert sorted(p.name for p in out.glob("*.exe")) == ["Alpha.Tool.exe", "Beta.Tool.exe"], r.stdout

    for name, value in (("Alpha.Tool", "3"), ("Beta.Tool", "4")):
        run = subprocess.run([str(out / (name + ".exe"))], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True,
                             env=dict(os.environ, APRIL_CACHE=str(cache)), cwd=str(tmp_path))
        assert run.returncode == 0 and run.stdout.strip() == value, (name, run.stdout)

    # With more than one program `-o` is a directory.
    r = _april_run(["build", "--jit", "-o", str(tmp_path / "one.exe"), str(src / "All.solution")], cache, tmp_path)
    assert r.returncode != 0 and "directory" in r.stdout, r.stdout


@pytest.mark.skipif(not _jit_available(), reason="no JIT (april_jit)")
def test_build_jit_output_is_readable(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 7)

    exe = tmp_path / "prog.exe"
    r = _april_run(["build", "--jit", "-o", str(exe), str(source)], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    lines = [l for l in r.stdout.splitlines() if l.strip()]
    # No prefixes of the phases, every line starts with a capital letter, the last one says what was built and how long it took.
    assert not any(l.startswith(("jit:", "native:")) for l in lines), r.stdout
    assert all(l[0].isupper() or l[0] == " " for l in lines), r.stdout
    assert lines[-1].startswith("Built ") and " in " in lines[-1], r.stdout
    assert len(lines) < 40, r.stdout


@pytest.mark.skipif(sys.platform != "win32", reason="--whole: windows only for now")
@pytest.mark.skipif(not _jit_available(), reason="no JIT (april_jit)")
def test_build_jit_whole_is_one_file_that_takes_its_assemblies_out(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 7)

    out = tmp_path / "out"
    out.mkdir()
    exe = out / "prog.exe"
    r = _april_run(["build", "--jit", "--whole", "-o", str(exe), str(source)], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    assert [p.name for p in out.iterdir()] == ["prog.exe"], list(out.iterdir())

    # It is moved to a place that has nothing of the build, and started: the assemblies are taken out once (to the place that LOCALAPPDATA says).
    moved = tmp_path / "moved"
    moved.mkdir()
    program = moved / "prog.exe"
    shutil.copy(exe, program)
    local = tmp_path / "local"
    local.mkdir()
    env = dict(os.environ, APRIL_CACHE=str(cache), LOCALAPPDATA=str(local))

    for _ in range(2):
        run = subprocess.run([str(program)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, env=env, cwd=str(moved))
        assert run.returncode == 0 and run.stdout.strip() == "7", run.stdout

    taken = list((local / "april" / "whole").glob("prog-*"))
    assert len(taken) == 1 and (taken[0] / "main.apl").is_file() and (taken[0] / ".ready").is_file(), taken
    assert [p.name for p in moved.iterdir()] == ["prog.exe"]

    # Two that are started together at the first time: both run.
    shutil.rmtree(local / "april")
    runs = [subprocess.Popen([str(program)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, env=env, cwd=str(moved)) for _ in range(2)]
    for run in runs:
        text = run.communicate()[0]
        assert run.returncode == 0 and text.strip() == "7", text

    # The april that runs it is not found: it tells.
    lost = subprocess.run([str(program)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, cwd=str(moved),
                          env=dict(env, APRIL_LAUNCHER=str(tmp_path / "nowhere")))
    assert lost.returncode != 0 and "april" in lost.stdout.lower(), lost.stdout


@pytest.mark.skipif(not _jit_available(), reason="no JIT (april_jit)")
def test_build_jit_replaces_an_assembly_of_the_same_name_silently(tmp_path):
    cache = tmp_path / "cache"
    (tmp_path / "a").mkdir()
    (tmp_path / "b").mkdir()
    first = tmp_path / "a" / "main.cs"
    second = tmp_path / "b" / "main.cs"
    _write(first, 1)
    _write(second, 2)

    out = tmp_path / "out"
    out.mkdir()
    exe = out / "prog.exe"
    r = _april_run(["build", "--jit", "-q", "-o", str(exe), str(first)], cache, tmp_path)
    assert r.returncode == 0 and "Warning" not in r.stdout, r.stdout

    # The same assembly again: nothing is told. Another one of the same name: it is replaced, nothing is told.
    r = _april_run(["build", "--jit", "-q", "-o", str(exe), str(first)], cache, tmp_path)
    assert r.returncode == 0 and "Warning" not in r.stdout, r.stdout
    r = _april_run(["build", "--jit", "-q", "-o", str(exe), str(second)], cache, tmp_path)
    assert r.returncode == 0 and "Warning" not in r.stdout, r.stdout


def test_whole_needs_jit(tmp_path):
    source = tmp_path / "main.cs"
    _write(source, 7)
    r = _april_run(["build", "--whole", "-o", str(tmp_path / "x"), str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode == 2 and "--whole" in r.stdout, r.stdout
    r = _april_run(["build", "--native", "--whole", "-o", str(tmp_path / "x.exe"), str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode == 2 and "--whole" in r.stdout, r.stdout


def test_an_assembly_that_was_built_over_a_newer_system_is_not_run(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 7)
    r = _april_run(["build", "-o", str(tmp_path), str(source)], cache, tmp_path)
    assert r.returncode == 0, r.stdout

    # Each assembly says the version of System that it was built over; one over a newer one needs a newer april.
    apl = tmp_path / "main.apl"
    data = apl.read_bytes()
    assert b"system=1.0.0.0" in data
    apl.write_bytes(data.replace(b"system=1.0.0.0", b"system=9.0.0.0"))
    for mode in ("--interpret", "--jit"):
        r = _april_run(["run", mode, str(apl)], cache, tmp_path)
        assert r.returncode != 0 and "a newer april is needed" in r.stdout, (mode, r.stdout)


@pytest.mark.skipif(not _jit_available(), reason="no JIT (april_jit)")
def test_precompile_makes_the_unit_that_the_builds_use(tmp_path):
    source = tmp_path / "main.cs"
    cache = tmp_path / "cache"
    _write(source, 7)

    r = _april_run(["precompile", "extra"], cache, tmp_path)
    assert r.returncode == 2, r.stdout

    # A build before the unit is made: the program has all it uses of System.
    r = _april_run(["run", "--jit", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "7", r.stdout
    before = _entries(cache)

    r = _april_run(["precompile", "-q"], cache, tmp_path)
    assert r.returncode == 0, r.stdout

    units = [p for p in (cache / "units").iterdir() if p.is_dir()]
    assert len(units) == 1 and (units[0] / "symbols.txt").is_file() and (units[0] / "program.objects").is_file()

    # It is made once (a second command finds it).
    r = _april_run(["precompile"], cache, tmp_path)
    assert r.returncode == 0 and "is made" in r.stdout, r.stdout

    # The program is built again with the unit, it does the same.
    r = _april_run(["run", "--jit", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "7", r.stdout
    assert len(set(_entries(cache)) - set(before)) == 1   # The one that made the unit (the build of the program is the same, with the unit in its list of objects).

    # The cache does not take the unit away with the builds (its files are kept): where the platform can, the unit is one library with the table of its symbols.
    r = _april_run(["cache", "clean"], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    assert all(os.path.isfile(line.strip()) for line in (units[0] / "program.objects").read_text().splitlines() if line.strip())
    if sys.platform == "win32":
        lines = [line.strip() for line in (units[0] / "program.objects").read_text().splitlines() if line.strip()]
        assert len(lines) == 1 and lines[0].endswith("unit.dll") and (units[0] / "unit.dll.map").is_file()


_DRAWING = """import System;
import System.Drawing;
using System;
using System.Drawing;

class P
{
    [EntryPoint]
    public static void Main()
    {
        Color c = Color.FromArgb(255, 1, 2, 3);
        Console.WriteLine(c.R + c.G + c.B);
    }
}
"""


def test_precompile_makes_a_unit_for_each_library_that_a_program_is_given(tmp_path):
    drawing = os.path.join(common.get_root_path(), "bin", "lib", "System.Drawing.apl")
    source = tmp_path / "draw.cs"
    source.write_text(_DRAWING)
    cache = tmp_path / "cache"

    r = _april_run(["precompile", "-q", drawing], cache, tmp_path)
    assert r.returncode == 0, r.stdout

    # A unit for System and one for the library, made over it.
    units = [p for p in (cache / "units").iterdir() if p.is_dir()]
    assert sorted((p / "assemblies.txt").read_text().strip() for p in units) == ["System", "System.Drawing"]

    # The program that is given the library has both units: it does the same, and the units are not made again.
    r = _april_run(["run", "--jit", str(source), drawing], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "6", r.stdout

    r = _april_run(["precompile", "-q"], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    assert len([p for p in (cache / "units").iterdir() if p.is_dir()]) == 2


_REFLECTION = """import System;
using System;
using System.Reflection;

class P
{
    public static void Hi() { Console.WriteLine("hi"); }

    [EntryPoint]
    public static void Main()
    {
        Method m = typeof(P).GetMethod("Hi", new Type[0]);
        m.Invoke(null, new Object[0]);
    }
}
"""


def test_trim_tells_when_a_program_finds_members_by_name(tmp_path):
    source = tmp_path / "refl.cs"
    source.write_text(_REFLECTION)
    plain = tmp_path / "plain.cs"
    _write(plain, 3)
    cache = tmp_path / "cache"

    # Not trimmed (the default): what is found by name is there, and nothing is said.
    r = _april_run(["run", "--jit", str(source)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "hi", r.stdout

    # Trimmed: the program that uses reflection by name is told about it; one that does not, is not.
    r = _april_run(["run", "--jit", "--trim", str(source)], cache, tmp_path)
    assert r.returncode == 0 and "finds members by name" in r.stdout and r.stdout.strip().endswith("hi"), r.stdout

    r = _april_run(["run", "--jit", "--trim", str(plain)], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "3", r.stdout


def test_build_makes_assemblies(tmp_path):
    source = tmp_path / "main.cs"
    out = tmp_path / "out"
    out.mkdir()
    _write(source, 1)

    r = _april_run(["build", "-o", str(out), str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout
    assert list(out.glob("*.apl"))


def test_build_default_output_is_next_to_the_first_file(tmp_path):
    src = tmp_path / "src"
    other = tmp_path / "other"
    src.mkdir()
    other.mkdir()

    source = src / "prog.cs"
    _write(source, 1)

    # Without -o: the assembly is named after the first file, and written in bin/<configuration> next to it.
    r = _april_run(["build", str(source)], tmp_path / "cache", other)
    assert r.returncode == 0, r.stdout
    assert (src / "bin" / "Debug" / "prog.apl").is_file()
    assert "Built " + str(src / "bin" / "Debug" / "prog.apl").replace("\\", "/") in r.stdout.replace("\\", "/")

    r = _april_run(["build", str(source), "-c", "Release"], tmp_path / "cache", other)
    assert r.returncode == 0, r.stdout
    assert (src / "bin" / "Release" / "prog.apl").is_file()
    assert not list(other.iterdir())


def test_run_an_assembly(tmp_path):
    source = tmp_path / "prog.cs"
    _write(source, 7)

    r = _april_run(["build", str(source), "-o", str(tmp_path)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout

    # An assembly (.apl) is run as it is, with the interpreter and native.
    for args in (["run", "--interpret"], ["run"]):
        r = _april_run(args + [str(tmp_path / "prog.apl")], tmp_path / "cache", tmp_path)
        assert r.returncode == 0, r.stdout
        assert r.stdout.strip() == "7"


def test_paths_with_unicode_characters(tmp_path):
    source = tmp_path / "\u4f60\u597d.cs"
    _write(source, 9)

    # The arguments and the paths are UTF-8 (not the code page of the system).
    r = _april_run(["build", str(source), "-o", str(tmp_path)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout
    assert (tmp_path / "\u4f60\u597d.apl").is_file()

    r = _april_run(["run", "--interpret", str(tmp_path / "\u4f60\u597d.apl")],
                   tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout
    assert r.stdout.strip() == "9"

    # A file that is not there is an error, with its name: april does not crash.
    r = _april_run(["run", "\u201c" + str(tmp_path / "x.apl") + "\u201d"],
                   tmp_path / "cache", tmp_path)
    assert r.returncode == 1
    assert "not exists" in r.stdout
    assert "terminating" not in r.stdout


def test_the_mark_of_an_error_in_the_first_line_has_the_line_as_it_is(tmp_path):
    """The first line has no line break before it: the shown line must not start before the code."""
    source = tmp_path / 'first.cs'
    source.write_bytes(b'class P { static void Main() { Int32 x = "a"; } }\n')
    r = subprocess.run([common.get_april_path(), 'check', str(source)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors='replace')
    lines = r.stdout.replace('\r', '').split('\n')
    shown = [i for i, line in enumerate(lines) if line.strip().endswith('}') and 'class P' in line]
    assert r.returncode == 1 and shown and lines[shown[0]] == 'class P { static void Main() { Int32 x = "a"; } }'


@pytest.mark.skipif(sys.platform != "win32", reason="the crash dumps are written on Windows only")
def test_crash_writes_a_dump_and_crashes_lists_it(tmp_path):
    source = tmp_path / "crash.cs"
    source.write_text("import System;\nusing System;\nusing System.Runtime.InteropServices;\nusing System.Memory;\nclass P { static void Main() { Console.WriteLine(\"before\"); Marshal.WriteInt32((Ptr)8, 5); } }\n")
    dumps = tmp_path / "dumps"
    env = dict(os.environ, APRIL_CRASH_DIR=str(dumps))

    r = subprocess.run([_april(), "run", "--interpret", str(source)], capture_output=True, text=True, env=env, timeout=300)
    assert r.returncode != 0
    files = sorted(p.name for p in dumps.iterdir())
    assert len(files) == 2 and files[0].endswith(".dmp") and files[1].endswith(".txt"), (files, r.stdout, r.stderr)
    assert (dumps / files[0]).stat().st_size > 10000
    assert "0xc0000005" in (dumps / files[1]).read_text() and "access violation writing 0x8" in (dumps / files[1]).read_text()

    r = subprocess.run([_april(), "crashes"], capture_output=True, text=True, env=env, timeout=60)
    assert r.returncode == 0 and ".dmp" in r.stdout and "0xc0000005" in r.stdout, r.stdout

    r = subprocess.run([_april(), "crashes", "clean"], capture_output=True, text=True, env=env, timeout=60)
    assert r.returncode == 0 and not list(dumps.iterdir())

    # APRIL_CRASH_DUMP=off writes nothing.
    env["APRIL_CRASH_DUMP"] = "off"
    subprocess.run([_april(), "run", "--interpret", str(source)], capture_output=True, text=True, env=env, timeout=300)
    assert not dumps.exists() or not list(dumps.iterdir())


@pytest.mark.skipif(sys.platform != "win32", reason="the reports of the failures are written on Windows only")
def test_native_unhandled_exception_writes_a_failure_report(tmp_path):
    """A native program that ends by an exception nobody catches leaves a text with the type, the message and the stack in the crash directory."""
    source = tmp_path / "boom.cs"
    source.write_text("import System;\nusing System;\nclass P { static void Main() { Console.WriteLine(\"before\"); throw new InvalidOperationException(\"the reason of it\"); } }\n")
    exe = tmp_path / "boom"
    r = subprocess.run([_april(), "build", str(source), "--jit", "-o", str(exe)], capture_output=True, text=True, timeout=600)
    assert r.returncode == 0, (r.stdout, r.stderr)

    dumps = tmp_path / "dumps"
    env = dict(os.environ, APRIL_CRASH_DIR=str(dumps))
    r = subprocess.run([str(exe)], capture_output=True, text=True, env=env, timeout=120)
    assert r.returncode == 70 and "before" in r.stdout, (r.returncode, r.stdout, r.stderr)

    files = [p for p in dumps.iterdir() if p.name.endswith(".failure.txt")]
    assert len(files) == 1, list(dumps.iterdir())
    text = files[0].read_text()
    assert "unhandled exception: InvalidOperationException: the reason of it" in text and "Native stack" in text, text


def test_cache_clean_only_the_assemblies(tmp_path):
    """april cache clean --asm <names>: only the builds of these projects go (the IDE rebuilds a project from nothing)."""
    cache = tmp_path / "cache"
    for name in ("Alpha", "Beta"):
        folder = tmp_path / name
        folder.mkdir()
        (folder / "main.cs").write_text(PROGRAM % (1 if name == "Alpha" else 2))
        (folder / (name + ".project")).write_text(
            "<project><name>" + name + "</name><type>console</type><files><file><path>*.cs</path></file></files></project>")
        r = _april_run(["run", "--interpret", str(folder / (name + ".project"))], cache, tmp_path)
        assert r.returncode == 0, r.stdout

    assert len(_entries(cache)) == 2

    r = _april_run(["cache", "clean", "--asm", "NoSuchProject"], cache, tmp_path)
    assert r.returncode == 0 and "removed 0 builds" in r.stdout, r.stdout
    assert len(_entries(cache)) == 2

    r = _april_run(["cache", "clean", "--asm", "Alpha"], cache, tmp_path)
    assert r.returncode == 0 and "removed 1 builds" in r.stdout, r.stdout
    left = _entries(cache)
    assert len(left) == 1
    assert "asm=Beta" in (cache / left[0] / "manifest.txt").read_text()

    r = _april_run(["cache", "clean", "--asm", "Beta,Alpha"], cache, tmp_path)
    assert "removed 1 builds" in r.stdout and _entries(cache) == [], r.stdout


def test_check_code_with_syntax_errors_does_not_crash(tmp_path):
    """Code that is not in a type (a method at the top of a file) and has syntax errors is reported, the compiler does not crash (a call in it had no scope)."""
    source = tmp_path / "broken.cs"
    source.write_text("void A()\n{\n    if (a == 1)\n        b = G().L == 0;\n}\n")
    r = _april_run(["check", str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode == 1 and "error" in r.stdout and "crashed" not in r.stdout, r.stdout

    # An `if` with two statements and an `else` after them, in a file that has more members after the method.
    source.write_text("class W\n{\n    int Options()\n    {\n        int c = 1;\n        int a = 0;\n        if (c == 0)\n            a = 1;\n            a = 2;\n"
                      "        else if (c == 1)\n            a = 3;\n        return a;\n    }\n\n    private int __x;\n    public int X => __x;\n}\n")
    r = _april_run(["check", str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode == 1 and "unexpected token" in r.stdout and "crashed" not in r.stdout, r.stdout


_PLUGIN = """import System;
namespace Plugins;
using System;

public class Hello
{
    public String Name = "plug";
    public Hello() { }
    public String Greet(String who) { return "hello " + who + " from " + Name; }
    public static Int32 Twice(Int32 x) { return x * 2; }
}

public interface IThing { }
public enum Color { Red, Green }
"""

_LOADER = """import System;
using System;
using System.Reflection;

class P
{
    [EntryPoint]
    public static void Main(String[] args)
    {
        Assembly a = Assembly.Load(args[0]);
        Console.WriteLine(a.Name);
        Console.WriteLine(a.GetTypes().Length);
        Type? hello = a.GetType("Plugins.Hello");
        Object o = Activator.NewInstance(hello.GetDefaultConstructor(), new Object?[0]);
        Console.WriteLine(hello.GetMethod("Greet", new Type[] { typeof(String) }).Invoke(o, new Object[] { "me" }));
        Console.WriteLine(hello.GetMethod("Twice", new Type[] { typeof(Int32) }).Invoke(null, new Object[] { 21 }));
        try { Assembly.Load("nofile.apl"); } catch (Exception e) { Console.WriteLine("failed"); }
    }
}
"""


@native
@pytest.mark.parametrize("mode", ["-i", "--jit"])
def test_assembly_load(tmp_path, mode):
    plugin = tmp_path / "Plug.cs"
    plugin.write_text(_PLUGIN)
    cache = tmp_path / "cache"

    r = _april_run(["build", "-o", str(tmp_path / "out") + os.sep, str(plugin)], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    apl = tmp_path / "out" / "Plug.apl"
    assert apl.is_file(), r.stdout

    source = tmp_path / "main.cs"
    source.write_text(_LOADER)

    r = _april_run(["run", mode, str(source), "--", str(apl)], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    assert r.stdout.split() == ["Plug", "3", "hello", "me", "from", "plug", "42", "failed"], r.stdout


@native
def test_type_names_native(tmp_path):
    # Type.GetType(String), the full names with the assembly and Assembly.GetLoaded: the tables of the assemblies of the native program (--jit)
    path = os.path.join(common.get_test_path(), "core_lib", "System", "reflection_type_names.cs")
    with open(path, "r", encoding="utf-8") as f:
        text = f.read()

    expect = text.split("/* EXPECT", 1)[1].split("*/", 1)[0].strip()
    r = _april_run(["run", "--jit", path], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout
    assert r.stdout.strip() == expect, r.stdout


def test_precompile_makes_units_for_libraries_of_other_directories(tmp_path):
    drawing = os.path.join(common.get_root_path(), "bin", "lib", "System.Drawing.apl")
    cache = tmp_path / "cache"
    out = str(tmp_path / "out") + os.sep

    (tmp_path / "Alpha.cs").write_text("import System;\nimport System.Drawing;\nnamespace LibA;\nusing System;\nusing System.Drawing;\n"
                                       "public class Pt { public static Int32 Sum(Int32 a, Int32 b) { Point p = new Point(a, b); return p.X + p.Y; } }\n")
    (tmp_path / "Beta.cs").write_text("import System;\nimport Alpha;\nnamespace LibB;\nusing System;\nusing Alpha.LibA;\n"
                                      "public class Twice { public static Int32 Go(Int32 a) { return Pt.Sum(a, a); } }\n")
    (tmp_path / "main.cs").write_text("import System;\nimport Beta;\nimport Alpha;\nusing System;\nusing Beta.LibB;\n"
                                      "class P { [EntryPoint] public static void Main() { Console.WriteLine(Twice.Go(21)); } }\n")

    r = _april_run(["build", str(tmp_path / "Alpha.cs"), drawing, "-o", out], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    r = _april_run(["build", str(tmp_path / "Beta.cs"), str(tmp_path / "out" / "Alpha.apl"), drawing, "-o", out], cache, tmp_path)
    assert r.returncode == 0, r.stdout

    # Beta is given; Alpha, that is next to it and that it refers to, is made too (over System.Drawing, that it refers to).
    r = _april_run(["precompile", "-q", str(tmp_path / "out" / "Beta.apl"), drawing], cache, tmp_path)
    assert r.returncode == 0, r.stdout
    units = [p for p in (cache / "units").iterdir() if p.is_dir() and (p / "assemblies.txt").exists()]
    assert sorted((p / "assemblies.txt").read_text().strip() for p in units) == ["Alpha", "Beta", "System", "System.Drawing"]

    r = _april_run(["run", "--jit", str(tmp_path / "main.cs"), str(tmp_path / "out" / "Beta.apl"), str(tmp_path / "out" / "Alpha.apl"), drawing], cache, tmp_path)
    assert r.returncode == 0 and r.stdout.strip() == "42", r.stdout
