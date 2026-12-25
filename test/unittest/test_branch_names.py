#! /usr/bin/python

import os
import re


ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))



def _read(*path):
    with open(os.path.join(ROOT, *path), encoding='utf-8') as f:
        return f.read()


def _public_rules():
    # The public rules (common.src, before %public_end) have the value of their plain name: a branch of the base can be one of them.
    text = _read('modules', 'compile', 'common.src').split('%public_end')[0]
    return set(re.findall(r'^\$([a-z_][A-Za-z0-9_]*)\s*:', text, re.M))


def _rules():
    return set(re.findall(r'^\$base_([A-Za-z0-9_]+)', _read('modules', 'lang_cs', 'text.src'), re.M))


class TestBranchNames:
    """The branch of a rule `$base_x` is found by the title `x` of an `X_C(name, title)` (a title that does not match is a branch that is never found:
    its builder is not called and nothing tells it). The branches that only an implementation has are `impl_x`, in the rule `$base_impl_x`."""

    def test_the_title_of_every_branch_of_the_base_is_a_rule(self):
        source = _read('modules', 'lang_base', 'base_analyze_tree.cpp')
        rules = _rules()
        public = _public_rules()
        wrong = []
        for name, title in re.findall(r'X_C\((\w+),\s*_T\("([^"]*)"\)', source):
            if title.split('.')[0] not in rules and title not in public:
                wrong.append((name, title))
        assert not wrong, wrong

    def test_every_title_of_an_impl_branch_that_is_a_rule_begins_with_impl(self):
        # (decorate.__complex and defination_st.__item are parts of rules that have no impl_: their titles are the parts of those rules.)
        source = _read('modules', 'lang_base', 'base_analyze_tree.cpp') + _read('modules', 'compile', '__ast.h')
        wrong = [(n, t) for n, t in re.findall(r'X_C\((impl_\w+),\s*_T\("([^"]*)"\)', source)
                 if not t.startswith('impl_') and t not in ('decorate.__complex', 'defination_st.__item')]
        assert not wrong, wrong

    def test_every_rule_impl_has_a_branch(self):
        source = _read('modules', 'lang_base', 'base_analyze_tree.cpp') + _read('modules', 'compile', '__ast.h')
        titles = {t.split('.')[0] for t in re.findall(r'X_C\(\w+,\s*_T\("([^"]*)"\)', source)}
        missing = sorted(r for r in _rules() if r.startswith('impl_') and r not in titles)
        assert not missing, missing

    def test_no_name_has_the_old_underscore_or_the_old_prefix(self):
        text = _read('modules', 'lang_cs', 'text.src')
        assert not re.search(r'\$(cs|ap)_[a-z]', text)
        assert not re.search(r'\$base__', text)
