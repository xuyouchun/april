#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


DIRECTORY = os.path.join(common.get_test_path(), 'language_context')


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


@pytest.fixture(scope='module')
def lib(tmp_path_factory):
    """The library of the languages that use the context, built once."""
    directory = tmp_path_factory.mktemp('language_context')
    code, output = _april('build', 'lib.cs', '-o', str(directory))
    assert code == 0, output
    return str(directory / 'lib.apl')


class TestLanguageContext:
    """LanguageContext (docs/languages-in-april.md): what a language knows about the block that it translates."""

    def test_the_context(self, lib):
        # The file, the form, the word that tells the language, the place of the code (it can have many lines), the place of a token in the file,
        # the names that are made, and a language that does not use the context. The EXPECT of the program is the output.
        code, output = _april('run', '--interpret', 'run_info.cs', lib)
        assert code == 0, output

    def test_warnings_and_informations(self, lib, tmp_path):
        # The translation goes on: the program is built, and the messages are told at their tokens.
        code, output = _april('build', 'warn.cs', lib, '-o', str(tmp_path))
        assert code == 0, output
        assert re.search(r"warning AP4030: the name 'helloo' is long\s+\S*warn\.cs:8:35", output), output
        # An information is shown with its text, the line of the code and a mark under the token (column 42).
        mark = re.search(r'an information\n[^\n]*\n( *)~', output)
        assert mark is not None and len(mark.group(1)) == 41, output
        assert "the name 'world'" not in output, output                          # 5 characters: not long

    def test_all_the_errors_are_told(self, lib, tmp_path):
        # An error ends the translation, but the others of the same block are told too (the first one first), and so is the warning.
        code, output = _april('build', 'errors.cs', lib, '-o', str(tmp_path))
        assert code == 1, output

        places = [(m.group(1), m.group(2)) for m in re.finditer(r'(AP\d+): [^\n]*\n\S*errors\.cs:(\d+:\d+)', output)]
        assert places == [('AP0034', '8:44'), ('AP4030', '8:35'), ('AP0034', '8:54'), ('AP0034', '9:35')], output
        assert 'error AP0034: boom' in output, output

    def test_mark_places_the_errors_of_csharp(self, lib, tmp_path):
        # The text of the language has a mark before `Missing` (LanguageContext.At): the error of C# is at the token `bcd` (8:39), not at the whole block.
        code, output = _april('build', 'mark_error.cs', lib, '-o', str(tmp_path))
        assert code == 1, output
        assert re.search(r'error AP3200: variable "Missing" is not defined\s+\S*mark_error\.cs:8:39', output), output
