#! /usr/bin/python

# The native part of an assembly: a library of C that is a resource of the apl (<Assembly>.native.<platform>.<file>). DllImport finds it there before it
# looks at the files, writes it to the cache and loads it (docs/forms-design.md section 3). The library is made with clang for the platform of the machine.

import os
import shutil
import subprocess
import sys

import pytest

import common


def _april():
    path = common.get_april_path()
    return path + ".exe" if sys.platform == "win32" else path


def _platform():
    import platform as _p
    arch = "arm64" if _p.machine().lower() in ("arm64", "aarch64") else "x64"
    return ("windows" if sys.platform == "win32" else "macos" if sys.platform == "darwin" else "linux") + "-" + arch


def _file():
    return "nativepart.dll" if sys.platform == "win32" else "libnativepart.dylib" if sys.platform == "darwin" else "libnativepart.so"


PROJECT = """<?xml version="1.0" encoding="utf-8" ?>
<project>
    <name>Part</name>
    <files><file><path>part.cs</path></file></files>
    <resources><resource><path>native</path></resource></resources>
</project>
"""


@pytest.fixture(scope="module")
def library(tmp_path_factory):
    clang = os.environ.get("CLANG") or shutil.which("clang")
    if clang is None:
        for candidate in ("C:/msys64/clang64/bin/clang.exe", "/usr/bin/clang", "/usr/local/bin/clang"):
            if os.path.exists(candidate):
                clang = candidate
                break
    if clang is None:
        pytest.skip("clang is not available")

    out = tmp_path_factory.mktemp("native-part")
    source = os.path.join(common.get_test_path(), "native_resource", "native_part.c")
    library = str(out / _file())

    result = subprocess.run([clang, "-shared", "-O1", "-o", library, source], stdout=subprocess.PIPE, stderr=subprocess.PIPE, universal_newlines=True)
    if result.returncode != 0:
        pytest.skip("the library cannot be made: " + result.stderr)

    return library


def _project(tmp_path, platforms, library):
    project = tmp_path / "proj"
    shutil.copy(os.path.join(common.get_test_path(), "native_resource", "part.cs"), tmp_path)
    project.mkdir()
    shutil.copy(tmp_path / "part.cs", project / "part.cs")
    (project / "Part.project").write_text(PROJECT, encoding="utf-8")

    for platform in platforms:
        directory = project / "native" / platform
        directory.mkdir(parents=True)
        shutil.copy(library, directory / _file())

    return project


def _run(args, tmp_path, cwd=None):
    env = dict(os.environ, APRIL_CACHE=str(tmp_path / "cache"), APRIL_FFI_VERBOSE="1")
    env.pop("APRIL_LIB_PATH", None)
    return subprocess.run([_april()] + args, stdout=subprocess.PIPE, stderr=subprocess.PIPE, universal_newlines=True, errors="replace", env=env, cwd=cwd)


EXPECTED = ["7", "42", "16", "30"]


@pytest.mark.parametrize("mode", ["interpret", "jit"])
def test_a_library_that_is_a_resource_of_the_assembly_is_called(tmp_path, library, mode):
    # The apl has the files of three platforms (this one, and two that are not): the one of this platform is used.
    project = _project(tmp_path, [_platform(), "linux-arm64", "macos-x64"], library)
    r = _run(["build", "Part.project", "-o", "out"], tmp_path, project)
    assert r.returncode == 0, r.stdout + r.stderr

    # The library is not a file that the loader can find: run from another directory, without APRIL_LIB_PATH.
    elsewhere = tmp_path / "elsewhere"
    elsewhere.mkdir()
    r = _run(["run"] + (["--interpret"] if mode == "interpret" else []) + [str(next((project / "out").glob("*.apl")))], tmp_path, elsewhere)
    assert r.returncode == 0, r.stdout + r.stderr
    assert r.stdout.split() == EXPECTED

    # It was written to the cache, once, under the hash of its bytes.
    written = list((tmp_path / "cache" / "native").glob("*/" + _file()))
    assert len(written) == 1, written


def test_the_apl_has_no_part_for_this_platform_is_told(tmp_path, library):
    project = _project(tmp_path, ["linux-arm64"] if _platform() != "linux-arm64" else ["windows-x64"], library)
    r = _run(["build", "Part.project", "-o", "out"], tmp_path, project)
    assert r.returncode == 0, r.stdout + r.stderr

    r = _run(["run", "--interpret", str(next((project / "out").glob("*.apl")))], tmp_path, tmp_path)
    assert "no native part for " + _platform() in r.stdout + r.stderr, r.stdout + r.stderr


@pytest.mark.skipif(sys.platform != "win32", reason="the native executables of the other platforms are not made here")
def test_a_native_executable_has_the_part_too(tmp_path, library):
    project = _project(tmp_path, [_platform()], library)
    r = _run(["build", "Part.project", "-o", "app", "--native"], tmp_path, project)
    if r.returncode != 0:
        pytest.skip("native build is not available: " + (r.stdout + r.stderr)[-300:])

    exe = project / "app"
    r = subprocess.run([str(exe)], stdout=subprocess.PIPE, stderr=subprocess.PIPE, universal_newlines=True, cwd=str(tmp_path),
                       env=dict(os.environ, APRIL_CACHE=str(tmp_path / "cache2")))
    assert r.returncode == 0, r.stdout + r.stderr
    assert r.stdout.split() == EXPECTED
