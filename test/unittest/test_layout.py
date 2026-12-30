#! /usr/bin/python

import os
import re
import subprocess

import pytest
import common


def _tests_path():
    return os.path.join(common.get_test_path(), "layout")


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


class TestLayout:
    """The language `layout` (structs, unions and bit fields of C; built in): the programs run with the interpreter and as native programs; their output is the EXPECT block."""

    @pytest.fixture(params=_cases(""))
    def code_file(self, request):
        return request.param

    @pytest.mark.parametrize("mode", ["interpret", "native"])
    def test_layout(self, code_file, mode):
        path = os.path.join(_tests_path(), code_file)
        command = [common.get_april_path(), "run"] + (["--interpret"] if mode == "interpret" else []) + [path]

        r = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors="replace")
        assert r.returncode == 0, r.stdout[-4000:]

        result = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout).replace("\r", "").strip("\n")
        assert result == _expect(path), result


class TestLayoutErrors:
    """The mistakes of a declaration are errors of the compiler: the programs of errors/ do not compile, and the message has the text of EXPECT_ERROR."""

    @pytest.fixture(params=_cases("errors"))
    def code_file(self, request):
        return request.param

    def test_error(self, code_file):
        path = os.path.join(_tests_path(), "errors", code_file)

        with open(path, "r") as f:
            pattern = re.search(r"EXPECT_ERROR (.*?) \*/", f.read()).group(1)

        r = subprocess.run([common.get_april_path(), "run", "--interpret", path], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           universal_newlines=True, errors="replace")
        output = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout)

        assert r.returncode != 0, output
        assert re.search(pattern, output), output
