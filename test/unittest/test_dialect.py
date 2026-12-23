#! /usr/bin/python

import os
import re
import subprocess
import pytest
import common


DIRECTORY = os.path.join(common.get_test_path(), 'dialect')


def _april(*args):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


@pytest.fixture(scope='module')
def libs(tmp_path_factory):
    """The libraries of the dialects, built once."""
    directory = tmp_path_factory.mktemp('dialects')

    result = {}
    for name in ('calc', 'mini', 'words', 'plain', 'bare', 'parted', 'flagged', 'ctx'):
        out = directory / name
        out.mkdir()

        extra = [name + '_code.cs'] if os.path.exists(os.path.join(DIRECTORY, name + '_code.cs')) else []
        code, output = _april('build', name + '.dialect', *extra, '-o', str(out))
        assert code == 0, output
        result[name] = str(out / (name + '.apl'))

    return result


class TestDialect:
    """A .dialect file is the text of a language that is written in April: it is turned to the class of the language, that is built with the
    other sources (docs/dialect.md)."""

    @pytest.mark.parametrize('program, library, lines', [
        ('run_calc',    'calc',     ['20', '14', '9000000000', '6', '5']),      # operators of the left, a lexicon of its own, an action with fail
        ('run_mini',    'mini',     ['512', '121', '7', '10', '5', '7', '1']),  # right, prefix, postfix, list %*, list *, optional ?, full name
        ('run_words',   'words',    ['hello world', 'say hi']),                 # the lexer of C#, the elements that have a label
        ('run_plain',   'plain',    ['7', '8']),                                # no name: the alias, and the full name
        ('run_bare',    'bare',     ['42']),                                    # no name and no alias: the full name only
        ('run_flagged', 'flagged',  ['7', '7', '14', '16']),                    # flag: its own alternative, an expression: the `;` after it is the host's
        ('run_parted',  'parted',   ['14']),                                    # the class is partial: the helpers of the actions are in another file
        ('run_ctx',     'ctx',      ['short in run_ctx.cs']),                   # `context` in an action: the file of the block
    ])
    def test_run(self, libs, program, library, lines):
        code, output = _april('run', '--interpret', program + '.cs', libs[library])
        assert code == 0, output
        assert output.split('\n')[:len(lines)] == lines, output

    def test_error_of_the_action(self, libs, tmp_path):
        # fail(op, "...") in the action of the dialect: the error is at the operator, in the code of the block.
        code, output = _april('build', 'div_zero.cs', libs['calc'], '-o', str(tmp_path))
        assert code == 1, output
        assert re.search(r'error AP0034: division by zero\s+\S*div_zero\.cs:9:36', output), output


    def test_warning_of_the_action(self, libs, tmp_path):
        # warn(word, "...") in the action: a warning at the word, the translation goes on and the program is built.
        code, output = _april('build', 'warn_ctx.cs', libs['ctx'], '-o', str(tmp_path))
        assert code == 0, output
        assert re.search(r'warning AP4030: the word is long\s+\S*warn_ctx\.cs:9:', output), output


class TestDialectEntries:
    """`entry kind rule;` says where the code of the language starts in a file that has it (`using language x;`, docs/merged-languages-phase5.md): the rule is added
    to the public rule of the common patterns."""

    @staticmethod
    def _build(tmp_path, name):
        code, output = _april('build', name + '.dialect', '-o', str(tmp_path))
        assert code == 0, output
        return str(tmp_path / (name + '.apl'))

    def test_the_code_of_the_language_is_in_a_file(self, tmp_path):
        # primary (a rule of two alternatives), statement, member of a class and type name.
        library = self._build(tmp_path, 'entries')
        code, output = _april('run', '--interpret', 'entries_use.ap', library)
        assert code == 0, output
        assert output.split() == ['-4', '40', 'say', '4', '7', '5'], output

    def test_a_language_of_a_library_is_told_when_the_file_needs_it(self, tmp_path):
        # The code of a language that the file does not say: the error tells which `using language` the file needs (the languages of the libraries are tried too).
        library = self._build(tmp_path, 'entries')
        source = tmp_path / 'needs.cs'
        source.write_text('import System;\nusing System;\nclass P {\n    public static void Main() {\n        Int32 a = 4;\n        Int32 b = ^a;\n    }\n}\n', encoding='utf-8')
        code, output = _april('check', str(source), library)
        assert code != 0 and 'AP0009' in output and '`using language entries;`' in output, output
        assert output.count('* error') == 1, output

    def test_the_language_is_still_in_a_block(self, tmp_path):
        library = self._build(tmp_path, 'entries')
        code, output = _april('run', '--interpret', 'entries_block.cs', library)
        assert code == 0, output
        assert output.split() == ['-4'], output

    def test_the_operators_of_the_language(self, tmp_path):
        """A token of the lexicon that says `binary "*"` is an operator that has the priority of the operator of C#: its entry has the code of the expression
        (`left`, `right`, `operand` are the code of the operands). Operators that are one in the other are read again."""
        library = self._build(tmp_path, 'entry_ops')
        code, output = _april('run', '--interpret', 'entry_ops_use.ap', library)
        assert code == 0, output
        assert output.split() == ['1024', '17', '64', '-1', '5', '9'], output

    def test_the_priority_of_an_operator_is_told_by_its_relation_to_another(self, tmp_path):
        # `binary > "*"` is tighter than *, `<` looser, `> tight` tighter than another operator of the language, `right` is its direction.
        library = self._build(tmp_path, 'entry_ops_rel')
        code, output = _april('run', '--interpret', 'entry_ops_rel_use.ap', library)
        assert code == 0, output
        assert output.split() == ['18', '16', '21', '512', '64'], output

    def test_a_language_that_has_a_lexicon_of_its_own(self, tmp_path):
        # In a file the code has the tokens of the language, in a block the entry has no use.
        library = self._build(tmp_path, 'entry_own')
        code, output = _april('run', '--interpret', 'entry_own_use.ap', library)
        assert code == 0, output
        assert output.split() == ['42'], output

        code, output = _april('run', '--interpret', 'entry_own_block.cs', library)
        assert code == 0, output
        assert output.split() == ['5'], output


class TestDialectParams:
    """`param key = a | b;` and `when key == a:` before an alternative: the pattern is made for each combination of the values, and a file chooses them
    (`using language x(key: value);`, docs/lang-params.md)."""

    @staticmethod
    def _build(tmp_path):
        code, output = _april('build', 'styled.dialect', '-o', str(tmp_path))
        assert code == 0, output
        return str(tmp_path / 'styled.apl')

    def test_the_defaults_are_the_first_values(self, tmp_path):
        code, output = _april('run', '--interpret', 'styled_default.ap', self._build(tmp_path))
        assert code == 0, output
        assert output.split() == ['-4'], output

    def test_a_file_chooses_the_values(self, tmp_path):
        code, output = _april('run', '--interpret', 'styled_invert.ap', self._build(tmp_path))
        assert code == 0, output
        assert output.split() == ['-5', '40'], output

    def test_the_words_of_a_language_without_the_case(self, tmp_path):
        # `tokens { base csharp words nocase shout, now ; }`: shout, SHOUT and Shout are the same word.
        code, output = _april('build', 'nocase.dialect', '-o', str(tmp_path))
        assert code == 0, output
        code, output = _april('run', '--interpret', 'nocase_use.ap', str(tmp_path / 'nocase.apl'))
        assert code == 0, output
        assert output.split('\n')[:3] == ['> one'] * 3, output

    def test_the_keywords_of_a_lexicon_without_the_case(self, tmp_path):
        # `ident words nocase = ...;`: Begin, begin and BEGIN are one keyword.
        code, output = _april('build', 'nocase_own.dialect', '-o', str(tmp_path))
        assert code == 0, output
        code, output = _april('run', '--interpret', 'nocase_own.cs', str(tmp_path / 'nocase_own.apl'))
        assert code == 0, output
        assert output.split('\n')[:2] == ['7', '8'], output

    def test_the_case_of_the_words_is_a_parameter(self, tmp_path):
        # `words nocase when case == insensitive`: a file chooses it; without it the words are sensitive to the case.
        code, output = _april('build', 'nocase_param.dialect', '-o', str(tmp_path))
        assert code == 0, output
        lib = str(tmp_path / 'nocase_param.apl')

        code, output = _april('run', '--interpret', 'nocase_param_insensitive.ap', lib)
        assert code == 0, output
        assert output.split('\n')[:3] == ['> one'] * 3, output

        code, output = _april('run', '--interpret', 'nocase_param_default.ap', lib)
        assert code != 0 and 'NOW' in output, output

    def test_the_case_of_the_keywords_of_a_lexicon_is_a_parameter(self, tmp_path):
        # `ident words nocase when case == insensitive = ...;`: the value of the parameter by default is the one that says it.
        code, output = _april('build', 'nocase_param_own.dialect', '-o', str(tmp_path))
        assert code == 0, output
        lib = str(tmp_path / 'nocase_param_own.apl')

        code, output = _april('run', '--interpret', 'nocase_param_own.cs', lib)
        assert code == 0, output
        assert output.split('\n')[:2] == ['7', '8'], output

        # A language of its own in a block has no place for the parameters of the block.
        code, output = _april('run', '--interpret', 'nocase_param_own_site.cs', lib)
        assert code != 0 and 'takes no parameters there' in output, output

    def test_the_condition_of_nocase_names_a_parameter(self, tmp_path):
        code, output = _april('build', 'bad_nocase_key.dialect', '-o', str(tmp_path))
        assert code == 0, output

        source = tmp_path / 'use_bad.ap'
        source.write_text('import System;\nusing language csharp; using language badnocasekey;\nclass P { }\n')
        code, output = _april('run', '--interpret', str(source), str(tmp_path / 'bad_nocase_key.apl'))
        assert code != 0 and '"mode" is not a parameter of the language' in output, output

    def test_a_value_that_the_language_does_not_have(self, tmp_path):
        source = tmp_path / 'bad_value.ap'
        source.write_text('import System;\nusing language csharp; using language styled(word: nope);\nclass P { }\n')
        code, output = _april('run', '--interpret', str(source), self._build(tmp_path))
        assert code != 0 and 'has no value "nope"' in output, output


class TestDialectErrors:
    """The errors of a .dialect file are told with their places in the file."""

    @pytest.mark.parametrize('file, message, line, column', [
        ('bad_name',            'the name "missing" is not a rule or a token',              7, 16),
        ('bad_labels',          'the label "number" is used twice',                         7, 16),
        ('bad_lexicon',         'a pattern is expected',                                    7, 24),
        ('bad_recursion',       'the rule starts with itself',                              7, 9),
        ('bad_no_root',         'the dialect has no root',                                  1, 1),
        ('bad_flag_twice',      'flag is told twice',                                       7, 5),
        ('bad_language_name',   'the name must be lowercase letters',                       3, 10),
        ('bad_target',          'target "java" is not supported yet: only csharp',          4, 12),
        ('bad_target_twice',    'target is told twice',                                     5, 5),
        ('bad_entry_kind',      '"thing" is not a kind of code that an entry can be',       4, 11),
        ('bad_entry_rule',      '"nothing" is not a rule',                                  4, 19),
        ('bad_entry_twice',     'the entry is told twice',                                  5, 11),
        ('bad_entry_op_rule',   '"r" is not a token: an operator is a token of the lexicon', 4, 27),
        ('bad_entry_op_arity',  'the token "opposite" is not a binary operator in the lexicon', 9, 27),
        ('bad_entry_op_action', 'the entry of an operator has an action',                   9, 11),
        ('bad_entry_action',    'only the entry of an operator has an action',              4, 11),
        ('bad_param_guard',     '"other" is not a value of the parameter "word"',           12, 22),
        ('bad_param_empty',     'the rule has no alternatives when word = invert',          10, 5),
    ])
    def test_error(self, file, message, line, column, tmp_path):
        code, output = _april('build', file + '.dialect', '-o', str(tmp_path))
        assert code == 1, output
        assert re.search(r'error AP0035: ' + re.escape(message) + r'[^\n]*\n\S*%s\.dialect:%d:' % (file, line), output), output

    @pytest.mark.parametrize('file, code, message, line, column', [
        # An action is the text to the next `;`: without it the action takes the next lines, and the braces are missing at the end.
        ('bad_syntax',          'AP0003', 'expected "}"',                   9, 2),
        ('bad_syntax_root',     'AP0003', 'expected ";"',                   8, 11),
        ('bad_char',            'AP0002', 'unexpected token "@"',           6, 16),
        # The words of the language of the dialect (rule, code, root...) are not names.
        ('bad_reserved',        'AP0002', 'unexpected token "rule"',        8, 5),
    ])
    def test_syntax_error(self, file, code, message, line, column, tmp_path):
        """The syntax of the file is checked by the pattern of the language (modules/lang_dialect/text.src): the errors are those of the analyzer."""
        result, output = _april('build', file + '.dialect', '-o', str(tmp_path))
        assert result == 1, output
        assert re.search(r'error %s: %s\s+\S*%s\.dialect:%d:%d' % (code, re.escape(message), file, line, column), output), output

    def test_error_of_csharp_in_an_action(self, tmp_path):
        # The code of an action is C#: its errors are at its line of the dialect file.
        code, output = _april('build', 'bad_action.dialect', '-o', str(tmp_path))
        assert code == 1, output
        assert re.search(r'error AP3200: variable "nothing" is not defined\s+\S*bad_action\.dialect:9:', output), output
