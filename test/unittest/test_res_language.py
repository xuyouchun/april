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
Hello world
Image logo True True
7 image keyword"""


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
        assert 'new Lazy<String>(() => "hi")' in output
        assert 'public static String x => __r_x.Value;' in output
        assert 'ResourceData.Hex("0102")' in output

    def test_names_in_code(self):
        # the name of a resource stays; the name in the code: `_` for what C# cannot have, `_` before a digit, `_` after a keyword or Resources, `_1`.. for equal ones
        code, output = _april('lang', 'translate', 'res', 'resources A { `my-name` string "1" my_name string "2" `1st` string "3" class string "4" Resources string "5" a string "6" a string "7" }')
        assert code == 0, output
        for name in ('my_name', 'my_name_1', '_1st', 'class_', 'Resources_', 'a', 'a_1'):
            assert 'public static String ' + name + ' => __r_' + name + '.Value;' in output, (name, output)

    def test_error_line(self):
        code, output = _april('lang', 'translate', 'res', 'resources A { x wrong "hi" }')
        assert code != 0


class TestResMixed:
    """The code beside a `.res` file can be Visual Basic (Holder.form.res.vb): the C# of the resources, the C# of the program and the VB are parts of one class Holder."""

    @pytest.mark.parametrize('mode', ['interpret', 'native'])
    def test_partial_cs_vb(self, mode):
        args = ['run'] + (['--interpret'] if mode == 'interpret' else []) + ['App.project']
        result = subprocess.run((common.get_april_path(),) + tuple(args), stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, errors='replace',
                                cwd=os.path.join(common.get_test_path(), 'res_language_mix'), timeout=180)
        output = re.sub(r'\x1b\[[0-9;]*m', '', result.stdout).replace('\r', '').strip('\n')
        assert result.returncode == 0, output[-3000:]
        assert output == 'Hi Hi3HiHi 1\nvb part String'
