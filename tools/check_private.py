"""Fails when something from the owner's Mac slipped into git: a private path, or a file of an asset pack.

An Android build writes the path of the signing key into the project settings and takes it out again.
If the Editor dies in between, the path stays, and it holds the name of the Mac account.
Only file names are printed, because the logs of this repository are public.
"""

import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PACKS = "unity/HaltNine/Assets/Packs"
SETTINGS = "unity/HaltNine/ProjectSettings/ProjectSettings.asset"
KEYSTORE = re.compile(rb"^[ \t]*AndroidKeystoreName:[ \t]*(\S.*)$", re.MULTILINE)
HOME = re.compile(rb"/Users/([A-Za-z0-9][A-Za-z0-9._-]*)")

# Words that stand for an account in docs, and the folder that every Mac has.
NOT_AN_ACCOUNT = {b"shared", b"name", b"username", b"user", b"you"}


def has_home_path(data: bytes) -> bool:
    return any(account.lower() not in NOT_AN_ACCOUNT for account in HOME.findall(data))


def main() -> int:
    listed = subprocess.run(["git", "ls-files", "-z"], cwd=ROOT, check=True, capture_output=True).stdout
    problems = []
    for name in listed.decode("utf-8").split("\0"):
        path = ROOT / name
        if name.startswith(PACKS):
            problems.append(f"{name}: belongs to an asset pack, and its licence does not allow giving it away")

        if name and path.is_file() and has_home_path(path.read_bytes()):
            problems.append(f"{name}: holds the path of somebody's home folder")

    if KEYSTORE.search((ROOT / SETTINGS).read_bytes()):
        problems.append(f"{SETTINGS}: AndroidKeystoreName is not empty")

    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{len(problems)} private things found.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
