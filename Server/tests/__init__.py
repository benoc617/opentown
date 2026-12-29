"""Every test has a deadline: a hung one prints where it is and ends the run."""
import faulthandler
import os
import sys
import unittest

DEADLINE = float(os.environ.get("TEST_DEADLINE") or 60)
_run = unittest.TestCase.run


def _watched(self, result=None):
    # Round the whole test, so that no class can override it away and tearDown is covered too.
    faulthandler.dump_traceback_later(DEADLINE, exit=True, file=sys.__stderr__)
    try:
        return _run(self, result)
    finally:
        faulthandler.cancel_dump_traceback_later()


unittest.TestCase.run = _watched
