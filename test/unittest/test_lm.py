#! /usr/bin/python

import pytest
import common


class TestLm(common.Base):
    """The lm language (Loom): the parallel constructs that are written in the code of another language
    (``lm par xs | sum, <%lm par xs | sum %>, <%loom ... %>), analyzed by the patterns of lm and made to
    the calls of System.Threading.Loom.Par."""

    @pytest.fixture(params=common.code_files('lm'))
    def code_file(self, request):
        return request.param

    def test_april(self, code_file):
        self.run('lm/' + code_file)
