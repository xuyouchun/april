import sys

def edit(path, pairs):
    s = open(path, encoding='utf-8', newline='').read()
    nl = '\r\n' if '\r\n' in s else '\n'
    s = s.replace('\r\n', '\n')
    for old, new, *cnt in pairs:
        n = cnt[0] if cnt else 1
        c = s.count(old)
        if c != n:
            print('MISMATCH in %s: expected %d got %d for: %s' % (path, n, c, old[:80].replace('\n', '\\n')))
            sys.exit(1)
        s = s.replace(old, new)
    open(path, 'w', encoding='utf-8', newline='').write(s.replace('\n', nl))
    print('ok', path)
