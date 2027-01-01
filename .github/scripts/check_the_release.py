"""Check the release of each version line before publish.yml sends any package to the shared feed.

Usage:
  python3 check_the_release.py <folder of every package, packed> <release folder to create>

Each version line in src/Directory.Build.props releases its packages together. A line whose packages are all tagged at
that version is left out. A line tagged only in part is refused.

Every package must match its line's version and have release notes, with no Unreleased sections left. Dependencies on
packages granting access to their internals must use exact versions. Directory.Build.targets relies on undocumented NuGet
behavior for those brackets, so check the packed dependencies here.

Each package keeps its own GitHub release and tag. If every package is tagged at its line's version, exit 3 (nothing to
release). Any other refusal is an error. Neither case creates a release folder.

The release folder gets
- packages/: the packages to publish, as the shared feed takes them;
- symbols-and-notes/: their symbol packages; notes/<package>.md, the release notes of each; and release.json, which gives
  for each package the tag, title, files and notes of its GitHub release, their paths relative to a folder that holds
  both packages/ and symbols-and-notes/ merged, as publish.yml downloads them.
"""
import json
import pathlib
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ElementTree
import zipfile

REPOSITORY = pathlib.Path(__file__).resolve().parents[2]


def local_name(element: ElementTree.Element) -> str:
    return element.tag.rsplit("}", 1)[-1]


class Package:
    """A packed package and its release notes."""

    def __init__(self, file: pathlib.Path) -> None:
        self.file = file
        self.symbols_file = file.with_suffix(".snupkg")
        with zipfile.ZipFile(file) as archive:
            nuspec_name = next(it for it in archive.namelist() if it.endswith(".nuspec") and "/" not in it)
            nuspec = ElementTree.fromstring(archive.read(nuspec_name))
        metadata = next(it for it in nuspec if local_name(it) == "metadata")
        self.id = next(it.text or "" for it in metadata if local_name(it) == "id")
        self.version = next(it.text or "" for it in metadata if local_name(it) == "version")
        self.dependencies = {it.get("id", ""): it.get("version", "") for it in metadata.iter() if local_name(it) == "dependency"}
        self.tag = f"{self.id}/v{self.version}"
        self.line = self.id.removeprefix("Compze.").removeprefix("Internals.").split(".")[0]

    def check_internal_dependencies(self, packages: dict[str, "Package"]) -> None:
        """Every package using this one's internals needs the exact version it was built against."""
        project = ElementTree.parse(REPOSITORY / "src" / self.id / f"{self.id}.csproj")
        grantees = {it.attrib["Include"] for it in project.iter("InternalsVisibleTo")}
        for consumer in grantees & packages.keys():
            dependency = packages[consumer].dependencies.get(self.id)
            if dependency != f"[{self.version}]":
                sys.exit(f"{consumer} uses the internals of {self.id} and must require exactly [{self.version}]. "
                         f"Found {dependency or 'no dependency'}.")

    def release_notes(self) -> str:
        path = pathlib.Path("src") / self.id / "CHANGELOG.md"
        changelog = (REPOSITORY / path).read_text(encoding="utf-8-sig")
        if re.search(r"^##[ \t]+Unreleased[ \t]*$", changelog, re.MULTILINE | re.IGNORECASE):
            sys.exit(f"{path} still has a '## Unreleased' section. Run C-Prepare-Release before releasing.")
        sections = re.findall(rf"^##[ \t]+{re.escape(self.version)}[ \t]*\n(.*?)(?=^##[ \t]|\Z)", changelog, re.MULTILINE | re.DOTALL)
        if len(sections) != 1 or not sections[0].strip():
            sys.exit(f"{path} needs one '## {self.version}' section with release notes.")
        return sections[0].strip()


def released_tags() -> set[str]:
    listing = subprocess.run(["git", "-C", str(REPOSITORY), "ls-remote", "--tags", "origin"], check=True, capture_output=True, text=True).stdout
    return {line.split("\t")[1].removeprefix("refs/tags/").removesuffix("^{}") for line in listing.splitlines()}


def line_versions() -> dict[str, str]:
    props = ElementTree.parse(REPOSITORY / "src" / "Directory.Build.props")
    versions = {}
    for element in props.findall("PropertyGroup[@Label='VersionLines']/*"):
        match = re.fullmatch(r"CompzeInternals(\w+)Version", element.tag)
        if not match or not element.text or match[1] in versions:
            sys.exit(f"Invalid or duplicate version line <{element.tag}> in src/Directory.Build.props.")
        versions[match[1]] = element.text
    return versions


def checked_packages(packed_folder: pathlib.Path) -> list[Package]:
    expected = {it.stem for it in (REPOSITORY / "src").glob("*/*.csproj")}
    packages = [Package(file) for file in sorted(packed_folder.glob("*.nupkg"))]
    packed = {it.id: it for it in packages}
    if len(packages) != len(expected) or packed.keys() != expected:
        sys.exit(f"Expected one package for each csproj in src: {', '.join(sorted(expected))}. "
                 f"Found {len(packages)}: {', '.join(it.id for it in packages)}.")

    versions = line_versions()
    lines = {it.line for it in packages}
    if lines != versions.keys():
        sys.exit(f"Expected version lines {sorted(versions)} from src/Directory.Build.props. Found {sorted(lines)}.")
    mismatches = [f"{it.id} {it.version}, of the {it.line} line at {versions[it.line]}" for it in packages if it.version != versions[it.line]]
    if mismatches:
        sys.exit(f"Each package must match its line's version in src/Directory.Build.props. Different versions: {', '.join(mismatches)}.")

    for package in packages:
        if not package.symbols_file.is_file():
            sys.exit(f"Missing symbol package {package.symbols_file.name}.")
        package.check_internal_dependencies(packed)
    return packages


def packages_to_release(packages: list[Package]) -> list[Package]:
    """The packages of each line that no release has tagged at its version: a line is released whole, or not at all."""
    tags = released_tags()
    to_release = []
    for line in sorted({it.line for it in packages}):
        of_the_line = [it for it in packages if it.line == line]
        existing = [it.tag for it in of_the_line if it.tag in tags]
        if len(existing) == len(of_the_line):
            print(f"The {line} line's {len(of_the_line)} packages at {of_the_line[0].version} are already tagged: left out.")
            continue
        if existing:
            missing = [it.tag for it in of_the_line if it.tag not in tags]
            sys.exit(f"Only some of the {line} line's release tags exist. All its packages must be released together.\n"
                     f"Existing tags: {', '.join(existing)}\nMissing tags: {', '.join(missing)}")
        to_release += of_the_line
    if not to_release:
        print("Every package is already tagged at its line's version. Nothing to release.")
        sys.exit(3)
    # todo: Refuse a line that calls something new in a line left out above. Its packages are compiled against the other line's
    #   source here, but require the version released earlier, which lacks the new member: a consumer gets a
    #   MissingMethodException or a TypeLoadException. A Sql release that needs a new member of Logging is an example.
    return to_release


def create_the_release(packages: list[Package], release_notes: dict[str, str], release_folder: pathlib.Path) -> None:
    packages_folder = release_folder / "packages"
    symbols_and_notes_folder = release_folder / "symbols-and-notes"
    (symbols_and_notes_folder / "notes").mkdir(parents=True)
    packages_folder.mkdir()
    github_releases = []
    for package in packages:
        shutil.copy2(package.file, packages_folder)
        shutil.copy2(package.symbols_file, symbols_and_notes_folder)
        notes = f"notes/{package.id}.md"
        (symbols_and_notes_folder / notes).write_text(f"{release_notes[package.id]}\n", encoding="utf-8")
        github_releases.append({
            "tag": package.tag,
            "title": f"{package.id} {package.version}",
            "prerelease": "-" in package.version,
            "files": [package.file.name, package.symbols_file.name],
            "notes": notes,
        })
    (symbols_and_notes_folder / "release.json").write_text(json.dumps(github_releases, indent=2) + "\n", encoding="utf-8")


def check_and_create_the_release(packed_folder: pathlib.Path, release_folder: pathlib.Path) -> None:
    packages = packages_to_release(checked_packages(packed_folder))
    notes = {it.id: it.release_notes() for it in packages}
    create_the_release(packages, notes, release_folder)
    for package in packages:
        print(f"{package.id} {package.version}: ready to publish")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    check_and_create_the_release(pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]))
