#! /usr/bin/python

import os
import subprocess

import common


class TestLangTree(common.Base):
    """The tree that the compiler gives to a language written in April: C++ writes the block, April reads it."""

    def test_read_sample(self, tmp_path):
        april = common.get_april_path()
        block = (tmp_path / 'sample.bin').as_posix()

        # Any code file does for the dump: the sample does not depend on it.
        code, out = subprocess.getstatusoutput(
            '%s dump lang-tree-sample -o %s struct_layout/layout_basic.cs' % (april, block))
        assert code == 0, out
        assert os.path.getsize(block) == 948

        code, out = subprocess.getstatusoutput(
            '%s run --interpret lang_tree/read_tree.cs -- %s' % (april, block))
        assert code == 0, out

        with open('lang_tree/read_tree.expect', encoding='utf-8') as f:
            expect = f.read().replace('\r', '').strip()

        assert out.replace('\r', '').strip() == expect
