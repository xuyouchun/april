#!/usr/bin/env python3
# Lists the lines of .cs files that have the words and / or / not outside comments and strings (the places that used them as operators or patterns).
import os
import re
import sys

WORDS = re.compile(r'\b(and|or|not)\b')
STRING = re.compile(r'@?"(?:[^"\\]|\\.)*"')
CHAR = re.compile(r"'(?:[^'\\]|\\.)*'")


def main(roots):
    for root in roots:
        for dirpath, _, files in os.walk(root):
            for name in files:
                if not name.endswith('.cs'):
                    continue

                path = os.path.join(dirpath, name)
                try:
                    text = open(path, encoding='utf-8-sig').read()
                except Exception:
                    continue

                text = re.sub(r'/\*.*?\*/', lambda m: '\n' * m.group(0).count('\n'), text, flags=re.S)
                for number, line in enumerate(text.split('\n'), 1):
                    code = CHAR.sub("''", STRING.sub('""', line))
                    code = re.sub(r'//.*', '', code)
                    if WORDS.search(code):
                        print('%s:%d: %s' % (path.replace('\\', '/'), number, line.strip()[:120]))


if __name__ == '__main__':
    main(sys.argv[1:])
