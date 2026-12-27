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

    def _run(self, tmp_path, head, body=None, extension='cs'):
        source = tmp_path / ('main.' + extension)
        source.write_text('import System;\nusing System;\n' + head + (body or self.PROGRAM % 1))
        return _april('run', '--interpret', str(source))

    def test_the_names_of_cs(self, tmp_path):
        for name in ('csharp', 'cs', 'System.Compiler.Languages.CSharp'):
            code, output = self._run(tmp_path, 'using language c;\nusing language %s;\n' % name)
            assert code == 0, (name, output)
            assert output.split() == ['1'], (name, output)

    def test_cs_that_is_not_said_is_not_in_a_file_of_april(self, tmp_path):
        # The extension `.ap` has no language of its own: a file that does not say `csharp` has no grammar of cs.
        code, output = self._run(tmp_path, 'using language patterns;\n', extension='ap')
        assert code != 0
        assert 'AP0009' in output and 'is read by the language cs: add `using language cs;`' in output, output   # the analyzer tries the languages that are missing

    def test_cs_that_is_said_twice_is_one(self, tmp_path):
        code, output = self._run(tmp_path, 'using language csharp;\nusing language cs;\nusing language patterns;\n')
        assert code == 0, output
        assert output.split() == ['1'], output

    def test_a_package_names_cs_by_the_full_name(self, tmp_path):
        code, output = _april('run', '--interpret', os.path.join('package', 'p.project'))
        assert code == 0, output



class TestCIsAnExtension:
    """c adds to the grammar of cs (the pointer type, ->, sizeof, stackalloc, ++ after a chain); where both read the same code the language that is
    first decides."""

    def _run(self, tmp_path, head, body):
        source = tmp_path / 'main.cs'
        source.write_text('import System;\nusing System;\nusing System.Runtime;\n' + head + 'class Program { [EntryPoint] public static void Main() {\n'
                          + body + '\n} }\n')
        return _april('run', '--interpret', str(source))

    def test_c_first_reads_the_pointer_type_and_the_postfix_in_c_way(self, tmp_path):
        code, output = self._run(tmp_path, 'using language c;\nusing language csharp;\n',
            'Int32 x = 5; Int32* p = &x; *p = 7; Console.WriteLine(x);\n'
            'Int32* q = (Int32*)NativeMemory.Alloc(8); q[0] = 3; q[1] = 4; Int32* r = q; Int32 a = *r++; Console.WriteLine(a + " " + *r);')
        assert code == 0, output
        # *r++ is *(r++): no warning, c is first and wins over cs on purpose.
        assert output.split() == ['7', '3', '4'], output
        assert 'AP0008' not in output, output

    def test_cs_first_reads_the_code_as_cs(self, tmp_path):
        code, output = self._run(tmp_path, 'using language csharp;\nusing language c;\n', 'Int32 x = 5; Int32* p = &x;')
        assert code != 0
        assert 'AP3200' in output, output           # `Int32* p = &x;` is a product of two names for cs

    def test_c_without_cs_has_no_type_names(self, tmp_path):
        source = tmp_path / 'main.ap'
        source.write_text('import System;\nusing System;\nusing System.Runtime;\nusing language c;\nclass Program { [EntryPoint] public static void Main() {\n'
                          'Console.WriteLine(1);\n} }\n')
        code, output = _april('run', '--interpret', str(source))
        assert code != 0
        assert 'AP0009' in output and 'is read by the language cs: add `using language cs;`' in output, output   # the analyzer tries the languages that are missing

    def test_the_public_rules_are_listed(self, tmp_path):
        code, output = _april('lang', 'rules')
        assert code == 0, output
        assert re.search(r'accessor', output), output


class TestAprilIsFirst:
    """april is the language that every file has, before the languages that it says (it is not said): it reads the imports and the usings, so a file that
    has not the grammar of cs can have them."""

    def _run(self, tmp_path, text):
        source = tmp_path / 'main.cs'
        source.write_text(text)
        return _april('run', '--interpret', str(source))

    def test_a_file_without_cs_has_imports_and_usings(self, tmp_path):
        code, output = self._run(tmp_path, 'import System;\nusing language patterns;\nusing System;\n'
                                           'using static System.Math;\nusing Text = System.Text;\n')
        # They are read: the code has no entry, and that is all that the compiler tells.
        assert 'no executable assembly' in output, output
        assert 'expected' not in output, output

    def test_using_language_is_a_rule_of_april(self, tmp_path):
        # `from ... import` is before `using language`: the loader reads it. The statement is code (the grammar reads its tokens), it is not made blank.
        code, output = self._run(tmp_path, 'import System;\nfrom System import Text;\nusing language patterns;\nusing language csharp;\nusing System;\n'
                                           'class Program { [EntryPoint] public static void Main() { Console.WriteLine(3); } }\n')
        # The assembly of the `from` is not there (that is the only error: the code was read with the languages that follow it, a class needs csharp).
        assert 'AP3302' in output and 'syntax' not in output and 'AP000' not in output, output

    def test_using_with_another_word_is_an_error_at_the_word(self, tmp_path):
        code, output = self._run(tmp_path, 'import System;\nusing language csharp;\nusing languages patterns;\n')
        assert code != 0
        assert 'unexpected using namespace "languages"' in output, output
        assert 'main.cs:3:' in output, output

    def test_a_language_that_is_not_known_is_told_at_its_line(self, tmp_path):
        code, output = self._run(tmp_path, 'import System;\nusing language csharp;\nusing language nosuch;\n')
        assert code != 0
        assert 'nosuch' in output, output

    def test_the_public_rules_of_april_are_listed(self, tmp_path):
        code, output = _april('lang', 'rules')
        assert code == 0, output
        assert 'using_directive' in output and 'mname' in output, output


class TestOrderOfTheLanguages:
    """The order of the languages of a file is their priority (the first one wins where two of them read the same code):
    the languages of the project that the file does not say, then those that the file says, then cs when the extension is `.cs` and nobody said it.
    A language that the file says is as if the project did not have it. The project is first, because it can have c (c must win over cs)."""

    POINTER = 'Int32 x = 5; Int32* p = &x; *p = 7; Console.WriteLine(x);'
    PATTERN = 'Int32 n = 5; Console.WriteLine(n is > 3);'

    def _program(self, body):
        return 'class Program { [EntryPoint] public static void Main() {\n' + body + '\n} }\n'

    def _file(self, tmp_path, head, body, extension='cs'):
        source = tmp_path / ('main.' + extension)
        source.write_text('import System;\nusing System;\n' + head + self._program(body))
        return _april('run', '--interpret', str(source))

    def _project(self, tmp_path, languages, head, body):
        (tmp_path / 'main.cs').write_text('import System;\nusing System;\n' + head + self._program(body))
        items = ''.join('<language>%s</language>' % name for name in languages)
        project = tmp_path / 'p.project'
        project.write_text('<?xml version="1.0" encoding="utf-8" ?><project><name>order</name><languages>%s</languages>'
                           '<files><file><path>main.cs</path></file></files></project>' % items)
        return _april('run', '--interpret', str(project))

    def test_a_file_cs_has_cs_after_the_languages_that_it_says(self, tmp_path):
        # Only c is said: cs is the last one, so c reads `Int32* p` (it would be a product for cs).
        code, output = self._file(tmp_path, 'using language c;\n', self.POINTER)
        assert code == 0, output
        assert output.split() == ['7'], output

    def test_cs_that_is_said_is_where_it_is_said(self, tmp_path):
        code, output = self._file(tmp_path, 'using language csharp;\nusing language c;\n', self.POINTER)
        assert code != 0
        assert 'AP3200' in output, output

        code, output = self._file(tmp_path, 'using language c;\nusing language csharp;\n', self.POINTER)
        assert code == 0, output
        assert output.split() == ['7'], output

    def test_a_file_cs_that_says_a_language_that_is_not_c_has_cs(self, tmp_path):
        # Before, a file that said languages had cs only when it said it.
        code, output = self._file(tmp_path, 'using language patterns;\n', self.PATTERN)
        assert code == 0, output
        assert output.split() == ['True'], output

    def test_a_file_cs_without_languages_is_cs(self, tmp_path):
        code, output = self._file(tmp_path, '', 'Console.WriteLine(1);')
        assert code == 0, output
        assert output.split() == ['1'], output

    def test_a_file_ap_has_no_language(self, tmp_path):
        code, output = self._file(tmp_path, '', 'Console.WriteLine(1);', extension='ap')
        assert code != 0
        assert 'AP0009' in output and 'is read by the language cs: add `using language cs;`' in output, output   # the analyzer tries the languages that are missing

    def test_the_languages_of_the_project_are_before_cs(self, tmp_path):
        # The project has c and the file says nothing: c is first, cs is last.
        code, output = self._project(tmp_path, ['c'], '', self.POINTER)
        assert code == 0, output
        assert output.split() == ['7'], output

    def test_the_project_is_before_the_languages_of_the_file(self, tmp_path):
        code, output = self._project(tmp_path, ['c'], 'using language patterns;\n', self.POINTER + self.PATTERN)
        assert code == 0, output
        assert output.split() == ['7', 'True'], output

    def test_a_language_that_the_file_says_is_not_the_one_of_the_project(self, tmp_path):
        # The project has c; the file says csharp, then c: the order is the one of the file, cs wins.
        code, output = self._project(tmp_path, ['c'], 'using language csharp;\nusing language c;\n', self.POINTER)
        assert code != 0
        assert 'AP3200' in output, output

    def test_cs_in_the_project_is_where_the_project_says_it(self, tmp_path):
        code, output = self._project(tmp_path, ['csharp', 'c'], '', self.POINTER)
        assert code != 0
        assert 'AP3200' in output, output

        code, output = self._project(tmp_path, ['c', 'csharp'], '', self.POINTER)
        assert code == 0, output
        assert output.split() == ['7'], output

    def test_vb_before_cs_reads_the_type_of_vb_and_a_comment_can_be_the_first_line(self):
        # `Integer a = 10;` (the type of vb) and `Int32 x = 3;` in one cs file; the file begins with a comment (vb reads `//` as two tokens, cs as a comment).
        code, output = _april('run', '--interpret', 'cs_vb_vb_first.cs')
        assert code == 0, output
        assert output.split() == ['13'], output

    def test_cs_before_vb_reads_the_word_of_vb_as_a_name(self):
        # No word has a priority: when both languages read the same code, the one that is first in the file reads it (`Integer` is a name of cs here).
        code, output = _april('run', '--interpret', 'cs_vb_cs_first.cs')
        assert code != 0
        assert 'type "Integer" is not defined' in output, output

    def test_the_equals_sign_of_vb_in_a_cs_file_is_told(self):
        # `x = 3;` is read with the `=` of vb (a comparison) when vb is in the file: the language says it (get_ambiguous_token_note), a warning at the token.
        code, output = _april('check', 'cs_vb_equals.cs')
        assert '"=" is read as the comparison of vb' in output, output
        assert output.count('is read as the comparison of vb') == 1, output
        # The `=` of a declaration is not told, and a file that is vb alone has no other language to tell.
        code, output = _april('check', 'cs_vb_vb_first.cs')
        assert 'comparison of vb' not in output, output
