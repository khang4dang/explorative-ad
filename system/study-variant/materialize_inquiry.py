"""Assemble the second archived interactive configuration in a new local directory."""
import argparse
import shutil
import tempfile
from pathlib import Path

VARIANT = Path(__file__).resolve().parent
BASE = VARIANT.parent
EXPLORATIVE_ONLY = (
    "Assets/Scenes/Experiment 3_Explorative AD_Quest.unity",
    "Assets/Scripts/ProfileManager.cs",
)


def materialize(destination):
    destination = destination.expanduser().resolve()
    if destination.exists() or BASE in destination.parents:
        raise ValueError("Choose a new directory outside the source project.")
    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=destination.parent) as temporary:
        project = Path(temporary) / "project"
        for directory in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(BASE / directory, project / directory)
        for archived_path in EXPLORATIVE_ONLY:
            for suffix in ("", ".meta"):
                (project / (archived_path + suffix)).unlink()
        shutil.copytree(VARIANT / "overrides", project, dirs_exist_ok=True)
        project.rename(destination)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    try:
        materialize(args.destination)
    except (ValueError, OSError) as error:
        parser.exit(1, f"{error}\n")
