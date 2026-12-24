"""Fails when something from the owner's Mac slipped into git: a private path, or a file of an asset pack.

An Android build writes the path of the signing key into the project settings and takes it out again.
If the Editor dies in between, the path stays, and it holds the name of the Mac account.
Only file names are printed, because the logs of this repository are public.
"""

import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
UNITY = "unity/HaltNine/"
SETTINGS = "unity/HaltNine/ProjectSettings/ProjectSettings.asset"

# A pack from the store unpacks into a folder of its own, or adds a package that nobody else can load.
# Both would be somebody else's work in a public repository, so anything new has to be named here first.
OUR_FOLDERS = {"Game", "Lab", "Settings"}
OUR_PACKAGES = re.compile(r"com\.(unity|haltnine)\.[a-z0-9.-]+")

KEYSTORE = re.compile(rb"^[ \t]*AndroidKeystoreName:[ \t]*(\S.*)$", re.MULTILINE)
HOME = re.compile(rb"/Users/([A-Za-z0-9][A-Za-z0-9._-]*)")

# Words that stand for an account in docs, and the folder that every Mac has.
NOT_AN_ACCOUNT = {b"shared", b"name", b"username", b"user", b"you"}


def is_foreign(name: str) -> bool:
    if name.startswith(UNITY + "Assets/"):
        folder = name[len(UNITY + "Assets/"):].split("/")[0]
        return folder.removesuffix(".meta") not in OUR_FOLDERS

    # Unity loads every folder in here as a package, also when the manifest does not name it.
    if name.startswith(UNITY + "Packages/") and name.count("/") > UNITY.count("/") + 1:
        return not name.startswith(UNITY + "Packages/com.haltnine.")

    return False


def foreign_packages() -> list:
    manifest = json.loads((ROOT / UNITY / "Packages/manifest.json").read_text("utf-8"))
    listed = [*manifest["dependencies"], *(registry["name"] for registry in manifest.get("scopedRegistries", []))]
    return [name for name in listed if not OUR_PACKAGES.fullmatch(name)]


def has_home_path(data: bytes) -> bool:
    return any(account.lower() not in NOT_AN_ACCOUNT for account in HOME.findall(data))


def main() -> int:
    listed = subprocess.run(["git", "ls-files", "-z"], cwd=ROOT, check=True, capture_output=True).stdout
    problems = []
    for name in listed.decode("utf-8").split("\0"):
        path = ROOT / name
        if is_foreign(name):
            problems.append(f"{name}: not one of our folders. Asset packs must stay out of git")

        if name and path.is_file() and has_home_path(path.read_bytes()):
            problems.append(f"{name}: holds the path of somebody's home folder")

    problems += [f"{name}: this package is not one of ours or Unity's" for name in foreign_packages()]
    if KEYSTORE.search((ROOT / SETTINGS).read_bytes()):
        problems.append(f"{SETTINGS}: AndroidKeystoreName is not empty")

    for problem in problems:
        print(problem, file=sys.stderr)
    print(f"{len(problems)} private things found.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
