#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


DIRECTORY = os.path.join(common.get_test_path(), 'res_language')

EXPECTED = """2x2 True 2
4 3
150000
Hello world"""


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY, timeout=180)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout).replace('\r', '').strip('\n')


class TestResLanguage:
    """The language `res` of System.Resources (core_lib/System.Resources/Language/Res.dialect): Holder.form.res has the resources of the class
    Holder (an image of base64 and one of hex, bytes, a big literal of 150000 bytes, a text) that Main.cs reads as Holder.Resources.X."""

    @pytest.mark.parametrize('mode', ['interpret', 'native'])
    def test_project(self, mode):
        args = ['run'] + (['--interpret'] if mode == 'interpret' else []) + ['App.project']
        code, output = _april(*args)
        assert code == 0, output[-3000:]
        assert output == EXPECTED

    def test_translate(self):
        code, output = _april('lang', 'translate', 'res', 'resources A { x string "hi" b bytes hex "0102" }')
        assert code == 0, output
        assert 'public static String X => "hi";' in output
        assert 'ResourceData.Hex("0102")' in output

    def test_error_line(self):
        code, output = _april('lang', 'translate', 'res', 'resources A { x wrong "hi" }')
        assert code != 0
