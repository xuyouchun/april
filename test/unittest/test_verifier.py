# The verifier of method bodies (docs/verifier.md): `april dump verify` and APRIL_VERIFY=full refuse a body of a wrong format.
# The bodies are made wrong by changing the bytes of the xils in a built assembly (the patterns are the encoding of the xils of the program).

import os
import pathlib
import subprocess

import pytest

import common

PROGRAM = """
using System;

class P
{
    static Int32 F(Int32 x) { return x + 1; }
    static Int32 G(Int32 a) { Int32 x = a; return x; }
    static Int32 H(Int32 x) { if (x > 0) return 11; return 22; }

    [EntryPoint] public static void Main() { Console.WriteLine(F(1) + G(2) + H(3)); }
}
"""

# F: push argument; push constant 1; add; ret.   G: push argument; pop local; push local; ret.   H: ... jmp false +3; push constant 11 ...
F_BODY = bytes.fromhex("2105" "910501000000" "1755" "26")
G_BODY = bytes.fromhex("2105" "1205" "1105" "26")
H_JMP = bytes.fromhex("2503" "91050b000000")


def _april():
    return common.get_absolute_path("bin/april.exe") if os.name == "nt" else common.get_absolute_path("bin/april")


def _run(args, tmp_path, env_extra=None):
    env = dict(os.environ, APRIL_CACHE=str(tmp_path / "cache"))
    env.update(env_extra or {})
    return subprocess.run([_april()] + args, capture_output=True, text=True, cwd=tmp_path, env=env, encoding="utf-8")


@pytest.fixture(scope="module")
def built(tmp_path_factory):
    tmp = tmp_path_factory.mktemp("verifier")
    (tmp / "p.cs").write_text(PROGRAM)
    r = _run(["build", "p.cs", "-o", "out"], tmp)
    assert r.returncode == 0, r.stdout + r.stderr
    return tmp, (tmp / "out" / "p.apl").read_bytes()


def _patched(built, old, new):
    tmp, data = built
    assert data.count(old) == 1, "the pattern of the xils is not in the assembly once"
    path = tmp / "bad.apl"
    path.write_bytes(data.replace(old, new))
    return path


def test_a_right_assembly_is_valid(built):
    tmp, _ = built
    r = _run(["dump", "verify", "out/p.apl"], tmp)
    assert r.returncode == 0 and "0 not valid" in r.stdout, r.stdout + r.stderr


def test_the_library_is_valid(tmp_path):
    r = _run(["dump", "verify", common.get_absolute_path("bin/lib/System.apl")], tmp_path)
    assert r.returncode == 0 and " 0 not valid" in r.stdout, r.stdout[-2000:] + r.stderr


def test_a_pop_of_an_empty_stack_is_told(built):
    # push argument -> two labels: the add finds one value.
    bad = _patched(built, F_BODY, bytes.fromhex("1616" "910501000000" "1755" "26"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.F(Int32 x): xil 3: the stack has 1 values, the xil takes 2" in r.stdout, r.stdout + r.stderr


def test_a_value_of_a_wrong_type_is_told(built):
    # add int32 int32 -> add int64 int64: the two values at the top are int32.
    bad = _patched(built, F_BODY, bytes.fromhex("2105" "910501000000" "1777" "26"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.F(Int32 x): xil 2: the value 0 from the top of the stack is int32, the xil takes int64" in r.stdout, r.stdout + r.stderr


def test_a_return_of_a_wrong_type_is_told(built):
    # push local int32 -> push local int64: the method returns an Int32.
    bad = _patched(built, G_BODY, bytes.fromhex("2105" "1205" "1107" "26"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.G(Int32 a): xil 3: the method returns int32, the value at the top of the stack is int64" in r.stdout, r.stdout + r.stderr


def test_an_argument_of_a_wrong_type_is_told(built):
    # G(2): push constant int32 2 -> a float: G takes an Int32.
    bad = _patched(built, bytes.fromhex("910502000000"), bytes.fromhex("910902000000"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.Main(): xil 3: the value 0 from the top of the stack is float, the xil takes int32" in r.stdout, r.stdout + r.stderr


def test_a_method_that_does_not_end_is_told(built):
    # ret -> a label: the flow runs out of the method.
    bad = _patched(built, F_BODY, bytes.fromhex("2105" "910501000000" "1755" "16"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.F(Int32 x): xil 3: the flow goes out of the end of the method" in r.stdout, r.stdout + r.stderr


def test_a_broken_assembly_does_not_crash(built):
    # Four bytes of the file are changed to a value, each 16 bytes: a program is refused with an error, or it runs. It does not stop with an
    # assertion, a crash or a hang.
    tmp, data = built
    path = tmp / "fuzz.apl"
    for value in (b"\x00\x00\x00\x00", b"\x01\x00\x00\x00", b"\xff\xff\xff\xff"):
        for pos in range(0, len(data) - 3, 16):
            changed = bytearray(data)
            changed[pos:pos + 4] = value
            path.write_bytes(changed)
            r = subprocess.run([_april(), "run", "--interpret", str(path)], capture_output=True, text=True, cwd=tmp, timeout=60,
                               env=dict(os.environ, APRIL_CACHE=str(tmp / "cache")), encoding="utf-8", errors="replace")
            out = r.stdout + r.stderr
            # 0: ran, 1: refused, 70: the program threw (a changed constant, an entry point that is not a method of the program).
            assert r.returncode in (0, 1, 70) and "Assert error" not in out, "%s at %d: %d %s" % (value.hex(), pos, r.returncode, out[-300:])


def test_a_stack_that_is_not_empty_at_the_return_is_told(built):
    # add -> two labels: the two values stay, F returns one.
    bad = _patched(built, F_BODY, bytes.fromhex("2105" "910501000000" "1616" "26"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.F(Int32 x): xil 4: the method returns a value, the stack has 2 values at the return" in r.stdout, r.stdout + r.stderr


def test_the_test_programs_are_valid(tmp_path):
    # The libraries are not the only ones that the effects of the xils must fit: the programs of the tests use calls, structs and generics in other ways
    # (an effect that is wrong makes a false report here, and in a run). Each 5th program of the tests is verified (all of them: APRIL_VERIFY_ALL=1).
    root = pathlib.Path(__file__).parent
    files = sorted(f for f in root.rglob("*.cs") if "errors" not in f.parts)
    step = 1 if os.environ.get("APRIL_VERIFY_ALL") else 5
    for f in files[::step]:
        r = subprocess.run([_april(), "dump", "verify", str(f)], capture_output=True, text=True, cwd=f.parent, timeout=120,
                           env=dict(os.environ, APRIL_CACHE=str(tmp_path / "cache")), encoding="utf-8", errors="replace")
        out = r.stdout + r.stderr
        if "methods checked" in out:       # (a file that is a part of a program, or needs a language, has no assembly to check)
            assert " 0 not valid" in out, "%s: %s" % (f.name, out[-500:])


def test_a_variable_that_has_no_value_is_told(built):
    # pop local -> push argument: the local is read, no value was put in it.
    bad = _patched(built, G_BODY, bytes.fromhex("2105" "2105" "1105" "26"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "xil 2: the local variable 0 is read before it is assigned" in r.stdout, r.stdout + r.stderr


def test_a_jump_out_of_the_method_is_told(built):
    bad = _patched(built, H_JMP, bytes.fromhex("2570" "91050b000000"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.H(Int32 x): xil 3: the jump goes to 115, out of 0 - 8" in r.stdout, r.stdout + r.stderr


def test_a_xil_that_is_not_a_command_is_told(built):
    bad = _patched(built, F_BODY, bytes.fromhex("2105" "910501000000" "1755" "0e"))
    r = _run(["dump", "verify", str(bad)], built[0])
    assert r.returncode == 1 and "P.F(Int32 x): the body is cut short" in r.stdout, r.stdout + r.stderr


def test_filter_keeps_the_methods(built):
    bad = _patched(built, F_BODY, bytes.fromhex("1616" "910501000000" "1755" "26"))
    r = _run(["dump", "verify", str(bad), "--method", "G"], built[0])
    assert r.returncode == 0 and "1 methods checked, 0 not valid" in r.stdout, r.stdout + r.stderr


def test_run_refuses_a_wrong_body(built):
    bad = _patched(built, G_BODY, bytes.fromhex("2105" "2105" "1105" "26"))
    r = _run(["run", "-i", str(bad)], built[0], {"APRIL_VERIFY": "full"})
    assert r.returncode == 1 and "the method 'G' is not valid" in (r.stdout + r.stderr), r.stdout + r.stderr


def test_run_of_a_right_assembly_with_verify(built):
    tmp, _ = built
    r = _run(["run", "-i", "out/p.apl"], tmp, {"APRIL_VERIFY": "full"})
    assert r.returncode == 0 and r.stdout.strip() == "15", r.stdout + r.stderr


# The compiler tells a local that is read before it is assigned (test_compile_checks.py); `april build` verifies the assembly that it made too
# (APRIL_SELF_CHECK=0 does not).
UNASSIGNED = """
using System;

class P
{
    [EntryPoint] public static void Main() { Int32 x; Int32 y = x + 1; Console.WriteLine(y); }
}
"""


def test_build_refuses_a_local_that_is_not_assigned(tmp_path):
    (tmp_path / "bad.cs").write_text(UNASSIGNED, encoding="utf-8")

    r = _run(["build", "bad.cs", "-o", "out"], tmp_path)
    assert r.returncode != 0
    assert "AP5107" in r.stdout + r.stderr


def test_build_self_check_can_be_turned_off(tmp_path):
    (tmp_path / "good.cs").write_text(UNASSIGNED.replace("Int32 x;", "Int32 x = 1;"), encoding="utf-8")

    for env in ({}, {"APRIL_SELF_CHECK": "0"}):
        r = _run(["build", "good.cs", "-o", "out"], tmp_path, env)
        assert r.returncode == 0, r.stderr


CONSTRAINED = """
using System;
using System.Collections.Generic;

class Box<T> where T : class { public T Value; }
struct Cell<T> where T : struct { public T Value; }
class Sorted<T> where T : IComparable<T> { public T Value; }
class Pair<A, B> where A : class where B : IEquatable<B> { public A First; public B Second; }
class Item : IComparable<Item> { public Int32 CompareTo(Item o) { return 0; } }

class P
{
    [EntryPoint] public static void Main()
    {
        Box<String> a = new Box<String>();
        Cell<Int32> b = new Cell<Int32>();
        Sorted<Int32> c = new Sorted<Int32>();
        Sorted<Item> d = new Sorted<Item>();
        Pair<Item, Int32> e = new Pair<Item, Int32>();
        Console.WriteLine(1);
    }
}
"""


def test_generic_instances_that_meet_their_constraints_are_valid(tmp_path):
    (tmp_path / "c.cs").write_text(CONSTRAINED, encoding="utf-8")
    r = _run(["build", "c.cs", "-o", "out"], tmp_path)
    assert r.returncode == 0, r.stdout + r.stderr

    r = _run(["dump", "verify", "out/c.apl"], tmp_path)
    assert r.returncode == 0 and " 0 not valid" in r.stdout, r.stdout + r.stderr


LIB_OPEN = """
using System;
namespace Gen
{
    public class Box<T> { public T Value; }
    public class Cell<T> { public T Value; }
    public class Sort<T> { public T Value; }
    public class Make<T> { public T Value; }
    public class Raw<T> { public T Value; }
    public class Arr<Int32 N> { public Int32 Len() { return N; } }
    public class Item : IComparable<Item> { public Int32 CompareTo(Item o) { return 0; } }
    public struct Val { public Int32 X; }
    public struct Holder { public String S; }
    public struct Wrap<T> { public T Item; }
    public struct WrapRef { public Wrap<String> W; }
    public class NoCtor { public NoCtor(Int32 x) { } }
    public class Util { public static T Pick<T>(T a) { return a; } }
}
"""

APP_USES = """
import System;
import lib;
using System;
using lib.Gen;
class P
{
    [EntryPoint] public static void Main()
    {
        Box<Val> a = new Box<Val>();
        Cell<Item> b = new Cell<Item>();
        Sort<Val> c = new Sort<Val>();
        Make<NoCtor> d = new Make<NoCtor>();
        Raw<Holder> r = new Raw<Holder>();
        Raw<WrapRef> r2 = new Raw<WrapRef>();
        Raw<Item> r3 = new Raw<Item>();
        Arr<3> e = new Arr<3>();
        Val v = Util.Pick<Val>(new Val());
        Console.WriteLine(1);
    }
}
"""

SOLUTION = """<?xml version="1.0" encoding="utf-8" ?>
<solution><name>s</name><projects>
<project><path>lib/lib.project</path></project>
<project><path>app/app.project</path></projects></solution>
"""


def _project(name, file):
    return '<?xml version="1.0" encoding="utf-8" ?>\n<project><name>%s</name><files><file><path>%s</path></file></files></project>\n' % (name, file)


def test_generic_instances_that_break_the_constraints_are_told(tmp_path):
    # The application is built with a library that has no constraints, then checked against a library that has them: the metadata
    # of the application has instances that the new library does not allow.
    (tmp_path / "lib").mkdir()
    (tmp_path / "app").mkdir()
    (tmp_path / "lib" / "lib.project").write_text(_project("lib", "lib.cs"), encoding="utf-8")
    (tmp_path / "app" / "app.project").write_text(_project("app", "app.cs"), encoding="utf-8")
    (tmp_path / "s.solution").write_text(SOLUTION.replace("</projects></solution>", "</project></projects></solution>"), encoding="utf-8")
    (tmp_path / "lib" / "lib.cs").write_text(LIB_OPEN, encoding="utf-8")
    (tmp_path / "app" / "app.cs").write_text(APP_USES, encoding="utf-8")

    r = _run(["build", "s.solution", "-o", "out1"], tmp_path)
    assert r.returncode == 0, r.stdout + r.stderr
    r = _run(["dump", "verify", "out1/app.apl"], tmp_path)
    assert r.returncode == 0 and " 0 not valid" in r.stdout, r.stdout + r.stderr

    constrained = (LIB_OPEN.replace("Box<T> {", "Box<T> where T : class {").replace("Cell<T> {", "Cell<T> where T : struct {")
                   .replace("Sort<T> {", "Sort<T> where T : IComparable<T> {").replace("Make<T> {", "Make<T> where T : new() {")
                   .replace("Raw<T> {", "Raw<T> where T : unmanaged {").replace("Arr<Int32 N> {", "Arr<Int32 N> where N % 2 == 0 {")
                   .replace("Pick<T>(T a)", "Pick<T>(T a) where T : class"))
    (tmp_path / "lib" / "lib.cs").write_text(constrained, encoding="utf-8")
    r = _run(["build", "lib/lib.project", "-o", "out2"], tmp_path)
    assert r.returncode == 0, r.stdout + r.stderr

    (tmp_path / "out2" / "app.apl").write_bytes((tmp_path / "out1" / "app.apl").read_bytes())
    r = _run(["dump", "verify", "out2/app.apl"], tmp_path)
    assert r.returncode == 1, r.stdout + r.stderr
    for text in ("is not a reference type (class constraint)", "is not a value type (struct constraint)", "is not compatible with IComparable",
                 "(new() constraint)", "(unmanaged constraint)", "do not satisfy the condition N % 2 == 0", "method Gen.Util.Pick"):
        assert text in r.stdout, text + "\n" + r.stdout
    assert "Gen.Raw<Gen.WrapRef>" in r.stdout and "Gen.Raw<Gen.Item>" in r.stdout and "Gen.Raw<Gen.Holder>" in r.stdout
    assert "9 not valid" in r.stdout, r.stdout


UNMANAGED_AND_RANGES = """
using System;

enum Color { Red, Green }
struct Val { public Int32 X; public Double Y; }
struct Wrap<T> { public T Item; public Int32 Z; }
struct Deep { public Wrap<Val> W; public Color C; public Boolean B; }

class Raw<T> where T : unmanaged { public T Value; }
class Small<UInt8 N> where N > 0 { public Int32 Len() { return N; } }
class Cmp<Int16 A, UInt16 B> { }

class P
{
    [EntryPoint] public static void Main()
    {
        Raw<Int32> a = new Raw<Int32>();
        Raw<Color> b = new Raw<Color>();
        Raw<Val> c = new Raw<Val>();
        Raw<Deep> d = new Raw<Deep>();
        Raw<Wrap<Val>> e = new Raw<Wrap<Val>>();
        Raw<Double> f = new Raw<Double>();
        Small<171> s = new Small<171>();
        Cmp<-5, 60001> m = new Cmp<-5, 60001>();
        Console.WriteLine(s.Len());
    }
}
"""


def test_unmanaged_types_and_values_in_range_are_valid(tmp_path):
    import struct
    (tmp_path / "u.cs").write_text(UNMANAGED_AND_RANGES, encoding="utf-8")
    r = _run(["build", "u.cs", "-o", "out"], tmp_path)
    assert r.returncode == 0, r.stdout + r.stderr

    r = _run(["dump", "verify", "out/u.apl"], tmp_path)
    assert r.returncode == 0 and " 0 not valid" in r.stdout, r.stdout + r.stderr

    # A constant that does not fit the type of its param.
    data = (tmp_path / "out" / "u.apl").read_bytes()
    pack = lambda v: struct.pack("<q", v)
    for old, new, text in ((171, 300, "the value 300 of the param N does not fit its type UInt8"),
                           (-5, 40000, "the value 40000 of the param A does not fit its type Int16"),
                           (60001, -1, "the value -1 of the param B does not fit its type UInt16")):
        assert data.count(pack(old)) >= 1
        # (The last one: the table of the metadata has numbers that are the same by chance.)
        at = data.rfind(pack(old))
        (tmp_path / "bad.apl").write_bytes(data[:at] + pack(new) + data[at + 8:])
        r = _run(["dump", "verify", "bad.apl"], tmp_path)
        assert r.returncode == 1 and text in r.stdout, r.stdout + r.stderr
