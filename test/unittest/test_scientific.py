#! /usr/bin/python

import os
import re
import subprocess

import pytest
import common


@pytest.fixture(scope="module")
def library(tmp_path_factory):
    """System.ScientificComputing.apl, made from core_lib/System.ScientificComputing."""
    out = tmp_path_factory.mktemp("scientific")
    solution = os.path.join(common.get_root_path(), "core_lib", "System.ScientificComputing", "ScientificComputing.solution")

    r = subprocess.run([common.get_april_path(), "compile", solution, "-o", str(out)], stdout=subprocess.PIPE,
                       stderr=subprocess.STDOUT, universal_newlines=True, errors="replace")
    assert r.returncode == 0, r.stdout

    return str(out / "System.ScientificComputing.apl")


def _environment():
    """The environment of the programs: the directory of OpenBLAS (APRIL_LIB_PATH) when it is installed (OPENBLAS_DIR, or the one of MSYS2), so that the
    functions of BLAS are the ones that are used; without it the library does the work itself."""
    env = dict(os.environ)

    for directory in (os.environ.get("OPENBLAS_DIR"), "C:/msys64/clang64/bin", "/usr/lib/x86_64-linux-gnu", "/usr/local/lib"):
        if directory and any(os.path.exists(os.path.join(directory, name)) for name in ("libopenblas.dll", "libopenblas.so", "libopenblas.dylib")):
            env["APRIL_LIB_PATH"] = directory + os.pathsep + env.get("APRIL_LIB_PATH", "")
            break

    return env


def _tests_path():
    return os.path.join(common.get_test_path(), "core_lib", "System.ScientificComputing")


def _cases(directory):
    return sorted(f for f in os.listdir(os.path.join(_tests_path(), directory)) if f.endswith(".cs"))


def _expect(path):
    lines, inside = [], False

    with open(path, "r") as f:
        for line in f:
            if re.match(r"\s*/\*\s*EXPECT", line):
                inside = True
            elif inside and re.match(r"\s*\*/", line):
                break
            elif inside:
                lines.append(line.rstrip("\r\n"))

    assert inside, "no EXPECT block in " + path
    return "\n".join(lines).strip("\n")


class TestScientific:
    """System.ScientificComputing: the programs of scientific/ run with the interpreter and as native programs; their output is the EXPECT block."""

    @pytest.fixture(params=_cases(""))
    def code_file(self, request):
        return request.param

    @pytest.mark.parametrize("mode", ["interpret", "native"])
    def test_scientific(self, code_file, mode, library):
        path = os.path.join(_tests_path(), code_file)
        command = [common.get_april_path(), "run"] + (["--interpret"] if mode == "interpret" else []) + [path, library]

        r = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", env=_environment())
        assert r.returncode == 0, r.stdout[-4000:]

        result = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout).replace("\r", "").strip("\n")
        assert result == _expect(path), result


class TestScientificErrors:
    """The mistakes of the sizes are errors of the compiler: the programs of core_lib/System.ScientificComputing/errors/ do not compile, and the message has the text of EXPECT_ERROR."""

    @pytest.fixture(params=_cases("errors"))
    def code_file(self, request):
        return request.param

    def test_error(self, code_file, library):
        path = os.path.join(_tests_path(), "errors", code_file)

        with open(path, "r") as f:
            pattern = re.search(r"EXPECT_ERROR (.*?) \*/", f.read()).group(1)

        r = subprocess.run([common.get_april_path(), "run", "--interpret", path, library], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors="replace")
        output = re.sub(r"\[[0-9;]*m", "", r.stdout)

        assert r.returncode != 0, output
        assert re.search(pattern, output), output
