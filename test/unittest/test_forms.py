#! /usr/bin/python

import os
import re
import subprocess

import pytest
import common


@pytest.fixture(scope="module")
def libraries(tmp_path_factory):
    """System.Drawing.apl and System.Forms.apl, made from core_lib/System.Forms/Forms.solution (the native parts are the ones that CMake has put into the
    native/ directories of the two)."""
    out = tmp_path_factory.mktemp("forms")
    solution = os.path.join(common.get_root_path(), "core_lib", "System.Forms", "Forms.solution")

    r = subprocess.run([common.get_april_path(), "build", solution, "-o", str(out)], stdout=subprocess.PIPE,
                       stderr=subprocess.STDOUT, universal_newlines=True, errors="replace")
    assert r.returncode == 0, r.stdout

    return [str(out / "System.Drawing.apl"), str(out / "System.Forms.apl")]


def _tests_path():
    return os.path.join(common.get_test_path(), "core_lib", "System.Forms")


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


class TestForms:
    """System.Forms: the programs of test/unittest/core_lib/System.Forms run with the interpreter and as native programs. platform_null.cs uses the backend
    without a screen (the same everywhere); platform_system.cs the backend of the system (needs a desktop: it is skipped when the system has none)."""

    @pytest.fixture(params=_cases())
    def code_file(self, request):
        return request.param

    @pytest.mark.parametrize("mode", ["interpret", "native"])
    def test_forms(self, code_file, mode, libraries):
        path = os.path.join(_tests_path(), code_file)
        command = [common.get_april_path(), "run"] + (["--interpret"] if mode == "interpret" else []) + [path] + libraries

        r = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=120)
        assert r.returncode == 0, r.stdout[-4000:]

        result = re.sub(r"\x1b\[[0-9;]*m", "", r.stdout).replace("\r", "").strip("\n")
        if code_file == "platform_system.cs" and result.startswith("init False"):
            pytest.skip("the system has no display")

        assert result == _expect(path), result
