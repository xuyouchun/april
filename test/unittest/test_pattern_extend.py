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
