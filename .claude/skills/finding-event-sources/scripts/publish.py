#!/usr/bin/env python3
"""Publish the proposed sources of a checked candidates file to docs/event-sources, and rebuild its indexes.

    python publish.py <candidates.json> [--docs <repo>/docs/event-sources]

Each proposed source becomes one JSON record at <topic-id>/<type>/<source>.json. A source already
published, matched by its canonical URL, is updated in place: it keeps when it was first found and
records when it was last checked. Rejected addresses and sources that need a sign-in stay out of docs.
Then README.md in every topic folder and in docs/event-sources itself is written again from the records,
so the indexes always match the files. Only the standard library is used.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from check import check, topic_id  # noqa: E402

TYPE_ORDER = ["rss", "atom", "json-api", "graphql", "csv", "sitemap", "download", "html"]
TYPE_NAMES = {
    "rss": "RSS feeds", "atom": "Atom feeds", "json-api": "JSON APIs", "graphql": "GraphQL APIs",
    "csv": "CSV files", "sitemap": "Sitemaps", "download": "Downloads (iCalendar and other files)", "html": "Web pages",
}


def find_docs() -> Path:
    for folder in [Path.cwd(), *Path.cwd().parents]:
        if (folder / "AGENTS.md").exists() and (folder / "docs").is_dir():
            return folder / "docs" / "event-sources"
    raise SystemExit("publish: run it inside the Fonti repository, or give --docs.")


def cell(text) -> str:
    return str(text if text not in (None, "") else "—").replace("|", "\\|").replace("\n", " ").strip()


def load_records(root: Path) -> list[tuple[Path, dict]]:
    records = []
    for path in sorted(root.glob("*/*/*.json")):
        try:
            records.append((path, json.loads(path.read_text(encoding="utf-8"))))
        except (OSError, ValueError):
            print(f"publish: skipped {path}, which is not valid JSON.", file=sys.stderr)
    return records


def file_name(source: dict, taken: set[str]) -> str:
    name = topic_id(source["name"])[:60].rstrip("-") or "source"
    if name in taken:
        name = f"{name}-{hashlib.sha1(source['canonical_url'].encode()).hexdigest()[:6]}"
    return name


def publish(run: dict, root: Path) -> tuple[int, int]:
    existing = {record.get("canonical_url"): path for path, record in load_records(root)}
    added = updated = 0
    topic = run["topic"]
    for source in run["candidates"]:
        if source["state"] != "proposed":
            continue
        record = {
            "topic": topic["id"],
            "topic_name": topic["name"],
            "profile": topic.get("profile"),
            "first_found_at": run["found_at"],
            "last_checked_at": source.get("sampled_at") or run["found_at"],
            "found_by": run["found_by"],
            **source,
        }
        folder = root / topic["id"] / source["type"]
        old = existing.get(source["canonical_url"])
        if old is not None:
            previous = json.loads(old.read_text(encoding="utf-8"))
            record["first_found_at"] = previous.get("first_found_at", record["first_found_at"])
            if old.parent != folder:  # Its type or topic changed, so it moves.
                old.unlink()
                old = None
            updated += 1
        else:
            added += 1
        if old is None:
            folder.mkdir(parents=True, exist_ok=True)
            taken = {path.stem for path in folder.glob("*.json")}
            old = folder / f"{file_name(source, taken)}.json"
        old.write_text(json.dumps(record, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return added, updated


def write_indexes(root: Path) -> None:
    records = load_records(root)
    topics: dict[str, list[tuple[Path, dict]]] = {}
    for path, record in records:
        topics.setdefault(path.parts[-3], []).append((path, record))

    for topic, entries in topics.items():
        name = entries[0][1].get("topic_name", topic)
        profile = next((r.get("profile") for _, r in entries if r.get("profile")), None)
        lines = [f"# {name}", ""]
        lines.append(f"{len(entries)} source{'s' if len(entries) != 1 else ''} found for the topic `{topic}`"
                     + (f", searched with the profile `{profile}`" if profile else "") + ". "
                     "Each is a candidate for the owner to review; none is approved by being here.")
        lines.append("")
        lines.append("[All topics](../README.md)")
        for kind in TYPE_ORDER:
            group = sorted((e for e in entries if e[1].get("type") == kind), key=lambda e: e[1].get("name", "").lower())
            if not group:
                continue
            lines += ["", f"## {TYPE_NAMES[kind]}", "", "| Source | What it publishes | Access | robots.txt | Sample | Last checked |", "|---|---|---|---|---:|---|"]
            for path, record in group:
                link = f"[{cell(record.get('name'))}]({kind}/{path.name})"
                lines.append(f"| {link} | {cell(record.get('description'))} | {cell(record.get('access'))} | "
                             f"{cell((record.get('robots_verdict') or '').split(' ')[0])} | {len(record.get('sample') or [])} | {cell((record.get('last_checked_at') or '')[:10])} |")
        (root / topic / "README.md").write_text("\n".join(lines) + "\n", encoding="utf-8")

    lines = [
        "# Event sources",
        "",
        "Places that publish events, found by agents with the [finding-event-sources](../skills/finding-event-sources/SKILL.md) skill.",
        "Each source is one JSON record in the shape of [source-record.schema.json](../skills/finding-event-sources/references/source-record.schema.json),",
        "filed as `<topic>/<type>/<source>.json`. They are candidates for review, not approved sources: Fonti's catalog decides that.",
        "",
        "This folder and its READMEs are written by `scripts/publish.py`. Run it again rather than editing them by hand.",
        "",
        "| Topic | Sources | By type | Last checked |",
        "|---|---:|---|---|",
    ]
    for topic in sorted(topics):
        entries = topics[topic]
        name = entries[0][1].get("topic_name", topic)
        counts = {}
        for _, record in entries:
            counts[record.get("type")] = counts.get(record.get("type"), 0) + 1
        by_type = ", ".join(f"{counts[k]} {k}" for k in TYPE_ORDER if k in counts)
        last = max((r.get("last_checked_at") or "" for _, r in entries), default="")[:10]
        lines.append(f"| [{cell(name)}]({topic}/README.md) | {len(entries)} | {by_type} | {cell(last)} |")
    if not topics:
        lines.append("| No sources yet | 0 | — | — |")
    root.mkdir(parents=True, exist_ok=True)
    (root / "README.md").write_text("\n".join(lines) + "\n", encoding="utf-8")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("candidates")
    parser.add_argument("--docs", help="The docs/event-sources folder. Found from the current folder by default.")
    args = parser.parse_args()
    try:
        run = json.loads(Path(args.candidates).read_text(encoding="utf-8"))
    except (OSError, ValueError) as error:
        print(f"publish: {args.candidates} could not be read: {error}", file=sys.stderr)
        return 2
    problems = check(run if isinstance(run, dict) else {})
    if problems:
        print(f"publish: nothing published. Run check.py first; it finds {len(problems)} problem(s).", file=sys.stderr)
        return 1
    root = Path(args.docs) if args.docs else find_docs()
    added, updated = publish(run, root)
    write_indexes(root)
    print(f"publish: {added} added and {updated} updated in {root}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
