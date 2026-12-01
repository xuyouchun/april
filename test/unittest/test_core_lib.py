#! /usr/bin/python

import pytest
import common


class TestCoreLib(common.Base):
    """The library (core_lib): the tests are in core_lib/<namespace>/, one folder for each namespace."""

    @pytest.fixture(params=[f for f in common.code_files_recursive('core_lib') if not f.startswith('System.ScientificComputing/')])
    def code_file(self, request):
        return request.param

    def test_april(self, code_file):
        self.run('core_lib/' + code_file)
