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

    def test_package_of_languages_and_usings_of_project(self):
        # <packages> of a project: `everything` has the package `pointers` and two languages (the repeated one stays once); <usings> are the usings of the files.
        code, output = _april('run', '--interpret', os.path.join('package', 'p.project'))
        assert code == 0, output
        assert output.split() == ['42'], output

    def test_package_that_includes_itself(self):
        code, output = _april('run', '--interpret', os.path.join('package_errors', 'cycle.project'))
        assert code != 0
        assert 'includes itself (a -> b -> a)' in output, output

    def test_member_of_a_package_is_a_full_name(self):
        code, output = _april('run', '--interpret', os.path.join('package_errors', 'short.project'))
        assert code != 0
        assert 'is not a full name' in output, output

    def test_unknown_language(self):
        code, output = _april('run', '--interpret', 'unknown.ap')
        assert code != 0
        assert 'unknown lang "nosuch"' in output, output

    def test_lq_is_a_member_of_a_file(self):
        # lq was a language of blocks only; it is a member of a file since step 7b (docs/merged-languages-step7.md): a file that has it and no query is a file.
        code, output = _april('run', '--interpret', 'lq_member.ap')
        assert code == 0, output


class TestCsIsALanguage:
    """cs is a language of a file as the others are: a file that says its languages has the grammar of cs only when it says `using language csharp;`
    (cs, csharp, and the full name are the same), and the order of the languages is the order that they are said."""

    PROGRAM = 'class Program { [EntryPoint] public static void Main() { Console.WriteLine(%d); } }\n'

    def _run(self, tmp_path, head, body=None):
        source = tmp_path / 'main.cs'
        source.write_text('import System;\nusing System;\n' + head + (body or self.PROGRAM % 1))
        return _april('run', '--interpret', str(source))

    def test_the_names_of_cs(self, tmp_path):
        for name in ('csharp', 'cs', 'System.Compiler.Languages.CSharp'):
            code, output = self._run(tmp_path, 'using language %s;\nusing language c;\n' % name)
            assert code == 0, (name, output)
            assert output.split() == ['1'], (name, output)

    def test_cs_that_is_not_said_is_not_there(self, tmp_path):
        code, output = self._run(tmp_path, 'using language patterns;\n')
        assert code != 0
        assert '`using language csharp;` adds it' in output, output

    def test_cs_that_is_said_twice_is_one(self, tmp_path):
        code, output = self._run(tmp_path, 'using language csharp;\nusing language cs;\nusing language patterns;\n')
        assert code == 0, output
        assert output.split() == ['1'], output

    def test_a_package_names_cs_by_the_full_name(self, tmp_path):
        code, output = _april('run', '--interpret', os.path.join('package', 'p.project'))
        assert code == 0, output
