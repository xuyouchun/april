#! /usr/bin/python

# Tests of the build of the files by many threads (APRIL_JOBS): the files of a program are read and parsed
# at the same time when there are enough of them, and the result must be the one of one thread: the same
# assembly, byte for byte, and the same diagnostics in the same order (the order of the files).

import os
import subprocess
import sys

import pytest

import common

FILES = 16
CLASSES_PER_FILE = 3

HEAD = """import System;

using System;
using System.Collections;
using System.Linq;
using language csharp; using language lq;

"""

CLASS = """class C%(n)d
{
    private Int32 a;
    private String name;
    private List<Int32> items = new List<Int32>();

    public C%(n)d()
    {
        a = %(n)d;
        name = "c%(n)d";
    }

    public Int32 Sum(Int32 n)
    {
        Int32 total = 0;
        for (Int32 i = 0; i < n; i++)
        {
            if (i %% 2 == 0)
                total += i * a;
            else
                total ^= i;
        }

        return total;
    }

    public String Describe(Int32 x)
    {
        switch (x)
        {
            case 0: return name + "-zero";
            case 1: return name + "-one";
            default: return name + "-" + x;
        }
    }

    public Int32 Count(Int32 limit)
    {
        items.Clear();
        for (Int32 i = 0; i < limit; i++)
            items.Add(i * a);

        Func<Int32, Int32> twice = v => v * 2 + a;
        Int32 result = 0;
        foreach (Int32 item in items)
            result += twice(item);

        return result + Sum(limit);
    }
%(query)s}

"""

QUERY = """
    public Int32 Query(Int32[] xs)
    {
        return (<%%lq from x in xs where x > a orderby x descending select x * 2 %%>).Count();
    }
"""

MAIN = """import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(new C0().Count(3));
    }
}
"""


def _april():
    path = common.get_april_path()
    return path + ".exe" if sys.platform == "win32" else path


def _write_program(directory):
    """Writes the files of a program that is big enough for the parallel build (32 K chars), some of them have blocks of another language."""
    paths = []
    for k in range(FILES):
        text = HEAD
        for j in range(CLASSES_PER_FILE):
            n = k * CLASSES_PER_FILE + j
            text += CLASS % { "n": n, "query": (QUERY % {}) if (k % 4 == 0 and j == 0) else "" }

        if k == 0:
            text += MAIN.split("using System;\n", 1)[1]

        path = os.path.join(str(directory), "f%02d.cs" % k)
        with open(path, "w", newline="\n") as f:
            f.write(text)

        paths.append(path)

    return paths


def _edit(path, old, new):
    with open(path, newline="") as f:
        text = f.read()

    assert old in text
    with open(path, "w", newline="") as f:
        f.write(text.replace(old, new, 1))


def _build(paths, out, jobs, times=False):
    env = dict(os.environ, APRIL_JOBS=str(jobs))
    env.pop("APRIL_TIMES_T0", None)
    if times:
        env["APRIL_TIMES"] = "1"
    else:
        env.pop("APRIL_TIMES", None)

    result = subprocess.run([_april(), "build"] + paths + ["-o", str(out)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors="replace", env=env, timeout=600)
    return result.returncode, result.stdout


def _read(path):
    with open(path, "rb") as f:
        return f.read()


class TestParallelBuild:
    def test_threads_are_used(self, tmp_path):
        """The program is big enough: with many jobs the syntax is built in parallel, with one it is not."""
        paths = _write_program(tmp_path)

        code, text = _build(paths, tmp_path / "out_many", 4, times=True)
        assert code == 0, text
        assert "syntax of the files, in parallel" in text

        code, text = _build(paths, tmp_path / "out_one", 1, times=True)
        assert code == 0, text
        assert "syntax of the files, in parallel" not in text

    @pytest.mark.parametrize("jobs", [2, 4, 8])
    def test_same_assembly(self, tmp_path, jobs):
        """The assembly of many threads is the one of one thread, byte for byte."""
        paths = _write_program(tmp_path)

        code, text = _build(paths, tmp_path / "out_one", 1)
        assert code == 0, text

        code, text = _build(paths, tmp_path / "out_many", jobs)
        assert code == 0, text

        names = sorted(os.listdir(str(tmp_path / "out_one")))
        assert names == sorted(os.listdir(str(tmp_path / "out_many")))
        assert names

        for name in names:
            assert _read(str(tmp_path / "out_one" / name)) == _read(str(tmp_path / "out_many" / name)), name

    def test_same_assembly_every_time(self, tmp_path):
        """Two builds with many threads give the same assembly (the names that are made while the files are built do not depend on who was first)."""
        paths = _write_program(tmp_path)

        outputs = []
        for k in range(3):
            code, text = _build(paths, tmp_path / ("out%d" % k), 8)
            assert code == 0, text
            outputs.append(_read(str(tmp_path / ("out%d" % k) / "f00.apl")))

        assert outputs[0] == outputs[1] == outputs[2]

    def test_syntax_errors_in_order(self, tmp_path):
        """Errors of the syntax of many files: the same text as one thread, and the first file that has an error is the one that is told."""
        paths = _write_program(tmp_path)
        _edit(paths[9], "public Int32 Sum(Int32 n)", "public Int32 Sum((Int32 n)")
        _edit(paths[5], "public Int32 Sum(Int32 n)", "public Int32 Sum((Int32 n)")

        code1, text1 = _build(paths, tmp_path / "out_one", 1)
        code2, text2 = _build(paths, tmp_path / "out_many", 8)

        assert code1 != 0 and code2 != 0
        assert text1 == text2
        assert "f05.cs" in text1

    def test_semantic_errors_in_order(self, tmp_path):
        """Errors of the meaning of the code in many files: the same diagnostics as one thread, in the order of the files."""
        paths = _write_program(tmp_path)
        for k in (11, 3, 7):
            _edit(paths[k], "return result + Sum(limit);", "return result + Missing(limit);")

        code1, text1 = _build(paths, tmp_path / "out_one", 1)
        code2, text2 = _build(paths, tmp_path / "out_many", 8)

        assert code1 != 0 and code2 != 0
        assert text1 == text2

        # These errors tell the class, not the file: the first class of file k is C(3 * k).
        positions = [text1.find('"f00.C%d"' % (CLASSES_PER_FILE * k)) for k in (3, 7, 11)]
        assert all(p >= 0 for p in positions), text1
        assert positions == sorted(positions)

    def test_warnings_and_errors_mixed(self, tmp_path):
        """A syntax error in one file and a meaning error in another: same output with any number of threads."""
        paths = _write_program(tmp_path)
        _edit(paths[2], "return result + Sum(limit);", "return result + Missing(limit);")
        _edit(paths[12], "public String Describe(Int32 x)", "public String Describe(Int32 x")

        code1, text1 = _build(paths, tmp_path / "out_one", 1)
        code2, text2 = _build(paths, tmp_path / "out_many", 3)

        assert code1 != 0 and code2 != 0
        assert text1 == text2
