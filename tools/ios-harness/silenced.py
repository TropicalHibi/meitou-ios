"""Compares docs/ios-silenced-warnings.md with every warning the repo silences, upstream's too. Exit code 1: one is missing from the page, or listed there
but no longer silenced. Reads files only; run.sh silenced runs it."""
import re
import subprocess
import sys
import xml.etree.ElementTree as ElementTree
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PAGE = "docs/ios-silenced-warnings.md"
FILE_TYPES = {".cs", ".csproj", ".props", ".targets", ".sh", ".ps1", ".yml", ".yaml", ".editorconfig", ".globalconfig", ".rsp"}
CODE = r"[A-Z]+\d+"

# Settings that hide warnings or errors without naming a code; the page gives the setting as the warning.
SETTINGS = {
    "TreatWarningsAsErrors": "false",
    "ValidateExecutableReferencesMatchSelfContained": "false",
    "SuppressTrimAnalysisWarnings": "true",
    "TrimmerSingleWarn": "true",
}


def codes_in(text):
    """The warnings that one file of code or build settings silences."""
    text = re.sub(r"<!--.*?-->", "", text, flags=re.S)
    found = set()
    for line in re.findall(r"^\s*#pragma warning disable([^\n]*)", text, flags=re.M):
        found.update(re.findall(CODE, line.split("//")[0]) or ["all"])
    found.update(re.findall(r'SuppressMessage(?:Attribute)?\(\s*"[^"]*",\s*"(' + CODE + ")", text))
    for value in re.findall(r"<(?:NoWarn|WarningsNotAsErrors|MSBuildWarningsAsMessages)\b[^>]*>([^<]*)<", text):
        # A Replace takes a code out again.
        if ".Replace(" not in value: found.update(re.findall(CODE, value))
    for value in re.findall(r"-(?:p:|-property:)?(?:NoWarn|nowarn|noWarn)[=:]([^\s]+)", text):
        found.update(re.findall(CODE, value))
    found.update(re.findall(r"dotnet_diagnostic\.(" + CODE + r")\.severity\s*=\s*(?:none|silent)", text))
    for name, value in SETTINGS.items():
        if re.search(name + r"\s*(?:=|>|\b[^>\n]*>)\s*" + value, text): found.add(name)

    return found


def short_name(target):
    """Class, or Class.Method, of a trimming entry's target, without namespace, parameters and generic marks."""
    kind, name = target.split(":", 1)
    parts = re.sub(r"`+\d+", "", name.split("(")[0]).split(".")
    return ".".join(parts[-2:] if kind == "M" else parts[-1:])


def trimming_entries(path):
    """(place, code) of each entry in a file of trimming entries; the place of an entry for a whole package is the package's assembly."""
    found, targets = set(), {}
    for assembly in ElementTree.parse(path).getroot().iter("assembly"):
        for entry in assembly.iter("attribute"):
            code = entry.findall("argument")[1].text
            target = entry.find("property[@name='Target']")
            full = assembly.get("fullname") if target is None else target.text
            place = full if target is None else short_name(full)
            if targets.setdefault(place, full) != full: sys.exit(f"Two entries are both called {place}: {targets[place]} and {full}.")

            found.add((place, code))

    return found


def silenced():
    """(place, code) of everything silenced in the repo's files."""
    names = subprocess.run(["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard"], cwd=ROOT, check=True, capture_output=True, text=True)
    found = set()
    for name in filter(None, names.stdout.split("\0")):
        path = ROOT / name
        if not path.is_file(): continue

        if path.suffix == ".xml" and b"UnconditionalSuppressMessageAttribute" in path.read_bytes(): found |= trimming_entries(path)
        elif path.suffix in FILE_TYPES or path.name in FILE_TYPES:
            found |= {(name, code) for code in codes_in(path.read_text(encoding="utf-8-sig", errors="replace"))}

    return found


def listed():
    """(place, code) of the page's tables that start with the columns Where and Warning."""
    found, reading = set(), False
    for line in (ROOT / PAGE).read_text(encoding="utf-8").splitlines():
        cells = [cell.strip() for cell in line.strip("|").split("|")]
        if not line.startswith("|"): reading = False
        elif cells[:2] == ["Where", "Warning"]: reading = True
        elif reading:
            places, codes = (re.findall(r"`([^`]+)`", cell) for cell in cells[:2])
            found |= {(place, code) for place in places for code in codes}

    return found


in_repo, on_page = silenced(), listed()
if not in_repo: sys.exit("Found no silenced warning at all: the search is broken.")

for place, code in sorted(in_repo - on_page): print(f"Not in {PAGE}: {code} in {place}")
for place, code in sorted(on_page - in_repo): print(f"In {PAGE}, but not silenced: {code} in {place}")
if in_repo != on_page: sys.exit(1)

print(f"{PAGE} lists all {len(in_repo)} silenced warnings.")
