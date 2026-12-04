#! /usr/bin/python

import os
import re
import subprocess

import pytest
import common


def _cases():
    path = os.path.join(common.get_test_path(), 'lexicon')
    return sorted(f[:-4] for f in os.listdir(path) if f.endswith('.lex'))


class TestLexicon:
    """The lexicon of a language written in April (lang_lexicon.h): `april dump lexicon`. The first line of a .lex file has the literals of the
    pattern: `# literals: + - ( )`. The tokens (and the error) are compared with the .expect file."""

    @pytest.fixture(params=_cases())
    def case(self, request):
        return request.param

    def test_tokens(self, case):
        lex = 'lexicon/' + case + '.lex'
        with open(os.path.join(common.get_test_path(), lex), encoding='utf-8') as f:
            first = f.readline()

        literals = re.sub(r'^#\s*literals:\s*', '', first).strip()

        result = subprocess.run([common.get_april_path(), 'dump', 'lexicon', '--filter', literals, lex, 'lexicon/' + case + '.code'],
                                cwd=common.get_test_path(), stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                                universal_newlines=True, errors='replace')

        with open(os.path.join(common.get_test_path(), 'lexicon', case + '.expect'), encoding='utf-8') as f:
            expect = f.read().replace('\r', '').strip()

        assert (result.stdout + result.stderr).replace('\r', '').strip() == expect
