#! /usr/bin/python

import os
import re
import subprocess
import common


DIRECTORY = os.path.join(common.get_test_path(), 'merged')


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


class TestMergedLanguages:
    """A file says the languages that it has with `using language x;` at its head (after the imports): the syntax of the file is the one of cs
    with the syntax of the languages (their patterns are merged), without a block <%x ... %>. The project says the languages of all its files
    with <languages>."""

    def test_ap_file(self):
        code, output = _april('run', '--interpret', 'ptr.ap')
        assert code == 0, output
        assert output.split() == ['7', '7', '8'], output

    def test_using_language_in_cs_file(self):
        code, output = _april('run', '--interpret', 'in_cs.cs')
        assert code == 0, output
        assert output.split() == ['6'], output

    def test_languages_of_project(self):
        code, output = _april('run', '--interpret', os.path.join('project', 'p.project'))
        assert code == 0, output
        assert output.split() == ['42'], output

    def test_unknown_language(self):
        code, output = _april('run', '--interpret', 'unknown.ap')
        assert code != 0
        assert 'unknown lang "nosuch"' in output, output

    def test_language_that_is_a_block_only(self):
        code, output = _april('run', '--interpret', 'not_mergeable.ap')
        assert code != 0
        assert 'cannot be one of the languages of a file' in output, output
