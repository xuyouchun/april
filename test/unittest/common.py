
#! /usr/bin/python

import os
import sys
import subprocess
import re

import pytest

##############################################################################

""" Returns parent path """
def __get_parent_path(path, level = 1):
    for k in range(level):
        path = os.path.dirname(path)
    return path

def colorize(num, string, bold=False, highlight=False):
    attr = []

    if highlight:
        num += 10;

    attr.append(str(num))

    if bold:
        attr.append('1')

    return '\x1b[%sm%s\x1b[0m' % (';'.join(attr), string)

##############################################################################

""" Returns april root path """
def get_root_path():
    return __get_parent_path(__file__, 3)

def get_absolute_path(path):
    return os.path.join(get_root_path(), path)

""" Returns april bin file path """
def get_april_path():
    return get_absolute_path("bin/april")

""" Returns the path that contains test files """
def get_test_path():
    return get_absolute_path("test/unittest")

""" Returns the code files (*.cs) of a directory of test files, sorted by name """
def code_files(directory):
    path = os.path.join(get_test_path(), directory)
    return sorted(f for f in os.listdir(path) if f.endswith('.cs'))

""" Returns the code files (*.cs) of a directory and its sub directories, as paths (with /) that are relative to it """
def code_files_recursive(directory):
    root = os.path.join(get_test_path(), directory)
    result = []
    for path, dirs, files in os.walk(root):
        for f in files:
            if f.endswith('.cs'):
                result.append(os.path.relpath(os.path.join(path, f), root).replace(os.sep, '/'))
    return sorted(result)

""" Runs a code file or project file or solution file """
def run_file(file):
    april_path = get_april_path()
    test_file = os.path.join(get_test_path(), file)

    if not os.path.exists(test_file):
        raise RuntimeError("Code file " + test_file + " not exists")

    # The programs of the tests run with the interpreter: they are the tests of it, and of the
    # compiler. The native back end has its own tests.
    command = april_path + " run --interpret " + file
    print(colorize(36, command))

    # A test that does not end (a loop of the program or of the compiler) is killed: APRIL_TEST_TIMEOUT seconds, 300 if not set.
    try:
        done = subprocess.run([april_path, "run", "--interpret", file], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                              text=True, timeout=float(os.environ.get("APRIL_TEST_TIMEOUT", "300")))
    except subprocess.TimeoutExpired as e:
        out = e.stdout.decode(errors='replace') if isinstance(e.stdout, bytes) else (e.stdout or "")
        raise RuntimeError("Timeout: the test does not end\n" + out[-4000:])

    code, ret = done.returncode, done.stdout
    if ret.endswith("\n"):
        ret = ret[:-1]

    if code != 0:
        # The output tells why: a failure that happens now and then leaves nothing else.
        raise RuntimeError("Status code is " + str(code) + "\n" + ret[-4000:])
        
    return ret


##############################################################################

class Base:

    def run(self, file):
        self.__run(file);

    def __run(self, file):
        result = run_file(file)
        result = re.sub(r"^[\n\r]*|[\n\r]*$", "", result)

        expect = self.__read_expect(file).replace("\r", "")
        expect = re.sub(r"^[\n\r]*|[\n\r]*$", "", expect)

        results = re.split(r'[\r\n]+', result);
        expects = re.split(r'[\r\n]+', expect);

        succeed = True
        line = -1

        if len(results) == len(expects):
            for k in range(len(results)):
                if results[k] != expects[k]:
                    succeed = False
                    line = k
                    break
        else:
            succeed = False

        if not succeed:
            if '\n' in expect or '\n' in result:
                print(colorize(35, "EXPECT:\n") + expect)
                print(colorize(35, "ACTUAL:\n") + result)
            else:
                print(colorize(35, "EXPECT: ") + expect)
                print(colorize(35, "ACTUAL: ") + result)

            if line >= 0:
                raise RuntimeError('result is unexpected: line %d: %s<=>%s' %           \
                        (line, results[line], expects[line]))
            else:
                raise RuntimeError('result is unexpected')


    def __read_expect(self, file):

        matched = False
        expect_results = []

        with open(file, "r") as file:
            while True:
                s = file.readline()
                if s == "":
                    break

                if re.match(r"\s*/\*\s*EXPECT", s):
                    matched = True
                    continue

                if matched:
                    if re.match(r"\s*\*/", s):
                        break

                    expect_results.append(s)

        assert matched
        return "".join(expect_results);



