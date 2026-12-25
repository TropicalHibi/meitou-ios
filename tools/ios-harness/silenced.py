"""Compares docs/ios-silenced-warnings.md with the warnings that the repo's files silence, upstream's too, and how often each file does. Exit code 1: one
is missing from the page, listed there but no longer silenced, or silenced another number of times. Knows the ways named below; run.sh silenced runs it."""
import re
import subprocess
import sys
import xml.etree.ElementTree as ElementTree
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PAGE = "docs/ios-silenced-warnings.md"
FILE_TYPES = {".cs", ".csproj", ".props", ".targets", ".sh", ".ps1", ".yml", ".yaml", ".editorconfig", ".globalconfig", ".rsp"}
CODE = r"[A-Z]+\d+"

# Settings and options that take a list of codes.
LISTS = "NoWarn|WarningsNotAsErrors|MSBuildWarningsAsMessages|MSBuildWarningsNotAsErrors|warnaserror-"

# Settings that hide warnings or errors without naming a code, and the value that does; the page gives the setting as the warning.
SETTINGS = {
    "TreatWarningsAsErrors": "false",
    "MSBuildTreatWarningsAsErrors": "false",
    "CodeAnalysisTreatWarningsAsErrors": "false",
    "ILLinkTreatWarningsAsErrors": "false",
    "ValidateExecutableReferencesMatchSelfContained": "false",
    "SuppressTrimAnalysisWarnings": "true",
    "SuppressAotAnalysisWarnings": "true",
    "TrimmerSingleWarn": "true",
    "EnableTrimAnalyzer": "false",
    "EnableAotAnalyzer": "false",
    "EnableSingleFileAnalyzer": "false",
    "EnableNETAnalyzers": "false",
    "RunAnalyzers": "false",
    "RunAnalyzersDuringBuild": "false",
    "EnforceCodeStyleInBuild": "false",
    "AnalysisLevel": "none",
    "AnalysisMode": "none",
    "WarningLevel": "0",
    "ILLinkWarningLevel": "0",
    "Nullable": "disable",
    "generated_code": "true",
}


def codes_of(value):
    """The codes in a list of them. A number alone is one of the C# compiler's; what a Replace takes out is not in the list."""
    value = re.sub(r"\.Replace\([^)]*\)", "", value)
    return [code if code[0].isalpha() else "CS" + code.zfill(4) for code in re.findall(r"\b(?:[A-Z]+)?\d+\b", value)]


def in_code(text):
    """What a C# file silences."""
    found = []
    for line in re.findall(r"^\s*#pragma warning disable([^\n]*)", text, flags=re.M): found += codes_of(line.split("//")[0]) or ["all"]
    found += ["#nullable disable"] * len(re.findall(r"^\s*#nullable disable", text, flags=re.M))
    for arguments in re.findall(r"SuppressMessage(?:Attribute)?\(([^\n]*)", text):
        code = re.match(r'\s*"[^"]*",\s*"(' + CODE + ")", arguments)
        found.append(code[1] if code else "SuppressMessage")

    return found


def in_settings(text):
    """What a file of build settings, commands or analyzer rules silences."""
    text = re.sub(r"<!--.*?-->", "", text, flags=re.S)
    values = re.findall(rf"<(?:{LISTS})\b[^>]*>([^<]*)<", text, flags=re.I)
    values += re.findall(rf"\b(?:{LISTS})\s*[=:]\s*[\"']([^\"'\n]*)", text, flags=re.I)
    values += re.findall(rf"\b(?:{LISTS})(?:\s*[=:]\s*|[ \t]+)([^\s\"'<>=]+)", text, flags=re.I)
    found = [code for value in values for code in codes_of(value)]
    found += re.findall(r"dotnet_diagnostic\.(" + CODE + r")\.severity\s*=\s*(?:none|silent)", text)
    found += re.findall(r"(dotnet_analyzer_diagnostic(?:\.category-[\w.-]+?)?)\.severity\s*=\s*(?:none|silent)", text)
    for name, value in SETTINGS.items():
        found += [name] * len(re.findall(rf"\b{name}\b(?:\s*=\s*[\"']?|[^>\n]*>\s*){value}\b", text, flags=re.I))

    return found


def short_name(target):
    """Class, or Class.Method, of a trimming entry's target, without namespace, parameters and generic marks."""
    kind, name = target.split(":", 1)
    parts = re.sub(r"`+\d+", "", name.split("(")[0]).split(".")
    return ".".join(parts[-2:] if kind == "M" else parts[-1:])


def trimming_entries(path):
    """How often each (place, code) is in a file of trimming entries; the place of an entry for a whole package is the package's assembly."""
    found, targets = Counter(), {}
    for assembly in ElementTree.parse(path).getroot().iter("assembly"):
        for entry in assembly.iter("attribute"):
            code = entry.findall("argument")[1].text
            target = entry.find("property[@name='Target']")
            full = assembly.get("fullname") if target is None else target.text
            place = full if target is None else short_name(full)
            if targets.setdefault(place, full) != full: sys.exit(f"Two entries are both called {place}: {targets[place]} and {full}.")

            found[place, code] += 1

    return found


def silenced():
    """How often each (place, code) is silenced in the repo's files."""
    names = subprocess.run(["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard"], cwd=ROOT, check=True, capture_output=True, text=True)
    found = Counter()
    for name in filter(None, names.stdout.split("\0")):
        path = ROOT / name
        if not path.is_file(): continue

        if path.suffix == ".xml" and b"UnconditionalSuppressMessageAttribute" in path.read_bytes(): found += trimming_entries(path)
        elif path.suffix in FILE_TYPES or path.name in FILE_TYPES:
            text = path.read_text(encoding="utf-8-sig", errors="replace")
            found.update((name, code) for code in (in_code(text) if path.suffix == ".cs" else in_settings(text)))

    return found


def listed():
    """The same from the page's tables that start with the columns Where and Warning. A number in brackets after a warning: so often in each place."""
    found, reading = Counter(), False
    for line in (ROOT / PAGE).read_text(encoding="utf-8").splitlines():
        cells = [cell.strip() for cell in line.strip("|").split("|")]
        if not line.startswith("|"): reading = False
        elif cells[:2] == ["Where", "Warning"]: reading = True
        elif reading:
            codes = re.findall(r"`([^`]+)`(?: \((\d+)\))?", cells[1])
            for place in re.findall(r"`([^`]+)`", cells[0]):
                for code, times in codes: found[place, code] += int(times or 1)

    return found


in_repo, on_page = silenced(), listed()
if not in_repo: sys.exit("Found no silenced warning at all: the search is broken.")

for place, code in sorted(in_repo.keys() | on_page.keys()):
    here, there = in_repo[place, code], on_page[place, code]
    if here != there: print(f"{code} in {place}: silenced {here} times, {there} in {PAGE}")
if in_repo != on_page: sys.exit(1)

print(f"{PAGE} lists all {in_repo.total()} silenced warnings.")
