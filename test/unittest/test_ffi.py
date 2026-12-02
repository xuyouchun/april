#! /usr/bin/python

# Tests of DllImport that need functions of their own: the library of C (ffi/ffi_helper.c) is made with clang, and the programs of ffi/ are run with
# the interpreter and with the JIT, with APRIL_LIB_PATH that has the library. The tests that use the library of C of the system are in
# core_lib/System/Runtime.

import os
import re
import shutil
import subprocess
import sys

import pytest

import common


def _april():
    path = common.get_april_path()
    return path + ".exe" if sys.platform == "win32" else path


@pytest.fixture(scope="module")
def helper(tmp_path_factory):
    clang = os.environ.get("CLANG") or shutil.which("clang")
    if clang is None:
        for candidate in ("C:/msys64/clang64/bin/clang.exe", "/usr/bin/clang", "/usr/local/bin/clang"):
            if os.path.exists(candidate):
                clang = candidate
                break
    if clang is None:
        pytest.skip("clang is not available")

    out = tmp_path_factory.mktemp("ffi-lib")
    source = os.path.join(common.get_test_path(), "ffi", "ffi_helper.c")
    extension = ".dll" if sys.platform == "win32" else ".dylib" if sys.platform == "darwin" else ".so"
    library = str(out / ("ffi_helper" + extension))

    result = subprocess.run([clang, "-shared", "-O1", "-o", library, source], stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                            universal_newlines=True)
    if result.returncode != 0:
        pytest.skip("the library cannot be made: " + result.stderr)

    return str(out)


def _expect(path):
    with open(path, encoding="utf-8") as f:
        text = f.read()

    match = re.search(r"/\* EXPECT\s*(.*?)\s*\*/", text, re.S)
    return [l.strip() for l in match.group(1).splitlines() if l.strip()]


def _files():
    directory = os.path.join(common.get_test_path(), "ffi")
    return sorted(f for f in os.listdir(directory) if f.endswith(".cs"))


@pytest.mark.parametrize("mode", ["interpret", "jit"])
@pytest.mark.parametrize("code_file", _files())
def test_ffi(code_file, mode, helper, tmp_path):
    source = os.path.join(common.get_test_path(), "ffi", code_file)

    env = dict(os.environ)
    env["APRIL_LIB_PATH"] = helper
    env["APRIL_CACHE"] = str(tmp_path)

    args = [_april(), "run", "--verbose"] + (["--interpret"] if mode == "interpret" else []) + [source]
    result = subprocess.run(args, stdout=subprocess.PIPE, stderr=subprocess.PIPE, universal_newlines=True, errors="replace", env=env)

    if mode == "jit" and "the program is run with the interpreter" in result.stderr:
        pytest.fail("the JIT did not run the program: " + result.stderr[-500:])

    assert result.returncode == 0, "exit code %d:\n%s\n%s" % (result.returncode, result.stdout, result.stderr)
    assert [l.strip() for l in result.stdout.splitlines() if l.strip()] == _expect(source)
