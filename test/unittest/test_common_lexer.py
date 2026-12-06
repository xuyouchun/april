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

        assert _tokens(output) == expected, output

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
