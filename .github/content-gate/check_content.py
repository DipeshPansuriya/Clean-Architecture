#!/usr/bin/env python3
"""
Content gate checker (row 3809). Scans a repo for blocked paths, words, and patterns.

Usage:
    check_content.py <path>           Scan local clone
    check_content.py OWNER/REPO       Scan via gh api (default branch)

Exit 0 = clean, 1 = findings found.
"""

import os
import re
import subprocess
import sys
import tempfile
from pathlib import Path


# Parse blocklist
def load_blocklist():
    """Load patterns from content-blocklist.txt."""
    script_dir = Path(__file__).parent
    blocklist_file = script_dir / "content-blocklist.txt"

    if not blocklist_file.exists():
        print(f"ERROR: Blocklist not found: {blocklist_file}", file=sys.stderr)
        sys.exit(2)

    paths = []
    words = []
    regexes = []

    with open(blocklist_file, "r") as f:
        for line in f:
            line = line.strip()
            if not line or line.startswith("#"):
                continue

            if line.startswith("path:"):
                paths.append(re.compile(line[5:], re.IGNORECASE))
            elif line.startswith("word:"):
                words.append(line[5:].lower())
            elif line.startswith("regex:"):
                try:
                    regexes.append(re.compile(line[6:], re.IGNORECASE))
                except re.error as e:
                    print(f"WARNING: Invalid regex '{line[6:]}': {e}", file=sys.stderr)

    return paths, words, regexes


# Check blocked paths
def check_paths(file_list, path_patterns):
    """Return list of (path, reason) for blocked paths."""
    findings = []
    for path in file_list:
        for pattern in path_patterns:
            if pattern.search(path):
                findings.append((path, f"blocked path pattern: {pattern.pattern}"))
                break
    return findings


# Check blocked words in content
def check_content(file_path, words, regexes, allowlist_patterns):
    """Scan file for blocked words and patterns. Return list of (line_num, text, reason)."""
    findings = []

    try:
        with open(file_path, "r", encoding="utf-8", errors="ignore") as f:
            for line_num, line in enumerate(f, 1):
                line_lower = line.lower()

                # Check blocked words
                for word in words:
                    # Skip if this line matches an allowlist pattern
                    if any(p.search(line) for p in allowlist_patterns):
                        continue

                    # Simple word match (case-insensitive)
                    if word in line_lower:
                        # Skip if part of a longer word
                        pattern = r"\b" + re.escape(word) + r"\b"
                        if re.search(pattern, line_lower):
                            findings.append(
                                (line_num, line.strip(), f"blocked word: {word}")
                            )
                            break

                # Check regex patterns
                for pattern in regexes:
                    if any(p.search(line) for p in allowlist_patterns):
                        continue
                    match = pattern.search(line)
                    if match:
                        findings.append(
                            (
                                line_num,
                                line.strip(),
                                f"blocked pattern: {pattern.pattern}",
                            )
                        )
                        break
    except (OSError, UnicodeDecodeError) as e:
        print(f"WARNING: Could not read {file_path}: {e}", file=sys.stderr)

    return findings


# Load allow file if exists
def load_allowlist(repo_path):
    """Load .content-gate-allow from repo root if it exists."""
    allow_file = repo_path / ".content-gate-allow"
    patterns = []

    if allow_file.exists():
        with open(allow_file, "r") as f:
            for line in f:
                line = line.strip()
                if line and not line.startswith("#"):
                    patterns.append(re.compile(line, re.IGNORECASE))

    return patterns


# Scan local clone
def scan_local(path):
    """Scan local repository."""
    repo_path = Path(path).resolve()

    if not (repo_path / ".git").exists():
        print(f"ERROR: Not a git repository: {path}", file=sys.stderr)
        sys.exit(2)

    # Get tracked files
    try:
        result = subprocess.run(
            ["git", "ls-files"],
            cwd=repo_path,
            capture_output=True,
            text=True,
            check=True,
        )
        file_list = result.stdout.strip().split("\n") if result.stdout.strip() else []
    except subprocess.CalledProcessError as e:
        print(f"ERROR: git ls-files failed: {e}", file=sys.stderr)
        sys.exit(2)

    # Load patterns and allowlist
    path_patterns, words, regexes = load_blocklist()
    allow_patterns = load_allowlist(repo_path)

    # Check paths
    all_findings = check_paths(file_list, path_patterns)

    # Check markdown files and specific docs
    doc_patterns = ["*.md", ".github/*.md", "SECURITY.md", "CONTRIBUTING.md"]
    doc_files = []
    for pattern in doc_patterns:
        if "*" in pattern:
            doc_files.extend(repo_path.glob(pattern))
        else:
            p = repo_path / pattern
            if p.exists():
                doc_files.append(p)

    for doc_file in doc_files:
        rel_path = doc_file.relative_to(repo_path)
        if str(rel_path) in allow_patterns:
            continue

        findings = check_content(str(doc_file), words, regexes, allow_patterns)
        for line_num, line_text, reason in findings:
            all_findings.append(
                (f"{rel_path}:{line_num}", f"{reason} | {line_text[:80]}")
            )

    return all_findings


# Scan via GitHub API
def scan_remote(owner_repo):
    """Scan repository via gh api."""
    # Create temp directory
    with tempfile.TemporaryDirectory() as tmpdir:
        tmp_path = Path(tmpdir)

        # Clone the repo shallowly
        try:
            subprocess.run(
                [
                    "gh",
                    "repo",
                    "clone",
                    owner_repo,
                    str(tmp_path / "repo"),
                    "--",
                    "--depth=1",
                ],
                capture_output=True,
                check=True,
                text=True,
            )
        except subprocess.CalledProcessError as e:
            print(f"ERROR: Failed to clone {owner_repo}: {e.stderr}", file=sys.stderr)
            sys.exit(2)

        repo_path = tmp_path / "repo"

        # Now scan locally
        return scan_local(str(repo_path))


# Main
def main():
    if len(sys.argv) != 2:
        print(f"Usage: {sys.argv[0]} <path|OWNER/REPO>", file=sys.stderr)
        sys.exit(2)

    target = sys.argv[1]

    # Determine if local path or remote repo
    # Remote repos: OWNER/REPO format (e.g., dipeshpansuriya/Copy-Project)
    if "/" in target:
        # Check if it looks like OWNER/REPO (not a local path)
        if not os.path.exists(target) and re.match(
            r"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$", target
        ):
            findings = scan_remote(target)
            repo_name = target
        else:
            findings = scan_local(target)
            repo_name = os.path.basename(os.path.abspath(target))
    else:
        findings = scan_local(target)
        repo_name = os.path.basename(os.path.abspath(target))

    # Output results
    if findings:
        print(f"\n=== {repo_name}: {len(findings)} finding(s) ===\n")
        for location, reason in sorted(findings):
            print(f"{location}: {reason}")
        sys.exit(1)
    else:
        print(f"✓ {repo_name}: clean")
        sys.exit(0)


if __name__ == "__main__":
    main()
