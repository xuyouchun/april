#! /usr/bin/python

import os
import re
import subprocess

import pytest
import common


def _devtools_path():
    return os.path.join(common.get_root_path(), "devtools")


def _build(solution, out, system):
    r = subprocess.run([common.get_april_path(), "build", solution] + system + ["-o", str(out)], stdout=subprocess.PIPE,
                       stderr=subprocess.STDOUT, universal_newlines=True, errors="replace")
    assert r.returncode == 0, r.stdout


@pytest.fixture(scope="module")
def libraries(tmp_path_factory):
    """The .apl files of devtools/common/Common.solution and devtools/ide/Ide.solution (the last has the first ones too): the second set is given to the
    programs, with System.Drawing.apl and System.Forms.apl."""
    system = [os.path.join(common.get_root_path(), "bin", "lib", "System.Drawing.apl"), os.path.join(common.get_root_path(), "bin", "lib", "System.Forms.apl")]

    _build(os.path.join(_devtools_path(), "common", "Common.solution"), tmp_path_factory.mktemp("common"), system)

    out = tmp_path_factory.mktemp("ide")
    _build(os.path.join(_devtools_path(), "ide", "Ide.solution"), out, system)

    return sorted(str(out / f) for f in os.listdir(str(out)) if f.endswith(".apl") and f != "April.Ide.apl") + system


def _tests_path():
    return os.path.join(common.get_test_path(), "devtools")


def _cases():
    return sorted(f for f in os.listdir(_tests_path()) if f.endswith(".cs"))


def _expect(path):
    lines, inside = [], False

    with open(path, "r", encoding="utf-8") as f:
        for line in f:
            if re.match(r"\s*/\*\s*EXPECT", line):
                inside = True
            elif inside and re.match(r"\s*\*/", line):
                break
            elif inside:
                lines.append(line.rstrip("\r\n"))

    assert inside, "no EXPECT block in " + path
    return "\n".join(lines).strip("\n")


class TestDevTools:
    """devtools: the programs of test/unittest/devtools run against the libraries built from the solutions (null backend, built-in font)."""

    @pytest.fixture(params=_cases())
    def code_file(self, request):
        return request.param

    def test_devtools(self, code_file, libraries):
        path = os.path.join(_tests_path(), code_file)
        command = [common.get_april_path(), "run", "--interpret", path] + libraries

        env = dict(os.environ, APRIL_EXE=common.get_april_path())
        r = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300, env=env)
        assert r.returncode == 0, r.stdout[-4000:]

        result = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout).replace("\r", "").strip("\n")
        assert result == _expect(path), result
