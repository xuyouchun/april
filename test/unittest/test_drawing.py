#! /usr/bin/python

import os
import re
import subprocess

import pytest
import common


@pytest.fixture(scope="module")
def library(tmp_path_factory):
    """System.Drawing.apl, made from core_lib/System.Drawing (the native part is the one that CMake has put into its native/ directory)."""
    out = tmp_path_factory.mktemp("drawing")
    solution = os.path.join(common.get_root_path(), "core_lib", "System.Drawing", "Drawing.solution")

    r = subprocess.run([common.get_april_path(), "build", solution, "-o", str(out)], stdout=subprocess.PIPE,
                       stderr=subprocess.STDOUT, universal_newlines=True, errors="replace")
    assert r.returncode == 0, r.stdout

    return str(out / "System.Drawing.apl")


def _tests_path():
    return os.path.join(common.get_test_path(), "core_lib", "System.Drawing")


def _cases():
    return sorted(f for f in os.listdir(_tests_path()) if f.endswith(".cs"))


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


class TestDrawing:
    """System.Drawing: the programs of test/unittest/core_lib/System.Drawing run with the interpreter and as native programs (the pixels, with the builtin font,
    must be the same everywhere)."""

    @pytest.fixture(params=_cases())
    def code_file(self, request):
        return request.param

    @pytest.mark.parametrize("mode", ["interpret", "native"])
    def test_drawing(self, code_file, mode, library):
        path = os.path.join(_tests_path(), code_file)
        command = [common.get_april_path(), "run"] + (["--interpret"] if mode == "interpret" else []) + [path, library]

        r = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors="replace")
        assert r.returncode == 0, r.stdout[-4000:]

        result = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout).replace("\r", "").strip("\n")
        assert result == _expect(path), result
