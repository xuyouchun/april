"""The words belong to the language that names them (docs/lang-vb.md, section 5): the patterns of a language that is not a host name no word of cs that
is not a token of the language. tools/check_language_words.py has the list of what is left to do."""
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def test_no_borrowed_words_but_the_pending_ones():
    result = subprocess.run([sys.executable, os.path.join(ROOT, 'tools', 'check_language_words.py')],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True)
    assert result.returncode == 0, result.stdout
