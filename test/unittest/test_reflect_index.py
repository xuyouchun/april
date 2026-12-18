# The indexes of reflection (include/modules/reflect_index.h): a type that has many members is searched by name through an index;
# the number of the indexes and their age are limited. The counters are printed when the program ends (APRIL_REFLECT_INDEX_STATS=1).

import os
import re
import subprocess

import common


def _methods(count):
    return "\n".join("    public Int32 M%d(Int32 a) { return a + %d; }" % (k, k) for k in range(count))


# Six classes of 20 methods: each is searched 5 times by name, the third search builds the index.
SIX = """
using System;
using System.Reflection;
""" + "\n".join("class C%d {\n%s\n}" % (k, _methods(20)) for k in range(6)) + """
class P
{
    [EntryPoint] public static void Main()
    {
        Type[] types = new Type[] { typeof(C0), typeof(C1), typeof(C2), typeof(C3), typeof(C4), typeof(C5) };
        Int32 found = 0;
        for (Int32 round = 0; round < 5; round++)
            for (Int32 k = 0; k < types.Length; k++)
                found += types[k].GetMethods("M7").Length;

        Console.WriteLine(found);
    }
}
"""

# Two classes: the first one is used, then the program waits, then the second one is used (the sweep runs inside the searches).
IDLE = """
using System;
using System.Reflection;
using System.Threading;
""" + "\n".join("class C%d {\n%s\n}" % (k, _methods(20)) for k in range(2)) + """
class P
{
    [EntryPoint] public static void Main()
    {
        for (Int32 k = 0; k < 5; k++) typeof(C0).GetMethods("M3");
        Thread.Sleep(300);
        for (Int32 k = 0; k < 5; k++) typeof(C1).GetMethods("M3");
        Console.WriteLine("done");
    }
}
"""


def _run(tmp_path, source, env_extra):
    source_file = tmp_path / "p.cs"
    source_file.write_text(source, encoding="utf-8")

    april = common.get_absolute_path("bin/april.exe" if os.name == "nt" else "bin/april")
    env = dict(os.environ, APRIL_CACHE=str(tmp_path / "cache"), APRIL_REFLECT_INDEX_STATS="1")
    env.update(env_extra)

    built = subprocess.run([april, "build", str(source_file), "-o", str(tmp_path / "out")], capture_output=True, text=True,
                           cwd=tmp_path, env=env, encoding="utf-8")
    assert built.returncode == 0, built.stdout + built.stderr

    ran = subprocess.run([april, "run", "--interpret", str(tmp_path / "out" / "p.apl")], capture_output=True, text=True,
                         cwd=tmp_path, env=env, encoding="utf-8")
    assert ran.returncode == 0, ran.stdout + ran.stderr

    match = re.search(r"reflect index: linear (\d+), indexed (\d+), built (\d+), dropped (\d+) \(full\) (\d+) \(idle\), "
                      r"sweeps (\d+), living (\d+) \(at most (\d+)\), (\d+) bytes", ran.stderr)
    assert match, ran.stderr

    keys = ["linear", "indexed", "built", "full", "idle", "sweeps", "living", "most", "bytes"]
    return ran.stdout.strip(), dict(zip(keys, map(int, match.groups())))


class TestReflectIndex:

    def test_the_index_is_built_after_the_third_search(self, tmp_path):
        out, stats = _run(tmp_path, SIX, {})
        assert out == "30"
        assert stats["built"] == 6 and stats["living"] == 6 and stats["full"] == 0
        # Two searches of each type are linear (counting), the other three use the index.
        assert stats["indexed"] >= 6 * 3 and stats["bytes"] > 0

    def test_a_small_type_has_no_index(self, tmp_path):
        out, stats = _run(tmp_path, SIX, {"APRIL_REFLECT_INDEX_MIN_MEMBERS": "1000"})
        assert out == "30"
        assert stats["built"] == 0 and stats["indexed"] == 0

    def test_the_indexes_are_limited(self, tmp_path):
        out, stats = _run(tmp_path, SIX, {"APRIL_REFLECT_INDEX_MAX": "2"})
        assert out == "30"
        assert stats["living"] <= 2 and stats["most"] == 2
        assert stats["full"] >= 1                       # the oldest indexes were dropped for the limit

    def test_the_memory_is_limited(self, tmp_path):
        out, stats = _run(tmp_path, SIX, {"APRIL_REFLECT_INDEX_BYTES": "1"})
        assert out == "30"
        assert stats["built"] == 0 and stats["living"] == 0     # no index fits: all searches are linear

    def test_an_index_that_is_not_used_is_dropped(self, tmp_path):
        out, stats = _run(tmp_path, IDLE, {"APRIL_REFLECT_INDEX_IDLE_MS": "100", "APRIL_REFLECT_INDEX_SWEEP_MS": "10",
                                           "APRIL_REFLECT_INDEX_SWEEP_EVERY": "1"})
        assert out == "done"
        assert stats["idle"] >= 1 and stats["built"] == 2

    def test_an_index_that_is_used_stays(self, tmp_path):
        out, stats = _run(tmp_path, IDLE, {})
        assert stats["idle"] == 0 and stats["living"] == 2
