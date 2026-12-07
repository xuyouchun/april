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
