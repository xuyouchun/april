#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


DIRECTORY = os.path.join(common.get_test_path(), 'pattern_extend')


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


class TestPatternExtend:
    """`$+name: ... ;` in a pattern adds alternatives to a public rule (a rule that is read before `%public_end`) (`$+:` the root; the rules that begin with _ cannot be extended):
    the alternatives that were first have the priority, and the ones that are added do not hide those of the rule."""

    def test_extended_rules(self, tmp_path):
        code, output = _april('build', 'lib.cs', '-o', str(tmp_path))
        assert code == 0, output

        code, output = _april('run', '--interpret', 'run.cs', str(tmp_path / 'lib.apl'))
        assert code == 0, output
        assert output.split('\n')[:9] == ['name', 'cvalue', 'one', 'one', 'cvalue', 'x', '( x )', 'name', 'pair'], output


@pytest.fixture(scope='module')
def lib(tmp_path_factory):
    path = tmp_path_factory.mktemp('owners')
    code, output = _april('build', 'lib2.cs', '-o', str(path))
    assert code == 0, output
    return path / 'lib2.apl'


class TestPatternOwners:
    """`%language name` begins the rules of a language: they are private to it (two owners can have a rule of the same name, one cannot refer to
    a private rule of the other), the public rules are those of the common patterns."""

    def test_same_name_in_two_owners(self, lib):
        code, output = _april('run', '--interpret', 'run2.cs', str(lib))
        assert code == 0, output
        assert output.split('\n')[:2] == ['name', 'cvalue'], output

    @pytest.mark.parametrize('library, message', [
        ('lib_pq.cs', 'the pattern is wrong at 5:1: the rule $helper is defined twice'),
        ('lib_pr.cs', 'the pattern is wrong at 4:1: $atom is a public rule, it is not defined again: add the alternatives with $+atom'),
    ])
    def test_a_pattern_that_is_wrong_is_refused_with_its_place(self, tmp_path, library, message):
        """The check is made when the library is loaded: the error is told with the language and the place in the pattern, and the process ends the normal way."""
        code, output = _april('build', library, '-o', str(tmp_path))
        assert code == 0, output

        source = tmp_path / 'err.cs'
        source.write_text('import System;\nusing System;\nclass Program { [EntryPoint] public static void Main() { Console.WriteLine(1); } }\n')

        code, output = _april('run', '--interpret', str(source), str(tmp_path / (library[:-3] + '.apl')))
        assert code == 1, output
        assert message in output, output

    @pytest.mark.parametrize('language', ['pp', 'ps'])
    def test_errors(self, lib, tmp_path, language):
        # pp: a rule of the other owner is not found; ps: %language before %public_end.
        source = tmp_path / 'err.cs'
        source.write_text('import System;\nusing System;\nclass Program { [EntryPoint] public static void Main() { Console.WriteLine(<%' + language + ' x %>); } }\n')

        code, output = _april('run', '--interpret', str(source), str(lib))
        assert code != 0, output

        # The pattern is built when the code needs it: the error is the one of the language, not a syntax error of the code that has the block.
        assert 'language "%s": the pattern is wrong' % language in output, output


_TEXT_LIBRARY = '''import System;

using System;
using System.Compiler.Languages;

[Language("pt")]
class PT : Language
{
    public override String GetLexicon() => "space skip = [ \t\r\n]+ ;\nhat = \\"^\\" ;";

    public override String GetPattern() =>
        %s;

    public override String Translate(ParseTree tree, LanguageContext context) => "0";
}
'''


class TestPatternText:
    """The text of the pattern of a language is checked when the language is registered: what is wrong is told with the place in the pattern (it was an
    error of the code that uses the language, at another place, or nothing when the language is in a file)."""

    @pytest.mark.parametrize('lines, message', [
        (['$: $nothing code_end? ;'],
         'at 1:4: the rule $nothing is not defined'),
        (['$a: hat ;', '$: ($a code_end? ;'],
         'at 2:4: "(" is not closed'),
        (['$: hat) code_end? ;'],
         'at 1:7: ")" has no "(" before it'),
        (['$: hat code_end?'],
         'the last rule does not end: ";" is missing'),
        (['$+_x: hat ;', '$: hat code_end? ;'],
         'at 1:1: $+_x extends a private rule'),
        (['$+nothing_public: hat ;', '$: hat code_end? ;'],
         'at 1:1: $+nothing_public extends a rule that is not public'),
        (['$a: hat ;', '$a: hat ;', '$: $a code_end? ;'],
         'at 2:1: the rule $a is defined twice'),
        (['$primary: hat ;', '$: $primary code_end? ;', '$+expression: $primary ;'],
         'at 1:1: $primary is a public rule, it is not defined again'),
    ])
    def test_the_pattern_is_refused_with_its_place(self, tmp_path, lines, message):
        pattern = ' + '.join('"%s\n"' % line.replace('"', '\\"') for line in lines)

        library = tmp_path / 'pt.cs'
        library.write_text(_TEXT_LIBRARY % pattern)

        code, output = _april('build', str(library), '-o', str(tmp_path))
        assert code == 0, output

        source = tmp_path / 'use.cs'
        source.write_text('import System;\nusing System;\nclass Program { [EntryPoint] public static void Main() { Console.WriteLine(1); } }\n')

        for text in (source.read_text(), source.read_text().replace('using System;\n', 'using System;\nusing language csharp; using language pt;\n', 1)):
            source.write_text(text)
            code, output = _april('run', '--interpret', str(source), str(tmp_path / 'pt.apl'))
            assert code == 1, output
            assert 'language "PT": the pattern is wrong ' in output and message in output, output
