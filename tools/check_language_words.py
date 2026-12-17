#!/usr/bin/env python3
"""Checks that the patterns of the languages that are not hosts name no word of the vocabulary of cs that is not a token of the language
(docs/lang-vb.md, section 5: a word belongs to the language that names it).

A language that still names words of cs is in PENDING with the words (the work that is left): the check fails for a word that is not there, and
for a word of PENDING that the language owns now (the list must get shorter).

Usage: tools/check_language_words.py            (exit code 1 on a problem)
"""
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

HOSTS = ('lang_cs', 'lang_april', 'lang_dialect', 'lang_apl')

# The words that these languages still take from cs (to make their own, one language at a time).
PENDING = {
}


def cs_words():
    path = os.path.join(ROOT, 'include', 'modules', 'common_token', '__common_token_type.h')
    text = open(path, encoding='utf-8', errors='replace').read()
    return set(re.findall(r'\bk_([a-z_]+)\b', text))


def own_words(module):
    words = set()
    for path in glob.glob(os.path.join(ROOT, 'modules', module, '*_tree.h')):
        text = open(path, encoding='utf-8', errors='replace').read()
        words |= set(re.findall(r'\bk_([a-z_]+)\b', text))
    return words


def named_words(path):
    lines = [l for l in open(path, encoding='utf-8', errors='replace').read().split('\n') if not l.lstrip().startswith('#') and not l.startswith('%')]
    text = re.sub(r'\$\+?[A-Za-z_]+', '', '\n'.join(lines))
    return set(re.findall(r'(?<![\\A-Za-z_$])([a-z_][a-z_]*)(?![A-Za-z_])(?!:)', text))   # name:$rule is a label of a child (a name of the node), not a word


def main():
    vocabulary = cs_words()
    problems = []

    for path in sorted(glob.glob(os.path.join(ROOT, 'modules', 'lang_*', 'text.src'))):
        module = os.path.basename(os.path.dirname(path))
        if module in HOSTS:
            continue

        borrowed = (named_words(path) & vocabulary) - own_words(module)
        pending = PENDING.get(module, set())

        for word in sorted(borrowed - pending):
            problems.append('%s names the word of cs "%s" that is not a token of the language' % (module, word))

        for word in sorted(pending - borrowed):
            problems.append('%s: "%s" is not borrowed any more: take it out of PENDING in tools/check_language_words.py' % (module, word))

    for line in problems:
        print(line)

    return 1 if problems else 0


if __name__ == '__main__':
    sys.exit(main())
