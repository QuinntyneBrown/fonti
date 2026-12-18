#!/usr/bin/env python3
"""Check a candidates file before it is handed over, and print what is wrong with it.

    python check.py <candidates.json>

It checks the shape in references/source-record.schema.json and the rules that a schema cannot say:
the topic ID is made from its name as Fonti makes it, every canonical URL is right and appears once,
a proposed source has a sample from a live request unless it needs an API key, a source that needs a
sign-in is rejected with "Needs a sign-in", and the summary adds up.
Exit codes: 0 it is good, 1 it has problems, 2 it could not be read. Only the standard library is used.
"""
from __future__ import annotations

import datetime as dt
import json
import sys
import unicodedata
import urllib.parse

TYPES = {"rss", "atom", "json-api", "graphql", "sitemap", "csv", "download", "html"}
ACCESS = {"open", "api-key", "sign-in"}
SOURCE_FIELDS = ["name", "entry_url", "canonical_url", "type", "description", "access", "terms_url", "robots_verdict",
                 "reason", "rate_limit", "origin_url", "sample", "sampled_at", "state", "rejected_reason", "note"]
ITEM_FIELDS = ["title", "start", "venue", "url", "fits"]


def topic_id(name: str) -> str:
    """The same ID Fonti's Topic.Named makes from a topic's name."""
    slug = []
    for c in unicodedata.normalize("NFD", name).lower():
        if c.isascii() and c.isalnum():
            slug.append(c)
        elif slug and slug[-1] != "-" and unicodedata.category(c) != "Mn":
            slug.append("-")
    return "".join(slug).rstrip("-")


def canonical(url: str) -> str:
    """The same form Fonti's UrlNormalizer gives an address, so duplicates are found."""
    parts = urllib.parse.urlsplit(url)
    host = (parts.hostname or "").encode("idna").decode("ascii")
    host = host[4:] if host.startswith("www.") else host
    default = {"http": 80, "https": 443}.get(parts.scheme)
    port = f":{parts.port}" if parts.port and parts.port != default else ""
    pairs = [p for p in parts.query.split("&") if p and not _tracking(p.split("=")[0])]
    query = "?" + "&".join(sorted(pairs)) if pairs else ""
    return f"{parts.scheme.lower()}://{host}{port}{(parts.path or '/').rstrip('/')}{query}"


def _tracking(name: str) -> bool:
    name = name.lower()
    return name.startswith("utm_") or name in ("fbclid", "gclid")


def is_utc(value) -> bool:
    if not isinstance(value, str):
        return False
    try:
        moment = dt.datetime.fromisoformat(value.replace("Z", "+00:00"))
    except ValueError:
        return False
    return moment.utcoffset() == dt.timedelta(0)


def check(run: dict) -> list[str]:
    problems: list[str] = []
    say = problems.append

    topic = run.get("topic") or {}
    if not topic.get("name") or not 1 <= len(topic["name"].strip()) <= 200:
        say("topic.name: give a topic of 1 to 200 characters.")
    elif not topic.get("profile") and topic.get("id") != topic_id(topic["name"]):
        say(f"topic.id: Fonti makes \"{topic_id(topic['name'])}\" from this name, not \"{topic.get('id')}\".")
    elif topic.get("profile") and topic.get("id") != topic["profile"]:
        say("topic.id: a profile's topic has the profile's ID.")
    if not is_utc(run.get("found_at")):
        say("found_at: give the time in UTC, such as 2026-12-18T14:03:00Z.")
    if not run.get("found_by"):
        say("found_by: say which agent and model ran the search.")

    seen: dict[str, int] = {}
    candidates = run.get("candidates")
    if not isinstance(candidates, list):
        return problems + ["candidates: give a list, even an empty one."]
    for index, source in enumerate(candidates):
        where = f"candidates[{index}]"
        if not isinstance(source, dict):
            say(f"{where}: give an object.")
            continue
        missing = [field for field in SOURCE_FIELDS if field not in source]
        extra = [field for field in source if field not in SOURCE_FIELDS]
        if missing:
            say(f"{where}: missing {', '.join(missing)} (use null for what is not known).")
        if extra:
            say(f"{where}: {', '.join(extra)} is not a field of a source.")
        url = source.get("entry_url") or ""
        if not url.startswith(("http://", "https://")):
            say(f"{where}.entry_url: give an http or https address.")
        else:
            expected = canonical(url)
            if source.get("canonical_url") != expected:
                say(f"{where}.canonical_url: should be {expected}.")
            if expected in seen:
                say(f"{where}: the same source as candidates[{seen[expected]}].")
            seen.setdefault(expected, index)
        if source.get("type") not in TYPES:
            say(f"{where}.type: one of {', '.join(sorted(TYPES))}.")
        if source.get("access") not in ACCESS:
            say(f"{where}.access: one of open, api-key or sign-in.")
        for field in ("name", "description", "reason"):
            if not str(source.get(field) or "").strip():
                say(f"{where}.{field}: say it in one sentence; it cannot be empty.")
        if not str(source.get("robots_verdict") or "").startswith(("Allows /", "Disallows /")):
            say(f"{where}.robots_verdict: copy it from probe.py, such as \"Allows /events\".")
        elif source.get("state") == "proposed" and source["robots_verdict"].startswith("Disallows"):
            say(f"{where}: robots.txt disallows it, so it cannot be proposed.")

        sample = source.get("sample") if isinstance(source.get("sample"), list) else []
        if len(sample) > 5:
            say(f"{where}.sample: at most 5 items.")
        for number, item in enumerate(sample):
            if not isinstance(item, dict) or sorted(item) != sorted(ITEM_FIELDS):
                say(f"{where}.sample[{number}]: give exactly {', '.join(ITEM_FIELDS)}.")
            elif not str(item.get("title") or "").strip():
                say(f"{where}.sample[{number}].title: copy the title as the source gives it.")

        state, access = source.get("state"), source.get("access")
        if state not in ("proposed", "rejected"):
            say(f"{where}.state: proposed, or rejected for a source that needs a sign-in.")
        if access == "sign-in":
            if state != "rejected" or source.get("rejected_reason") != "Needs a sign-in":
                say(f"{where}: a source that needs a sign-in is rejected with the reason \"Needs a sign-in\".")
        elif state == "rejected":
            say(f"{where}: only a source that needs a sign-in is kept as rejected; list others under \"rejected\".")
        if state == "proposed" and access == "open":
            if not sample:
                say(f"{where}: an open source is proposed only with a sample from a live request.")
            if not is_utc(source.get("sampled_at")):
                say(f"{where}.sampled_at: give the time of the sample request in UTC.")
        if state == "proposed" and access == "api-key" and not sample:
            if source.get("note") != "Needs an API key to sample":
                say(f"{where}.note: an api-key source with no sample has the note \"Needs an API key to sample\".")
        if sample and not is_utc(source.get("sampled_at")):
            say(f"{where}.sampled_at: give the time of the sample request in UTC.")

    rejected = run.get("rejected")
    if not isinstance(rejected, list):
        say("rejected: give a list, even an empty one.")
        rejected = []
    for index, entry in enumerate(rejected):
        if not isinstance(entry, dict) or not entry.get("url") or not str(entry.get("reason") or "").strip():
            say(f"rejected[{index}]: give the url and the reason.")

    summary = run.get("summary") or {}
    added = sum(1 for s in candidates if isinstance(s, dict) and s.get("state") == "proposed")
    turned_down = len(rejected) + sum(1 for s in candidates if isinstance(s, dict) and s.get("state") == "rejected")
    if summary.get("added") != added:
        say(f"summary.added: {added} candidates are proposed.")
    if summary.get("rejected") != turned_down:
        say(f"summary.rejected: {turned_down} were turned down.")
    if not isinstance(summary.get("requests"), int):
        say("summary.requests: give the number of requests, from probe.py's requests_used.")
    elif summary["requests"] > 200 and not summary.get("stopped_at_limit"):
        say("summary: a run stops at 200 requests.")
    if not isinstance(summary.get("stopped_at_limit"), bool):
        say("summary.stopped_at_limit: true or false.")
    return problems


def main() -> int:
    if len(sys.argv) != 2:
        print(__doc__.strip().splitlines()[2].strip(), file=sys.stderr)
        return 2
    try:
        with open(sys.argv[1], encoding="utf-8") as file:
            run = json.load(file)
    except (OSError, ValueError) as error:
        print(f"check: {sys.argv[1]} could not be read: {error}", file=sys.stderr)
        return 2
    problems = check(run if isinstance(run, dict) else {})
    if problems:
        print(f"check: {len(problems)} problem{'s' if len(problems) != 1 else ''} in {sys.argv[1]}:")
        for problem in problems:
            print(f"  {problem}")
        return 1
    summary = run["summary"]
    print(f"check: good. {summary['added']} proposed, {summary['rejected']} turned down, {summary['requests']} requests.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
