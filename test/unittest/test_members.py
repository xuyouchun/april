#! /usr/bin/python

import os
import re
import subprocess
import common


DIRECTORY = os.path.join(common.get_test_path(), 'members')


def _april(*args, env=None):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


class TestMembers:
    """Languages that are written in April are members of a file (docs/merged-languages-phase5.md, steps 2 and 3, and docs/common-lexer.md, L5): the
    rules of the language are added to the grammar of the file, and the code of the language in the file is an entry (APRIL_DUMP_LANG=records)."""

    @staticmethod
    def _run(tmp_path, library, source, records=False):
        code, output = _april('build', library, '-o', str(tmp_path))
        assert code == 0, output

        env = dict(os.environ, APRIL_DUMP_LANG='records') if records else None
        return _april('run', '--interpret', source, str(tmp_path / (os.path.splitext(library)[0] + '.apl')), env=env)

    def test_a_member_that_is_not_used(self, tmp_path):
        code, output = self._run(tmp_path, 'lib_pw.cs', 'pw_unused.ap')
        assert code == 0, output
        assert output.split() == ['3'], output

    def test_the_code_of_a_member_is_a_record(self, tmp_path):
        code, output = self._run(tmp_path, 'lib_pw.cs', 'pw_use.ap', records=True)
        assert code == 0, output
        assert output.replace('\r', '').split('\n')[:2] == ["pw primary pw_pair '^x'", '0'], output

    def test_a_member_has_a_lexicon_of_its_own(self, tmp_path):
        # The grammar of the file tells how `#` is read: `A # B` has the operator of the language (the comment would take the `;`).
        code, output = self._run(tmp_path, 'lib_lx.cs', 'lx_op.ap', records=True)
        assert code == 0, output
        assert output.replace('\r', '').split('\n')[:2] == ["lx primary lx_op 'A # B'", '5'], output

        # And here only the comment fits: the next line goes on with the code of C#.
        code, output = self._run(tmp_path, 'lib_lx.cs', 'lx_comment.ap', records=True)
        assert code == 0, output
        assert output.split() == ['10'], output

    def test_both_readings_fit(self, tmp_path):
        # The comment is taken (the longest reading), and the other one is told.
        code, output = self._run(tmp_path, 'lib_lx.cs', 'lx_both.ap')
        assert code == 0, output
        assert 'warning AP0007' in output and '"# B" is read as a comment, it can be read as the tokens "#" "B" too' in output, output
        assert output.split()[-1] == '3', output

    def test_a_language_names_the_public_rules_in_a_block(self, tmp_path):
        """`$expression` is the expression of C#: the block is read with the rules of cs, the language gets the rule and the text of what cs matched."""
        code, output = self._run(tmp_path, 'lib_pe.cs', 'pe_block.cs')
        assert code == 0, output
        assert output.strip() == 'expression:1 + 2 * x', output

    def test_a_language_that_has_a_lexicon_of_its_own_names_the_public_rules_in_a_block(self, tmp_path):
        """The code of C# in the block is read at the same places by the reader of cs and the one of the language (docs/merged-languages-phase5.md, step 1)."""
        code, output = self._run(tmp_path, 'lib_ox.cs', 'ox_block.cs')
        assert code == 0, output
        assert output.replace('\r', '').split('\n')[:2] == ['expression:1 + 2 * x', 'expression:(x + 1) * 2'], output

    def test_the_operators_of_a_member_are_entries(self, tmp_path):
        """`name binary "*" = "**" ;` in a lexicon: the token is an operator that has the priority and the direction of the one of C#, and the expression that has
        it (with its operands) is the code of the language: a binary, a prefix and a postfix operator, the operators that are one in the other (a round more)."""
        code, output = self._run(tmp_path, 'lib_op.cs', 'op_use.ap')
        assert code == 0, output
        assert output.split() == ['1024', '17', '64', '-1', '5', '9'], output

    def test_an_operator_that_c_has_not_is_an_error(self, tmp_path):
        """`pow binary "@@"`: C# has no operator like it. The language is refused with an error, and the process ends the normal way (it crashed when the
        error was thrown by the constructor of the service of the language)."""
        code, output = self._run(tmp_path, 'lib_op_bad.cs', 'op_bad_use.ap')
        assert code == 1, output
        assert 'the token "pow" is a binary operator like "@@", and C# has no such operator' in output, output

    def test_a_language_names_the_public_rules_in_a_file(self, tmp_path):
        code, output = self._run(tmp_path, 'lib_pe.cs', 'pf_use.ap', records=True)
        assert code == 0, output
        assert output.replace('\r', '').split('\n')[:2] == ["pf primary pf_neg '^(x + 2)'", '0'], output

    def test_the_code_of_a_member_is_translated(self, tmp_path):
        """The file is read with the rules of the languages, their code is translated and the file is read again (phase 5, step 4)."""
        code, output = self._run(tmp_path, 'lib_pn.cs', 'pn_use.ap')
        assert code == 0, output
        assert output.split() == ['-11', '7'], output

    def test_a_member_and_a_language_that_is_built_in(self, tmp_path):
        code, output = self._run(tmp_path, 'lib_pn.cs', 'pn_c.ap')
        assert code == 0, output
        assert output.split() == ['0'], output

    def test_an_error_of_the_translation_is_told_at_its_code(self, tmp_path):
        code, output = self._run(tmp_path, 'lib_pn.cs', 'pz_use.ap')
        assert code != 0
        assert output.count('no ^ here') == 3, output
        assert 'pz_use.ap:12:19' in output and 'pz_use.ap:14:27' in output and 'pz_use.ap:14:32' in output, output

    def test_the_kinds_of_code(self, tmp_path):
        """A language adds a statement, a member of a type, an item of a file, the name of a type (phase 5, step 5): each has its placeholder in the
        first reading, and the translation takes its place."""
        cases = [
            ('ks_use.ap',  ['statement x', 'end']),
            ('ks_more.ap', ['statement x'] * 5),
            ('km_use.ap',  ['7']),
            ('km_more.ap', ['15']),
            ('kd_use.ap',  ['42']),
            ('kd_more.ap', ['84']),
            ('kd_ns.ap',   ['126']),
            ('kt_use.ap',  ['5000000001']),
            ('kt_more.ap', ['8000000003']),
        ]

        code, output = _april('build', 'lib_kinds.cs', '-o', str(tmp_path))
        assert code == 0, output

        for source, expected in cases:
            code, output = _april('run', '--interpret', source, str(tmp_path / 'lib_kinds.apl'))
            assert code == 0, (source, output)
            assert [line.strip() for line in output.replace('\r', '').strip().split('\n')] == expected, (source, output)

    def test_the_errors_are_told_at_the_text_of_the_user(self, tmp_path):
        """The text that a language makes has other lines and columns than the code: an error of C# is told at the text that the user wrote (step 6): in the
        code that follows a translation on its line, in the lines after a translation that has more than one line, and in the translation (at the mark, or
        at the whole code of the language when it has none)."""
        import json

        code, output = _april('build', 'lib_pos.cs', '-o', str(tmp_path))
        assert code == 0, output

        cases = [
            ('po_error.ap', [(12, 24), (13, 20), (14, 35)]),
            ('pu_error.ap', [(12, 24), (13, 19), (14, 35)]),
        ]

        for source, expected in cases:
            code, output = _april('run', '--interpret', '--diagnostics=json', source, str(tmp_path / 'lib_pos.apl'))
            assert code != 0, (source, output)

            places = []
            for line in output.replace('\r', '').split('\n'):
                if line.startswith('{'):
                    item = json.loads(line)
                    if item.get('code') == 'AP3200':
                        places.append((item['line'], item['column']))

            assert places == expected, (source, output)

    def test_a_weight_works_inside_its_language(self, tmp_path):
        """A weight (`!:token`) of a rule works between the rules of one language: `^a;` has two rules of `wb`, the one with the weight is taken. A rule of
        `wa` that has a weight and reads the code that cs reads too (`Int32 y;`) does not win over cs: the language that is before decides, the weights
        are not looked at (docs/merged-languages-phase5.md, 4.7)."""
        code, output = _april('build', 'lib_wt.cs', '-o', str(tmp_path))
        assert code == 0, output

        cases = [
            ('wt_cross.ap', ['end']),
            ('wt_inner.ap', ['wb_b', 'end']),
        ]

        for source, expected in cases:
            code, output = _april('run', '--interpret', source, str(tmp_path / 'lib_wt.apl'))
            assert code == 0, (source, output)

            # The code that cs and wa both read has the warning AP0008 before the output (the next test).
            lines = [line.strip() for line in output.replace('\r', '').strip().split('\n')]
            assert lines[-len(expected):] == expected, (source, output)

    def test_the_code_that_two_languages_read_is_told(self, tmp_path):
        """`Int32 y;` is a declaration of cs and a rule of `wa` (`name name ;`): the language that is first in the file (cs) is taken, and one warning AP0008
        tells it, at the code. A rule of a language that is not the same code (a pipeline of lm that goes on, `par xs | map (...)`) is not told."""
        code, output = _april('build', 'lib_wt.cs', '-o', str(tmp_path))
        assert code == 0, output

        code, output = _april('run', '--interpret', 'wt_cross.ap', str(tmp_path / 'lib_wt.apl'))
        assert code == 0, output
        assert output.count('warning AP0008') == 1, output
        assert 'this code is read as the code of csharp, the code of wa can read it too' in output, output
        assert 'wt_cross.ap:11:9' in output and output.split()[-1] == 'end', output

        # The language that is first in the file reads it: no tie to tell (the file has the same code and one language that can read it).
        code, output = _april('run', '--interpret', 'wt_inner.ap', str(tmp_path / 'lib_wt.apl'))
        assert code == 0, output
        assert 'AP0008' not in output, output

    def test_the_words_of_a_language(self, tmp_path):
        """A language that has the lexer of C# says its words (`words shout, par ;`): names in the code that has not the language, keywords where
        the grammar of the language asks them (docs/merged-languages-step7.md): in a block, in a file, the same word in two languages, a word of a
        language that is not in the file."""
        code, output = _april('build', 'lib_wd.cs', '-o', str(tmp_path))
        assert code == 0, output

        cases = [
            ('wd_block.cs', ['10', '6']),
            ('wd_file.ap',  ['10', '14', '7']),
            ('wd_two.ap',   ['10', '15', '100']),
            ('wd_other.ap', ['15', '9']),
            ('wd_after.ap', ['105', '100']),           # the translation has a word as a name: it is a name when the file is read again
            ('wd_cs_words.ap', ['7', '15', '15']),     # words that cs has too (get, where): the tokens of cs, names where cs asks a name
            ('wd_cs_words.cs', ['15', '15']),
        ]

        for source, expected in cases:
            code, output = _april('run', '--interpret', source, str(tmp_path / 'lib_wd.apl'))
            assert code == 0, (source, output)
            assert [line.strip() for line in output.replace('\r', '').strip().split('\n')] == expected, (source, output)

        # A name that nobody knows is an error still: the typo of a token is not a word.
        code, output = _april('run', '--interpret', 'wd_typo.cs', str(tmp_path / 'lib_wd.apl'))
        assert code != 0 and 'unknown token nmae' in output, output

    def test_lq_and_lm_are_members_of_a_file(self, tmp_path):
        """The languages lq and lm are written in C++ and they are members of a file as the languages of April are (docs/merged-languages-step7.md, 7b): their
        rules are a segment of the pattern of the file, a query is an element of an expression and the loops of lm are statements, their keywords are read by
        a probe of their own (names in the code of the file), and the nodes they make are the ones of the blocks."""
        code, output = _april('build', 'lib_wd.cs', '-o', str(tmp_path))
        assert code == 0, output

        cases = [
            ('lq_file.ap',    ['5,4,3', '15,12,9,6,3', '103', '13,22,31']),
            ('lm_file.ap',    ['7', '110', '4', '45', '3']),
            ('lql_both.ap',   ['3,4,5', '45', '15', '50,40,20,30']),
            ('lq_others.ap',  ['7', '8', '9']),      # with c (it has no probe: the readers are one over the other) and a language of April that has words
        ]

        for source, expected in cases:
            code, output = _april('run', '--interpret', source, str(tmp_path / 'lib_wd.apl'))
            assert code == 0, (source, output)
            assert [line.strip() for line in output.replace('\r', '').strip().split('\n')] == expected, (source, output)
