"""The features of Visual Basic that the language vb has to run (docs/lang-vb.md, the plan of the steps 1-7): a program of vb_gaps/ prints what its first line
says (`' EXPECT: a|b`, the lines of the output). The ones that vb cannot run yet are in PENDING: they are expected to fail (strictly: a program that
passes while it is in PENDING is a failure, so the list is kept short as the steps are done)."""
import os

import pytest

import common
import subprocess

DIRECTORY = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'vb_gaps')

# The step of the plan that gives each one is the comment of its group.
PENDING = {
    # Step 1: the semantics of the declarations and the calls.
    # Step 2: the lexer (the literals, the lines, the Option statements).
    
    'string_compare_option', 
    # Step 3: the small languages of vb (Async, Iterator, the literals).
    # Step 4: the events.
    # Step 5: the operators and the conversions.
    # Step 6: the library of Visual Basic.
    # Step 7: the rest.
}


def _names():
    return sorted(f[:-3] for f in os.listdir(DIRECTORY) if f.endswith('.vb'))


def _run(name, tmp_path):
    source = os.path.join(DIRECTORY, name + '.vb')
    text = open(source, encoding='utf-8', newline='').read()
    first = text.split('\n', 1)[0].strip()
    assert first.startswith("' EXPECT:"), name
    expected = first[len("' EXPECT:"):].strip().split('|')

    r = subprocess.run([common.get_april_path(), 'run', '--interpret', source], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                       universal_newlines=True, errors='replace', cwd=str(tmp_path), timeout=120,
                       env=dict(os.environ, APRIL_CACHE=str(tmp_path / 'cache')))
    out = [line for line in r.stdout.replace('\r', '').strip().split('\n')]
    assert r.returncode == 0, r.stdout[-1500:]
    assert out == expected, r.stdout[-1500:]


@pytest.mark.parametrize('name', _names())
def test_vb_program(name, tmp_path):
    if name in PENDING:
        with pytest.raises(AssertionError):
            _run(name, tmp_path)
        return

    _run(name, tmp_path)
