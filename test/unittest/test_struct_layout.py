#! /usr/bin/python

import pytest
import common


class TestStructLayout(common.Base):
    """[StructLayout] / [FieldOffset]: the layout of a struct as a compiler of C gives it."""

    @pytest.fixture(params=common.code_files('struct_layout'))
    def code_file(self, request):
        return request.param

    def test_april(self, code_file):
        self.run('struct_layout/' + code_file)
