#! /usr/bin/python

import os
import subprocess
import common


def test_callback_after_compile_session():
    """A callback of C that a program made runs after the compiler of an editor (april_session_run) made an interpreter in the same process."""
    root = common.get_root_path()
    program = os.path.join(common.get_test_path(), "callback_engines", "session_callback.cs")
    project = os.path.join(common.get_test_path(), "res_language", "App.project")
    lib = os.path.join(root, "bin", "lib")
    command = [common.get_april_path(), "run", "--interpret", program, os.path.join(lib, "System.Drawing.apl"), os.path.join(lib, "System.Forms.apl"),
               os.path.join(lib, "System.Resources.apl"), "--", project, os.path.join(root, "bin")]
    r = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors="replace", timeout=300)
    assert r.stdout.split() == ["before", "1", "calling", "after", "2"], r.stdout
