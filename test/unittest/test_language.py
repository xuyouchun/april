#! /usr/bin/python

import pytest
import common


class TestLanguage(common.Base):
    """Languages that are written in April: the base class, the attributes, the methods that the compiler calls."""

    @pytest.fixture(params=common.code_files('language'))
    def code_file(self, request):
        return request.param

    def test_april(self, code_file):
        self.run('language/' + code_file)


def _dump_languages(file):
    import subprocess
    return subprocess.run([common.get_april_path(), 'dump', 'languages', file], cwd=common.get_test_path(),
                          stdout=subprocess.PIPE, stderr=subprocess.PIPE, universal_newlines=True, errors='replace')


class TestLanguageHost(common.Base):
    """The compiler (C++) calls the languages through the host of the interpreter: `april dump languages`."""

    def test_dump(self):
        result = _dump_languages('language/dump_languages.cs')
        assert result.returncode == 0, result.stderr

        with open(common.get_test_path() + '/language/dump_languages.expect', encoding='utf-8') as f:
            expect = f.read().replace('\r', '').strip()

        assert result.stdout.replace('\r', '').strip() == expect

    def test_bad_name(self):
        result = _dump_languages('language/bad_name.cs')
        assert result.returncode != 0
        assert "the name 'averyveryverylongname' is longer than 16 characters" in result.stderr + result.stdout
