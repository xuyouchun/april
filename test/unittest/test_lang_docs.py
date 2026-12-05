#! /usr/bin/python
"""The documents of the languages (docs/lang-command.md): the examples of them are run, and the documents of the languages have the same examples and the same sections."""

import os
import re
import subprocess

import pytest
import common
import lang_docs


DOC_DIRECTORY = os.path.join(common.get_root_path(), 'core_lib', 'System.ScientificComputing', 'Language', 'doc')
DOCUMENTS = ['Scientific.en.md', 'Scientific.zh.md']


@pytest.fixture(scope='module')
def library(tmp_path_factory):
    """System.ScientificComputing.apl, made from core_lib/System.ScientificComputing."""
    out = tmp_path_factory.mktemp('scidocs')
    solution = os.path.join(common.get_root_path(), 'core_lib', 'System.ScientificComputing', 'ScientificComputing.solution')

    r = subprocess.run([common.get_april_path(), 'build', solution, '-o', str(out)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace')
    assert r.returncode == 0, r.stdout

    return str(out / 'System.ScientificComputing.apl')


def _path(name):
    return os.path.join(DOC_DIRECTORY, name)


def _plain(code):
    """The code of an example without its comments (they are in the language of the document)."""
    lines = []
    for line in code:
        line = re.sub(r'//.*$', '', line)
        line = re.sub(r'#.*$', '', line)
        if line.strip():
            lines.append(line.rstrip())

    return lines


def _sections(path):
    return [(m.group(1), m.group(2)) for m in (re.match(r'^(#+) .*\{#([\w-]+)\}\s*$', line) for line in lang_docs.read_lines(path)) if m]


@pytest.mark.parametrize('name', DOCUMENTS)
def test_the_examples_give_their_output(library, name):
    env = dict(os.environ)
    examples, outputs, error = lang_docs.run(_path(name), library, common.get_april_path(), env)
    assert outputs is not None, error
    assert len(examples) >= 20

    wrong = [(e.line, lang_docs.expected_of(e), o) for e, o in zip(examples, outputs) if lang_docs.expected_of(e) != o]
    assert not wrong, wrong


def test_the_languages_have_the_same_examples():
    en = lang_docs.examples_of(lang_docs.read_lines(_path('Scientific.en.md')))
    zh = lang_docs.examples_of(lang_docs.read_lines(_path('Scientific.zh.md')))

    assert len(en) == len(zh)
    for a, b in zip(en, zh):
        assert _plain(a.code) == _plain(b.code), (a.line, b.line)
        assert lang_docs.expected_of(a) == lang_docs.expected_of(b), (a.line, b.line)


def test_the_languages_have_the_same_sections():
    en, zh = _sections(_path('Scientific.en.md')), _sections(_path('Scientific.zh.md'))

    assert en == zh
    ids = [i for _, i in en]
    assert len(ids) == len(set(ids))

    # The sections that every document of a language has (docs/lang-command.md).
    for needed in ('summary', 'quickstart', 'syntax', 'values', 'literals', 'operators', 'indexing', 'statements', 'functions', 'host', 'examples', 'errors', 'limits'):
        assert needed in ids


def test_the_document_is_shown(library):
    """april lang document: the text of the resource, the summary of list, the sections."""
    environment = dict(os.environ)
    environment['APRIL_LANG'] = 'en'

    def run(*args):
        r = subprocess.run((common.get_april_path(), 'lang') + args, stdout=subprocess.PIPE, stderr=subprocess.PIPE, env=environment)
        return r.returncode, r.stdout.decode('utf-8').replace('\r\n', '\n'), r.stderr.decode('utf-8')

    code, out, err = run('list', library)
    assert code == 0, err
    row = [line for line in out.split('\n') if line.startswith('science')][0]
    assert 'numbers, vectors and matrices' in row

    code, out, err = run('document', 'sci', library, '--section', 'indexing')
    assert code == 0, err
    assert out.startswith('## Indexing\n')
    assert '### Logical indexes' in out and '### Assignments' in out
    assert '## Statements' not in out

    code, out, err = run('document', 'sci', library, '--lang', 'zh', '--section', 'indexing')
    assert code == 0, err
    assert out.startswith('## 下标\n')
