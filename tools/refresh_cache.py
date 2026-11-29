#!/usr/bin/env python3
"""Generate a compact .cache/codebase_index.md map with Shared Helpers & Duplicate Radar."""

from __future__ import annotations

import argparse
import collections
import fnmatch
import os
import re
import sys

SOURCE_EXTS = {
    ".py", ".ts", ".tsx", ".js", ".jsx", ".lua", ".rs", ".go",
    ".cs", ".ps1", ".c", ".cpp", ".cc", ".h", ".hpp",
}

SKIP_DIRS = {
    ".git", ".hg", ".svn", ".cache", "node_modules", "target", "dist", "build",
    "out", ".next", ".venv", "venv", "__pycache__", "vendor", "third_party",
}

HELPER_PATH_HINT = re.compile(r"(?:^|/)(?:utils?|helpers?|shared|common|lib|core\w*|config\w*)(?:/|_|\.)", re.I)

LIFECYCLE_EXPORTS = {
    "init", "setup", "reset", "clear", "clearcache", "create", "destroy",
    "show", "hide", "toggle", "isvalid", "isalive", "isshowing", "update",
    "tick", "sync", "render", "draw", "ensureui", "main", "new", "dispose",
    "start", "clone",
}

CS_TYPE_RE = re.compile(
    r"^\s*(?:(?:public|internal|private|protected)\s+)?(?:(?:static|sealed|abstract|partial)\s+)*(?:class|struct|enum|interface)\s+([A-Za-z_]\w*)\b"
)
CS_METHOD_RE = re.compile(
    r"^\s*(?:public|internal|private|protected)\s+(?:(?:static|override|virtual|sealed|new|async|readonly)\s+)*(?:[\w<>\[\],.?]+\s+)+([A-Za-z_]\w*)\s*\("
)
CS_SKIP_NAMES = {
    "if", "for", "foreach", "while", "switch", "catch", "lock",
    "using", "delegate", "return", "throw", "sizeof", "typeof", "new",
}

PS_SYM_RE = re.compile(r"^\s*function\s+([A-Za-z_][\w-]*)\b")
PY_SYM_RE = re.compile(r"^(?:async\s+)?(?:def|class)\s+([A-Za-z_]\w*)\s*[:(]")


def load_ignore_globs(root: str) -> list[str]:
    p = os.path.join(root, ".ignore")
    if not os.path.isfile(p):
        return []
    globs: list[str] = []
    with open(p, "r", encoding="utf-8", errors="replace") as f:
        for line in f:
            s = line.strip().rstrip("/")
            if s and not s.startswith("#"):
                globs.append(s)
    return globs


def is_excluded(rel: str, globs: list[str]) -> bool:
    for g in globs:
        if fnmatch.fnmatch(rel, g) or fnmatch.fnmatch(os.path.basename(rel), g) or rel.startswith(g + "/"):
            return True
    return False


def extract_module_info(path: str, ext: str) -> tuple[int, list[tuple[str, int]]]:
    try:
        with open(path, "r", encoding="utf-8", errors="replace") as f:
            lines = f.read().splitlines()
    except OSError:
        return 0, []

    syms: list[tuple[str, int]] = []
    seen: set[str] = set()

    for ln, raw in enumerate(lines, 1):
        s = raw.strip()
        if not s or s.startswith(("--", "//", "#", "/*", "[")):
            continue

        name: str | None = None
        if ext == ".cs":
            if " extern " in s:
                continue
            m_type = CS_TYPE_RE.match(raw)
            if m_type:
                name = m_type.group(1)
            else:
                m_meth = CS_METHOD_RE.match(raw)
                if m_meth and m_meth.group(1) not in CS_SKIP_NAMES and not s.endswith(";"):
                    name = m_meth.group(1)
        elif ext == ".ps1":
            m = PS_SYM_RE.match(raw)
            if m:
                name = m.group(1)
        elif ext == ".py":
            m = PY_SYM_RE.match(raw)
            if m and not m.group(1).startswith("_"):
                name = m.group(1)

        if name and name not in seen:
            seen.add(name)
            syms.append((name, ln))

    return len(lines), syms


def render_markdown(modules: list[tuple[str, int, list[tuple[str, int]]]], max_per_mod: int, max_dups: int) -> str:
    total_loc = sum(loc for _, loc, _ in modules)
    lines = [
        "# Codebase Index",
        f"Auto-generated map of `{len(modules)}` source files ({total_loc:,} LOC). Read target `sym:Line` slices instead of whole files; reuse **Shared Helpers** before adding new utilities.",
        "",
        "## 1. Shared Helpers & Canonical Utilities",
    ]

    helpers = [m for m in modules if HELPER_PATH_HINT.search(m[0]) and m[2]]
    if not helpers:
        lines.append("- *(none matched helper/core/config paths)*")
    else:
        for rel, loc, syms in helpers:
            fmt = ", ".join(f"`{s}:{ln}`" for s, ln in syms[:max_per_mod])
            if len(syms) > max_per_mod:
                fmt += f" *(+{len(syms) - max_per_mod})*"
            lines.append(f"- `{rel}` ({loc}L): {fmt}")

    bare_map: dict[str, list[tuple[str, int]]] = collections.defaultdict(list)
    for rel, _, syms in modules:
        for sym, ln in syms:
            bare = sym.split(".")[-1].split(":")[-1]
            if len(bare) >= 4 and bare.lower() not in LIFECYCLE_EXPORTS:
                bare_map[bare].append((rel, ln))

    dups = [(len({r for r, _ in locs}), sym, locs) for sym, locs in bare_map.items() if len({r for r, _ in locs}) >= 2]
    dups.sort(key=lambda x: (-x[0], x[1].lower()))

    lines.append("")
    lines.append("## 2. Duplicate Symbol Radar (Consolidation Candidates)")
    if not dups:
        lines.append("- *(no non-lifecycle cross-module symbol duplicates detected)*")
    else:
        for cnt, sym, locs in dups[:max_dups]:
            loc_str = ", ".join(f"`{r}:{ln}`" for r, ln in locs[:4])
            if len(locs) > 4:
                loc_str += f" (+{len(locs) - 4})"
            lines.append(f"- `{sym}` ({cnt}x): {loc_str}")

    lines.append("")
    lines.append("## 3. Module Map")
    for rel, loc, syms in modules:
        if syms:
            fmt = ", ".join(f"`{s}:{ln}`" for s, ln in syms[:max_per_mod])
            if len(syms) > max_per_mod:
                fmt += f" *(+{len(syms) - max_per_mod})*"
            lines.append(f"- `{rel}` ({loc}L): {fmt}")
        else:
            lines.append(f"- `{rel}` ({loc}L)")

    return "\n".join(lines) + "\n"


def collect_modules(root: str, ignores: list[str]) -> list[tuple[str, int, list[tuple[str, int]]]]:
    modules: list[tuple[str, int, list[tuple[str, int]]]] = []
    seen_paths: set[str] = set()

    # Top-level PowerShell build/test scripts
    for fn in sorted(os.listdir(root)):
        fp = os.path.join(root, fn)
        if os.path.isfile(fp) and os.path.splitext(fn)[1].lower() == ".ps1":
            rel = fn
            if not is_excluded(rel, ignores):
                seen_paths.add(fp)
                loc, syms = extract_module_info(fp, ".ps1")
                modules.append((rel, loc, syms))

    # Source tree under src/
    src_dir = os.path.join(root, "src")
    if os.path.isdir(src_dir):
        for cur_dir, dirnames, filenames in os.walk(src_dir):
            dirnames[:] = sorted(d for d in dirnames if d not in SKIP_DIRS and not d.startswith("."))
            for fn in sorted(filenames):
                ext = os.path.splitext(fn)[1].lower()
                if ext not in SOURCE_EXTS:
                    continue
                fp = os.path.join(cur_dir, fn)
                if fp in seen_paths:
                    continue
                rel = os.path.relpath(fp, root).replace("\\", "/")
                if is_excluded(rel, ignores):
                    continue
                seen_paths.add(fp)
                loc, syms = extract_module_info(fp, ext)
                modules.append((rel, loc, syms))

    modules.sort(key=lambda m: m[0])
    return modules


def main() -> int:
    default_root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    ap = argparse.ArgumentParser(description="Generate a compact .cache/codebase_index.md.")
    ap.add_argument("--root", default=default_root, help="Repository root")
    ap.add_argument("--out", default="", help="Output markdown path (default <root>/.cache/codebase_index.md)")
    ap.add_argument("--max-bytes", type=int, default=8000, help="Target byte cap (auto-compacts export count)")
    args = ap.parse_args()

    root = os.path.abspath(args.root)
    if not os.path.isdir(root):
        print(f"Error: root not found: {root}", file=sys.stderr)
        return 1

    out_path = os.path.abspath(args.out) if args.out else os.path.join(root, ".cache", "codebase_index.md")
    ignores = load_ignore_globs(root)
    modules = collect_modules(root, ignores)

    md = ""
    for cap_syms, cap_dups in ((20, 15), (12, 12), (8, 10), (5, 8), (3, 6)):
        md = render_markdown(modules, cap_syms, cap_dups)
        if len(md.encode("utf-8")) <= args.max_bytes:
            break

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, "wb") as f:
        f.write(md.encode("utf-8"))

    b = os.path.getsize(out_path)
    print(f"Wrote {out_path} ({b} bytes / ~{(b + 3) // 4} tok, {len(modules)} modules)")
    if b > args.max_bytes:
        print(f"Warning: {b} bytes exceeds --max-bytes={args.max_bytes}.", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
