#! /usr/bin/python

# Tests of the ranges of metadata that are too long for the count of a ref (X_REF_INDIRECT = 511, modules/core/__xil.h): a type that has 511 methods (fields,
# properties, nested types) or more has them in the table `range` (mt_range_t: the index and the count in 32 bits). The sources are made here: a class that has
# N methods, N fields, N properties and N nested classes, a base class of N virtual methods and the class that overrides them, an interface of N methods, a
# struct of N fields (its layout), and a type of N methods and fields in an assembly that is a library.

import os
import subprocess

import pytest

import common
from test_cli import _april, native, clang


def _april_run(args, cache, cwd):
    env = dict(os.environ)
    env["APRIL_CACHE"] = str(cache)
    env["PYTHONIOENCODING"] = "utf-8"

    return subprocess.run([_april()] + args, cwd=str(cwd), env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True,
                          encoding="utf-8", errors="replace")


def _source(n):
    """The program: every kind of member, N of each, and a use of the first, a middle one and the last."""
    last, mid = n - 1, n // 2
    out = ["import System;", "using System;", ""]

    # A class of N fields, N properties, N methods and N nested classes.
    out += ["class Big", "{"]
    out += ["    public static Int32 F%d = %d;" % (k, k) for k in range(n)]
    out += ["    public static Int32 P%d { get { return %d; } }" % (k, k * 3) for k in range(n)]
    out += ["    public static Int32 M%d(Int32 x) { return x + %d; }" % (k, k) for k in range(n)]
    out += ["    public class N%d { public static Int32 Get() { return %d; } }" % (k, k * 5) for k in range(n)]
    out += ["}", ""]

    # N virtual methods, overridden; N methods of an interface.
    out += ["class Base", "{"]
    out += ["    public virtual Int32 V%d() { return %d; }" % (k, k) for k in range(n)]
    out += ["}", "", "class Derived : Base", "{"]
    out += ["    public override Int32 V%d() { return %d; }" % (k, k + 1000) for k in range(n)]
    out += ["}", "", "interface IBig", "{"]
    out += ["    Int32 I%d();" % k for k in range(n)]
    out += ["}", "", "class Impl : IBig", "{"]
    out += ["    public Int32 I%d() { return %d; }" % (k, k + 2000) for k in range(n)]
    out += ["}", ""]

    # A struct of N fields: the offsets of the fields.
    out += ["struct Wide", "{"]
    out += ["    public Int32 A%d;" % k for k in range(n)]
    out += ["}", ""]

    out += ["class Program", "{", "    [EntryPoint]", "    public static void Main()", "    {"]
    out += ["        Console.WriteLine(Big.M0(1) + \" \" + Big.M%d(1) + \" \" + Big.M%d(1));" % (mid, last)]
    out += ["        Console.WriteLine(Big.F0 + \" \" + Big.F%d + \" \" + Big.F%d);" % (mid, last)]
    out += ["        Console.WriteLine(Big.P0 + \" \" + Big.P%d + \" \" + Big.P%d);" % (mid, last)]
    out += ["        Console.WriteLine(Big.N0.Get() + \" \" + Big.N%d.Get() + \" \" + Big.N%d.Get());" % (mid, last)]
    out += ["        Base b = new Derived();"]
    out += ["        Console.WriteLine(b.V0() + \" \" + b.V%d() + \" \" + b.V%d());" % (mid, last)]
    out += ["        IBig i = new Impl();"]
    out += ["        Console.WriteLine(i.I0() + \" \" + i.I%d() + \" \" + i.I%d());" % (mid, last)]
    out += ["        Wide w = new Wide();"]
    out += ["        w.A0 = 1; w.A%d = 20; w.A%d = 300;" % (mid, last)]
    out += ["        Console.WriteLine(w.A0 + \" \" + w.A%d + \" \" + w.A%d + \" \" + w.A%d);" % (mid, last, mid - 1)]
    out += ["    }", "}", ""]

    return "\n".join(out)


def _expect(n):
    last, mid = n - 1, n // 2
    return "\n".join([
        "1 %d %d" % (mid + 1, last + 1),
        "0 %d %d" % (mid, last),
        "0 %d %d" % (mid * 3, last * 3),
        "0 %d %d" % (mid * 5, last * 5),
        "1000 %d %d" % (mid + 1000, last + 1000),
        "2000 %d %d" % (mid + 2000, last + 2000),
        "1 20 300 0",
    ])


def _write(tmp_path, n):
    source = tmp_path / ("ranges%d.cs" % n)
    source.write_text(_source(n))
    return source


def _run(tmp_path, n, mode):
    r = _april_run(["run", mode, str(_write(tmp_path, n))], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout[-3000:]
    assert r.stdout.replace("\r", "").strip() == _expect(n)


# The limits: 510 items are the greatest direct range, 511 is the first indirect.
@pytest.mark.parametrize("n", [5, 510, 511, 512, 700])
def test_member_ranges_interpret(tmp_path, n):
    _run(tmp_path, n, "--interpret")


@native
@pytest.mark.parametrize("n", [511, 700])
def test_member_ranges_jit(tmp_path, n):
    _run(tmp_path, n, "--jit")


@clang
def test_member_ranges_executable(tmp_path):
    n = 700
    source = _write(tmp_path, n)
    exe = tmp_path / "ranges.exe"

    r = _april_run(["build", "--native", "-o", str(exe), str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout[-3000:]

    run = subprocess.run([str(exe)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")
    assert run.stdout.replace("\r", "").strip() == _expect(n)


# The ranges of the other tables (the params of a method) are still short: more items are a clear error, not a broken assembly.
def test_params_overlimit(tmp_path):
    n = 600
    params = ", ".join("Int32 a%d" % k for k in range(n))
    source = tmp_path / "params.cs"
    source.write_text("import System;\nusing System;\n\nclass Program\n{\n    static Int32 F(%s) { return 0; }\n\n    [EntryPoint]\n"
                      "    public static void Main() { Console.WriteLine(1); }\n}\n" % params)

    r = _april_run(["run", "--interpret", str(source)], tmp_path / "cache", tmp_path)
    assert r.returncode != 0
    assert "overlimit" in r.stdout


# A library (the reader of the compiler loads it, not the interpreter): a class of N methods, fields and properties, used by a program that imports it.
@pytest.mark.parametrize("n", [510, 600])
def test_member_ranges_in_a_library(tmp_path, n):
    lines = ["import System;", "using System;", "", "namespace Wide", "{", "public static class Big", "{"]
    lines += ["    public static Int32 F%d = %d;" % (k, k) for k in range(n)]
    lines += ["    public static Int32 P%d { get { return %d; } }" % (k, k * 3) for k in range(n)]
    lines += ["    public static Int32 M%d(Int32 x) { return x + %d; }" % (k, k) for k in range(n)]
    lines += ["}", "}", ""]

    library = tmp_path / "wide.cs"
    library.write_text("\n".join(lines))

    r = _april_run(["build", str(library), "-o", str(tmp_path)], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout[-3000:]

    program = tmp_path / "use.cs"
    program.write_text("import System;\nimport wide;\n\nusing System;\nusing wide.Wide;\n\nclass Program\n{\n    [EntryPoint]\n    public static void Main()\n    {\n"
                       "        Console.WriteLine(Big.M0(1) + \" \" + Big.M%d(1) + \" \" + Big.F%d + \" \" + Big.P%d);\n    }\n}\n" % (n - 1, n - 1, n - 1))

    r = _april_run(["run", "--interpret", str(program), str(tmp_path / "wide.apl")], tmp_path / "cache", tmp_path)
    assert r.returncode == 0, r.stdout[-3000:]
    assert r.stdout.replace("\r", "").strip() == "1 %d %d %d" % (n, n - 1, (n - 1) * 3)
