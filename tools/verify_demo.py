"""Check that local links in project documentation resolve in a clean checkout."""
from pathlib import Path
import re
import subprocess
from urllib.parse import urlsplit, unquote

root = Path(__file__).resolve().parents[1]
tracked = subprocess.check_output(["git", "ls-files", "-z"], cwd=root).decode().strip("\0").split("\0")
files = {root / name for name in tracked}
directories = {parent for f in files for parent in f.parents if parent.is_relative_to(root)}
errors = []
count = 0
for page in sorted(files):
    if page.suffix != ".md":
        continue
    for i, line in enumerate(page.read_text(encoding="utf-8-sig").splitlines(), 1):
        for href in re.findall(r"\]\(([^)\s]+)\)", line):
            parts = urlsplit(href)
            if parts.scheme or parts.netloc or not parts.path:
                continue
            path = (page.parent / unquote(parts.path)).resolve()
            count += 1
            if (path not in files and path not in directories) or not path.exists():
                errors.append(f"{page.relative_to(root)}:{i} -> {href}")
if errors:
    raise SystemExit("\n".join(errors))
print(f"Verified {count} local links in project documentation.")
