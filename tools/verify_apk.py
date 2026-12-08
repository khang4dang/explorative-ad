"""Check a local Explorative AD APK before installation. Requires Android SDK aapt."""
import argparse
import os
import re
import shutil
import subprocess
from pathlib import Path

PACKAGE = "com.DefaultCompany.Experiment3_ExplorativeAD_Quest"
APK_NAME = "Experiment3_ExplorativeAD_Quest.apk"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    args = parser.parse_args()
    if args.apk.name != APK_NAME:
        parser.exit(1, f"Expected the Explorative AD build filename {APK_NAME}\n")
    if not args.apk.is_file():
        parser.exit(1, "APK file missing.\n")
    aapt = os.environ.get("AAPT") or shutil.which("aapt")
    if not aapt:
        parser.exit(1, "Set AAPT to the aapt executable in Android SDK Build Tools.\n")
    try:
        result = subprocess.run(
            [aapt, "dump", "badging", str(args.apk.resolve())],
            capture_output=True, text=True, check=True,
        )
    except (OSError, subprocess.CalledProcessError):
        parser.exit(1, "Android SDK aapt could not read this APK.\n")
    manifest = re.search(r"^package: name='([^']+)'", result.stdout, re.MULTILINE)
    if not manifest:
        parser.exit(1, "Android manifest package name unavailable.\n")
    if manifest[1] != PACKAGE:
        parser.exit(1, f"Package mismatch: expected {PACKAGE}, found {manifest[1]}.\n")
    print(f"Verified {APK_NAME} declares {PACKAGE}.")


if __name__ == "__main__":
    main()
