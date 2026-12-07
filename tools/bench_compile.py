#! /usr/bin/python
"""Measures the compile of the compiler (`april build`): the time of programs of growing size, of files that have more languages, and of the library.

    python tools/bench_compile.py                    # all the cases (the median of 5 runs of each)
    python tools/bench_compile.py scale merge        # the groups that have these texts in their names
    python tools/bench_compile.py --runs 9           # more runs
    python tools/bench_compile.py --save out.json    # writes the numbers
    python tools/bench_compile.py --compare out.json # the numbers that were saved, and the change of each
    python tools/bench_compile.py --keep dir         # keeps the generated sources in the directory

The groups:
    floor    a program with one line: the cost of the start of april and of the load of the library
    scale    the same kind of code, 1x 4x 16x 64x: the time must grow in a line (a bend is a quadratic place)
    merge    the same code with `using language` of 0, 1, 2, 3 members: what the readers of more languages and the merged patterns cost
    block    the same code with an embedded block <%lq ... %> in each class: the cost of the code of other languages
    library  the library System (core_lib/System/System.project)

The time is the one of `april build` (a process): the start of the process is in all the cases (see `floor`). The sources are generated, so a
change of the generator changes the numbers: compare runs of the same version of this file.
"""

import argparse
import json
import os
import statistics
import subprocess
import sys
import tempfile
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def april():
    path = os.path.join(ROOT, "bin", "april")
    return path + ".exe" if sys.platform == "win32" else path


# ---------------------------------------------------------------------------------------------------------------------------------------------
# The sources

def klass(k, with_blocks):
    """A class that has what a program has: fields, methods with loops, a generic list, a lambda, strings, a switch, a try."""
    lines = [
        "class C%d" % k,
        "{",
        "    Int32 a = %d;" % k,
        "    String name = \"c%d\";" % k,
        "    List<Int32> items = new List<Int32>();",
        "",
        "    public Int32 Sum(Int32 n)",
        "    {",
        "        Int32 total = 0;",
        "        for (Int32 i = 0; i < n; i++)",
        "        {",
        "            if (i % 3 == 0)",
        "                total += i * a;",
        "            else if (i % 3 == 1)",
        "                total -= i;",
        "            else",
        "                total ^= i;",
        "        }",
        "",
        "        return total;",
        "    }",
        "",
        "    public String Describe(Int32 x)",
        "    {",
        "        switch (x)",
        "        {",
        "            case 0: return name + \"-zero\";",
        "            case 1: return name + \"-one\";",
        "            case 2: return name + \"-two\";",
        "            default: return name + \"-\" + x;",
        "        }",
        "    }",
        "",
        "    public Int32 Count(Int32 limit)",
        "    {",
        "        items.Clear();",
        "        for (Int32 i = 0; i < limit; i++)",
        "            items.Add(i * a);",
        "",
        "        Func<Int32, Int32> twice = v => v * 2 + a;",
        "        Int32 result = 0;",
        "        foreach (Int32 item in items)",
        "            result += twice(item);",
        "",
        "        try",
        "        {",
        "            result += Sum(limit) / (limit - limit + 1);",
        "        }",
        "        catch (Exception)",
        "        {",
        "            result = -1;",
        "        }",
        "",
        "        return result;",
        "    }",
    ]

    if with_blocks:
        lines += [
            "",
            "    public Int32 Query(Int32[] xs)",
            "    {",
            "        return (<%lq from x in xs where x > a orderby x descending select x * 2 %>).Count();",
            "    }",
        ]

    lines += ["}", ""]
    return lines


def source(classes, languages=(), with_blocks=False):
    lines = ["import System;", "", "using System;", "using System.Collections;", "using System.Linq;"]
    lines += ["using language %s;" % language for language in languages]
    lines += [""]

    for k in range(classes):
        lines += klass(k, with_blocks)

    lines += [
        "class Program",
        "{",
        "    [EntryPoint]",
        "    public static void Main()",
        "    {",
        "        Int32 total = 0;",
    ]

    for k in range(classes):
        lines.append("        total += new C%d().Count(3);" % k)

    lines += ["        Console.WriteLine(total);", "    }", "}", ""]
    return "\n".join(lines)


FLOOR = "import System;\nusing System;\nclass Program { [EntryPoint] public static void Main() { Console.WriteLine(1); } }\n"

CASES = []


def add(group, name, make):
    CASES.append((group, name, make))


add("floor", "floor", lambda: FLOOR)

for factor in (1, 4, 16, 64):
    add("scale", "scale-%03d" % factor, (lambda f: lambda: source(f * 4))(factor))

add("merge", "merge-0-cs", lambda: source(64))
add("merge", "merge-1-lq", lambda: source(64, ["lq"]))
add("merge", "merge-2-lq-lm", lambda: source(64, ["lq", "lm"]))
add("merge", "merge-3-lq-lm-c", lambda: source(64, ["lq", "lm", "c"]))

add("block", "block-0", lambda: source(64))
add("block", "block-1", lambda: source(64, with_blocks=True))


# ---------------------------------------------------------------------------------------------------------------------------------------------

PHASES = [("references", "references, languages"), ("ast", "tokens, syntax, ast nodes"), ("walk", "walk (types, members, bodies)"),
          ("write", "write (xil, assembly)"), ("compile", "compile"), ("main", "done (the destruction")]


def build(args, cwd=None, timeout=1800):
    """One build: the time of the process, and the times of the phases that the compiler tells (APRIL_TIMES=1, include/phase_times.h)."""
    env = dict(os.environ, APRIL_TIMES="1")
    env.pop("APRIL_TIMES_T0", None)
    start = time.perf_counter()
    result = subprocess.run([april(), "build"] + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True,
                            errors="replace", cwd=cwd, timeout=timeout, env=env)
    elapsed = time.perf_counter() - start

    phases = {}
    for line in result.stdout.splitlines():
        if not line.startswith("[times]"):
            continue

        for key, text in PHASES:
            if text in line:
                numbers = line.replace("[times]", "").split("ms")
                # "done" has only the time of the mark (from the start of main); the others have the time of the phase after the name.
                phases[key] = float(numbers[0]) if key == "main" else float(numbers[-2].split()[-1])

    return elapsed, result, phases


def measure(args, runs, cwd=None):
    times, phases = [], {key: [] for key, _ in PHASES}
    for _ in range(runs):
        elapsed, result, found = build(args, cwd)
        if result.returncode != 0:
            return None, result.stdout, None

        times.append(elapsed * 1000)
        for key, value in found.items():
            phases[key].append(value)

    return times, "", {key: statistics.median(values) for key, values in phases.items() if values}


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("names", nargs="*", help="texts of the names of the groups or the cases")
    parser.add_argument("--runs", type=int, default=5)
    parser.add_argument("--save", help="writes the numbers to a file")
    parser.add_argument("--compare", help="reads the numbers of a file, and tells the change")
    parser.add_argument("--keep", help="a directory where the sources are kept")
    options = parser.parse_args()

    saved = {}
    if options.compare:
        with open(options.compare) as f:
            saved = json.load(f)

    results = {}
    work = options.keep or tempfile.mkdtemp(prefix="bench_compile_")
    os.makedirs(work, exist_ok=True)

    def wanted(group, name):
        return not options.names or any(text in group or text in name for text in options.names)

    print("%-20s %10s %10s %10s %8s" % ("case", "median ms", "min ms", "lines", "change") if saved else
          "%-20s %10s %10s %10s" % ("case", "median ms", "min ms", "lines"))

    for group, name, make in CASES:
        if not wanted(group, name):
            continue

        text = make()
        path = os.path.join(work, name + ".cs")
        with open(path, "w", newline="\n") as f:
            f.write(text)

        out = os.path.join(work, name + "-out")
        times, error, phases = measure([path, "-o", out], options.runs, cwd=work)
        lines = text.count("\n")

        if times is None:
            print("%-20s FAILED\n%s" % (name, error[:600]))
            continue

        median = statistics.median(times)
        results[name] = {"ms": median, "min": min(times), "lines": lines, "phases": phases}

        row = "%-20s %10.0f %10.0f %10d" % (name, median, min(times), lines)
        if name in saved:
            row += " %+7.1f%%" % ((median / saved[name]["ms"] - 1) * 100)

        print(row)

    if wanted("library", "library"):
        project = os.path.join(ROOT, "core_lib", "System", "System.project")
        out = os.path.join(work, "library-out")
        times, error, phases = measure([project, "-o", out], max(1, options.runs // 3))

        if times is None:
            print("%-20s FAILED\n%s" % ("library", error[:600]))
        else:
            median = statistics.median(times)
            results["library"] = {"ms": median, "min": min(times), "lines": 0, "phases": phases}
            row = "%-20s %10.0f %10.0f %10s" % ("library", median, min(times), "-")
            if "library" in saved:
                row += " %+7.1f%%" % ((median / saved["library"]["ms"] - 1) * 100)

            print(row)

    # The phases of each case: what the compiler tells (the median), and what is outside of main (the start of the process, the end of it).
    if results:
        print("\nphases (ms, the median): ast = tokens + syntax + nodes, walk = types, members, bodies, write = xil and assembly,")
        print("main = from the start of main to its end (it has the destruction of the objects); outside = wall - main (the start of the process)")
        print("%-20s %7s %7s %7s %7s %7s %9s" % ("case", "refs", "ast", "walk", "write", "main", "outside"))
        for name, r in results.items():
            f = r.get("phases") or {}
            print("%-20s %7.0f %7.0f %7.0f %7.0f %7.0f %9.0f" % (name, f.get("references", 0), f.get("ast", 0), f.get("walk", 0), f.get("write", 0),
                                                             f.get("main", 0), r["ms"] - f.get("main", 0)))

    # The growth: the time of a case over the one before it (the sources are 4x each).
    scale = [results[k] for k in sorted(results) if k.startswith("scale-")]
    if len(scale) >= 3:
        floor = results.get("floor", {"ms": 0})["ms"]
        print("\ngrowth of `scale` (the time without the floor; 4x code each step, 4.0 is a line):")
        for before, after, name in zip(scale, scale[1:], sorted(k for k in results if k.startswith("scale-"))[1:]):
            print("  %-12s x%.2f" % (name, (after["ms"] - floor) / max(before["ms"] - floor, 1)))

    if options.save:
        with open(options.save, "w") as f:
            json.dump(results, f, indent=2)


if __name__ == "__main__":
    main()
