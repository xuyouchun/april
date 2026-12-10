#! /usr/bin/python

import os
import re
import subprocess

import common


class TestDelegateAssembly:
    """The names and the default values of the params of a delegate type (Delegate<Int32 result, Int32 a, Int32 b = 2>) are in the metadata of a
    library (the names with the type, the defaults as DelegateDefaultAttribute on the field, the property, the method, the param and the typedef
    that have the type): a program that uses it calls the delegates with the names and the defaults."""

    @staticmethod
    def _run(*args):
        directory = os.path.join(common.get_test_path(), 'delegate_assembly')
        result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT, universal_newlines=True,
                                errors='replace', cwd=directory)

        return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)

    def test_names_and_defaults_of_a_library(self, tmp_path):
        code, output = self._run('build', 'delegate.solution', '-o', str(tmp_path))
        assert code == 0, output

        code, output = self._run('run', '--interpret', os.path.join(str(tmp_path), 'app.apl'))
        assert code == 0, output
        assert output.split('\n')[:-1] == ['134', '139', '15', '19', '2', '5', '42', '12', '8', '3007', '15', '24'], output
