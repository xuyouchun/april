# Checks of the compiler that refuse a wrong program (an error), or tell about it (a warning), before an assembly is made.

import os
import subprocess

import pytest

import common


def _april():
    return common.get_absolute_path("bin/april.exe") if os.name == "nt" else common.get_absolute_path("bin/april")


def _build(tmp_path, source, name="t"):
    (tmp_path / (name + ".cs")).write_text(source, encoding="utf-8")
    env = dict(os.environ, APRIL_CACHE=str(tmp_path / "cache"))
    return subprocess.run([_april(), "build", name + ".cs", "-o", "out"], capture_output=True, text=True,
                          cwd=tmp_path, env=env, encoding="utf-8")


def _program(body, members=""):
    return "using System;\n" + members + "\nclass P { [EntryPoint] public static void Main() { " + body + " } }\n"


# (the source, the code of the error)
ERRORS = {
    # A constructor is not inherited: B(Int32) is not what new D() calls, and Object() is not either.
    "ctor_not_matched": (_program("var b = new B();", "class B { public B(Int32 x) {} }"), "AP3210"),
    "ctor_not_inherited": (_program("var d = new D();", "class B { public B() {} } class D : B { public D(Int32 x) {} }"), "AP3210"),
    "new_constraint_args": (_program("var a = new A<B>();", "class A<T> where T : new() {} class B { public B(Int32 x) {} }"), "AP6108"),
    "new_constraint_method": (_program("F<B>();", "class B { public B(Int32 x) {} }") .replace("class P {", "class P { static void F<T>() where T : new() {}"), "AP6108"),
}


# The flow of a method: what the verifier would refuse is told by the compiler, with the place in the source code.
ERRORS.update({
    "unassigned_local": (_program("Int32 x; Int32 y = x + 1; Console.WriteLine(y);"), "AP5107"),
    "unassigned_in_one_branch": (_program("Int32 x; if (Environment.TickCount > 0) x = 1; Console.WriteLine(x);"), "AP5107"),
    "unassigned_after_loop": (_program("Int32 x; for (Int32 i = 0; i < 2; i++) x = i; Console.WriteLine(x);"), "AP5107"),
    "unassigned_string": (_program("String s; Console.WriteLine(s);"), "AP5107"),
    "out_not_assigned": (_program("", "").replace("class P {", "class P { static void F(out Int32 a) { Console.WriteLine(1); }"), "AP5108"),
    "out_not_assigned_on_a_path": (_program("").replace("class P {", "class P { static void F(Boolean b, out Int32 a) { if (b) return; a = 1; }"), "AP5108"),
    "break_outside": (_program("break;"), "AP5109"),
    "continue_outside": (_program("continue;"), "AP5110"),
    "continue_in_switch": (_program("switch (1) { case 1: continue; }"), "AP5110"),
    "readonly_assigned": (_program("var r = new R(); r.F = 2;", "class R { public readonly Int32 F = 1; }"), "AP5112"),
    "readonly_assigned_in_method": (_program("", "").replace("class P {", "class P { readonly Int32 g = 1; void M() { g = 2; }"), "AP5112"),
    "readonly_incremented": (_program("var r = new R(); r.F++;", "class R { public readonly Int32 F = 1; }"), "AP5112"),
    "readonly_static_in_instance_constructor": (_program("", "").replace("class P {", "class P { static readonly Int32 g = 1; P() { g = 2; }"), "AP5112"),
    # A reference that does not live after the method.
    "return_ref_local": (_program("", "").replace("class P {", "class P { static ref Int32 F() { Int32 x = 1; return ref x; }"), "AP0902"),
    "return_ref_of_call_that_gets_a_local": (_program("", "").replace("class P {", "class P { static ref Int32 G(ref Int32 a) => ref a; static ref Int32 F() { Int32 x = 1; return ref G(ref x); }"), "AP0902"),
    "ref_local_in_lambda": (_program("Int32[] a = new Int32[2]; ref Int32 r = ref a[0]; Action f = () => { r = 5; }; f();"), "AP5202"),
    "ref_alias_in_lambda": (_program("Int32 x = 1; ref Int32 q = ref x; Action g = () => { q = 7; }; g();"), "AP5202"),
    "switch_falls_through": (_program("switch (1) { case 1: Console.WriteLine(1); case 2: break; }"), "AP5111"),
})


@pytest.mark.parametrize("name", sorted(ERRORS))
def test_error(tmp_path, name):
    source, code = ERRORS[name]
    r = _build(tmp_path, source)
    assert r.returncode != 0, r.stdout
    assert code in r.stdout + r.stderr


def test_default_constructor_is_still_there(tmp_path):
    r = _build(tmp_path, _program("var b = new B(); var d = new D();", "class B { } class D : B { }"))
    assert r.returncode == 0, r.stdout + r.stderr


# Programs that are right and look like the wrong ones.
RIGHT = {
    "assigned_in_both_branches": "Int32 x; if (Environment.TickCount > 0) x = 1; else x = 2; Console.WriteLine(x);",
    "assigned_by_out": "Int32 x; Int32.TryParse(\"5\", out x); Console.WriteLine(x);",
    "assigned_by_out_and": "Int32 x; if (Environment.TickCount > -1 && Int32.TryParse(\"5\", out x)) Console.WriteLine(x);",
    "assigned_in_while_true": "Int32 x; while (true) { x = 1; break; } Console.WriteLine(x);",
    "assigned_in_try_finally": "Int32 x; try { x = 1; } finally { Console.WriteLine(2); } Console.WriteLine(x);",
    "assigned_in_switch": "Int32 x; switch (Environment.TickCount) { case 1: x = 1; break; default: x = 2; break; } Console.WriteLine(x);",
    "assigned_after_return_path": "Int32 x; if (Environment.TickCount < -5) { return; } x = 1; Console.WriteLine(x);",
    "struct_local": "Pair p; p.A = 1; Console.WriteLine(p.A); Pair q; Console.WriteLine(q.A);",
    "readonly_in_constructor": "var r = new R(3); Console.WriteLine(r.F);",
    "goto_case": "switch (1) { case 1: Console.WriteLine(1); goto case 2; case 2: break; }",
    "break_in_loop_and_switch": "for (Int32 i = 0; i < 3; i++) { switch (i) { case 1: continue; default: break; } if (i == 2) break; }",
    "empty_cases_share": "switch (1) { case 1: case 2: Console.WriteLine(1); break; }",
}


@pytest.mark.parametrize("name", sorted(RIGHT))
def test_right(tmp_path, name):
    r = _build(tmp_path, _program(RIGHT[name], "struct Pair { public Int32 A; } class R { public readonly Int32 F = 1; public static readonly Int32 S; static R() { S = 5; } public R(Int32 f) { F = f; } }"))
    assert r.returncode == 0, r.stdout + r.stderr
    assert "warning" not in r.stdout + r.stderr


def test_out_param_assigned(tmp_path):
    members = "class Q { public static void F(Boolean b, out Int32 a) { if (b) { a = 1; return; } a = 2; } }"
    r = _build(tmp_path, _program("Int32 v; Q.F(true, out v); Console.WriteLine(v);", members))
    assert r.returncode == 0, r.stdout + r.stderr


def test_unreachable_code_is_a_warning(tmp_path):
    r = _build(tmp_path, _program("Console.WriteLine(1); return; Console.WriteLine(2);"))
    assert r.returncode == 0, r.stdout + r.stderr
    assert "AP4015" in r.stdout + r.stderr

    r = _build(tmp_path, _program("while (true) { } Console.WriteLine(2);"))
    assert r.returncode == 0 and "AP4015" in r.stdout + r.stderr


def test_the_error_has_the_place_in_the_source(tmp_path):
    r = _build(tmp_path, _program("Int32 x; Console.WriteLine(x);"))
    assert "t.cs:3" in r.stdout + r.stderr


def test_c_has_the_fall_through(tmp_path):
    source = """import System;
using System;
using language c; using language csharp;
class P
{
    [EntryPoint] public static void Main()
    {
        <%c
        {
            int x = 1;
            switch (x) { case 1: Console.WriteLine("a"); case 2: Console.WriteLine("b"); break; }
        }
        %>
    }
}
"""
    r = _build(tmp_path, source)
    assert r.returncode == 0, r.stdout + r.stderr


def test_return_ref_of_a_call_that_gets_a_ref_param(tmp_path):
    source = _program("Int32[] a = new Int32[2]; Console.WriteLine(H(ref a[0]));", "").replace(
        "class P {", "class P { static ref Int32 G(ref Int32 a) => ref a; static ref Int32 H(ref Int32 b) { return ref G(ref b); }")
    r = _build(tmp_path, source)
    assert r.returncode == 0, r.stdout + r.stderr
