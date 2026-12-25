#! /usr/bin/python

import os
import re
import subprocess
import common


DIRECTORY = os.path.join(common.get_test_path(), 'common_lexer')


def _april(*args, env=None):
    result = subprocess.run((common.get_april_path(),) + args, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                            universal_newlines=True, errors='replace', cwd=DIRECTORY, env=env)
    return result.returncode, re.sub(r'\x1b\[[0-9;]*m', '', result.stdout)


def _tokens(output):
    """The lines that APRIL_DUMP_LANG=merged_tokens writes: `kinds 'text' line:column`."""
    return [line for line in output.replace('\r', '').split('\n') if re.search(r"'\s\d+:\d+$", line)]


class TestCommonLexer:
    """The readers of the languages of a file (docs/common-lexer.md, L1): each language reads at the same places with its own reader, and what they
    read is put together. APRIL_DUMP_LANG=merged_tokens writes the tokens that the languages of a file read."""

    def test_languages_read_the_same_code(self, tmp_path):
        code, output = _april('build', 'lib.cs', '-o', str(tmp_path))
        assert code == 0, output

        env = dict(os.environ, APRIL_DUMP_LANG='merged_tokens')
        code, output = _april('run', '--interpret', 'tokens.ap', str(tmp_path / 'lib.apl'), env=env)

        with open(os.path.join(DIRECTORY, 'tokens.expected'), encoding='utf-8') as file:
            expected = file.read().replace('\r', '').strip().split('\n')

        # The code of the program has a `\` that lx has no rule for: the analyzer tries the languages that are not said (vb reads it, AP0009) and the tokens
        # of that try are written after the ones of the file.
        assert _tokens(output)[:len(expected)] == expected, output

    def test_probe_reads_what_the_enumerator_reads(self, tmp_path):
        """The probe of cs gives the same tokens as its enumerator: the library System is built with both, and it is the same file."""
        root = common.get_root_path()
        project = os.path.join(root, 'core_lib', 'System', 'System.project')

        first, second = tmp_path / 'first', tmp_path / 'second'
        first.mkdir()
        second.mkdir()

        code, output = _april('build', project, '-o', str(first))
        assert code == 0, output

        code, output = _april('build', project, '-o', str(second), env=dict(os.environ, APRIL_PROBE_READ='1'))
        assert code == 0, output

        with open(first / 'System.apl', 'rb') as a, open(second / 'System.apl', 'rb') as b:
            assert a.read() == b.read()


class TestForks:
    """The readings of the characters that disagree are all followed (docs/common-lexer.md, L2): the rule `note` of the lexicon of the test languages
    is maybe, `a # b` is a comment after `a`, or the operator `#` between two names. The analyzer goes on with both and the grammar tells."""

    @staticmethod
    def _run(tmp_path, source):
        code, output = _april('build', 'fork_lib.cs', '-o', str(tmp_path))
        assert code == 0, output

        return _april('run', '--interpret', source, str(tmp_path / 'fork_lib.apl'))

    @staticmethod
    def _results(output):
        """The lines of the program (what it writes), without the warnings and the code that they show."""
        return [line.strip() for line in output.replace('\r', '').strip().split('\n') if line.strip().startswith('name')]

    def test_the_grammar_tells_the_reading(self, tmp_path):
        code, output = self._run(tmp_path, 'fork_run.cs')
        assert code == 0, output

        # Both fit: the comment (the longest reading, the first lane), it is told as a warning. Only the operator fits. Only the comment fits.
        assert self._results(output) == ['name', 'name hash name', 'name']
        assert output.count('warning AP0007') == 1, output

    def test_a_fork_after_a_comment_and_more_forks(self, tmp_path):
        code, output = self._run(tmp_path, 'fork_e3.cs')
        assert code == 0, output
        assert output.strip() == 'name hash name'

        code, output = self._run(tmp_path, 'fork_e4.cs')
        assert code == 0, output
        assert self._results(output) == ['name']

    def test_no_lane_fits(self, tmp_path):
        # The code that no reading fits is told as an error (the first reading is the one that the repairs work on).
        code, output = self._run(tmp_path, 'fork_e1.cs')
        assert code != 0 and 'expected "name"' in output, output

        code, output = self._run(tmp_path, 'fork_e2.cs')
        assert code != 0 and 'error AP' in output, output

    def test_a_lane_that_is_dropped_tells_nothing(self, tmp_path):
        # The operator reading of `a # b /* c` has a comment that is not closed: the reading is not the code, so its error is not told.
        code, output = self._run(tmp_path, 'fork_e6.cs')
        assert code == 0, output
        assert output.strip() == 'name'

    def test_the_rank_decides_and_it_is_told(self, tmp_path):
        """Both readings go on to the same place (docs/common-lexer.md, L4): the first one is the code, and the other one is told as a warning."""
        code, output = self._run(tmp_path, 'fork_e7.cs')
        assert code == 0, output
        assert self._results(output) == ['name semi']
        assert 'warning AP0007' in output and 'is read as a comment, it can be read as the tokens "#" "b" too' in output, output


class TestUnreadable:
    """A character that no language of the code reads: the languages append nothing, the merged reader makes the token of the error (and the analyzer tells
    it as an unexpected token)."""

    @staticmethod
    def _lib(tmp_path):
        code, output = _april('build', 'lib.cs', '-o', str(tmp_path))
        assert code == 0, output

    def test_in_a_file_of_languages_the_code_goes_on(self, tmp_path):
        self._lib(tmp_path)

        code, output = _april('run', '--interpret', 'unreadable_merged.ap', str(tmp_path / 'lib.apl'))
        assert code != 0, output
        assert 'unexpected token "`"' in output, output
        assert output.count('error AP') == 2, output

    def test_a_lexicon_alone_stops_at_the_character(self, tmp_path):
        code, output = self._run_fork(tmp_path, 'unreadable_block.cs')
        assert code != 0, output
        assert 'unexpected token "??"' in output, output
        assert output.count('error AP') == 1, output

    @staticmethod
    def _run_fork(tmp_path, source):
        code, output = _april('build', 'fork_lib.cs', '-o', str(tmp_path))
        assert code == 0, output

        return _april('run', '--interpret', source, str(tmp_path / 'fork_lib.apl'))
