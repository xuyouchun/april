#! /usr/bin/python

import os
import re
import subprocess

import common


class TestVbAssembly:
    """The clause Implements of a method (Function GetArea() Implements IShape.Area) is in the metadata of a library (the interfaces and the names of their
    methods): a type of a program that has the type of the library as its base is checked against the interfaces, and the names differ."""

    @staticmethod
    def _run(*args):
        directory = os.path.join(common.get_test_path(), 'vb_assembly')
        result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT, universal_newlines=True,
                                errors='replace', cwd=directory)

        return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)

    def test_an_implements_clause_of_a_library(self, tmp_path):
        code, output = self._run('build', 'vb.solution', '-o', str(tmp_path))
        assert code == 0, output

        code, output = self._run('run', '--interpret', os.path.join(str(tmp_path), 'app.apl'))
        assert code == 0, output
        assert output.split('\n')[:-1] == ['12,circle2,24'], output
