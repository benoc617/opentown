"""Every test in a process of its own, several at once: python3 -m tests.run [-j N] (or TEST_JOBS=N)."""
import argparse
import concurrent.futures
import os
import re
import subprocess
import sys
import time
import unittest

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
# Longer than a test's own watchdog: this is for a hang it can't see, as in setUpClass.
LIMIT = 90


def ids(suite):
    for test in suite:
        yield from ids(test) if isinstance(test, unittest.TestSuite) else [test.id()]


def run(name):
    """(name, passed, skipped, output)"""
    try:
        done = subprocess.run([sys.executable, "-m", "unittest", name], cwd=ROOT, capture_output=True, text=True,
                              errors="replace", timeout=LIMIT)
    except subprocess.TimeoutExpired as hung:
        return name, False, False, f"no result after {LIMIT} s\n{(hung.stderr or b'').decode(errors='replace')}"
    skipped = bool(re.search(r"^OK \(skipped=", done.stderr, re.MULTILINE))
    return name, done.returncode == 0, skipped, f"{done.stdout}{done.stderr}exit code {done.returncode}"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("-j", "--jobs", type=int, default=int(os.environ.get("TEST_JOBS") or min(os.cpu_count() or 1, 8)))
    jobs = parser.parse_args().jobs
    os.chdir(ROOT)
    if jobs <= 1:
        unittest.main(module=None, argv=["unittest", "discover", "-s", "tests", "-t", "."])
    began = time.monotonic()
    loader = unittest.TestLoader()
    names = list(ids(loader.discover("tests", top_level_dir=".")))
    if loader.errors or not names:
        sys.exit("\n".join(loader.errors) or "no tests found")
    failed, skipped = [], 0
    with concurrent.futures.ThreadPoolExecutor(jobs) as pool:
        for done in concurrent.futures.as_completed([pool.submit(run, name) for name in names]):
            name, passed, skip, output = done.result()
            skipped += skip
            if not passed:
                failed.append(name)
                print(f"{'=' * 70}\nFAILED: {name}\n{output}\n", flush=True)
    print(f"{'FAILED' if failed else 'OK'}: {len(names)} tests, {len(failed)} failed, {skipped} skipped, "
          f"{jobs} at once, {time.monotonic() - began:.1f} s")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
