#! /usr/bin/python

import os
import re
import subprocess

import common


class TestExplicitAssembly:
    """An explicit implementation (void I.F()) of a library has the interface in the metadata of the method and of the references to it: a type of a
    program that has the type of the library as its base calls the explicit method through the interface, and the public method of the same name
    and params with the name."""

    @staticmethod
    def _run(*args):
        directory = os.path.join(common.get_test_path(), 'explicit_assembly')
        result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT, universal_newlines=True,
                                errors='replace', cwd=directory)

        return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)

    def test_an_explicit_implementation_of_a_library(self, tmp_path):
        code, output = self._run('build', 'explicit.solution', '-o', str(tmp_path))
        assert code == 0, output

        code, output = self._run('run', '--interpret', os.path.join(str(tmp_path), 'app.apl'))
        assert code == 0, output
        assert output.split('\n')[:-1] == ['explicit', 'explicit', 'explicit-only', 'public'], output
