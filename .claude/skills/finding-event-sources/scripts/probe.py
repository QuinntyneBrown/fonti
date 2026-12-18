#!/usr/bin/env python3
"""Probe one address politely, the way Fonti would, and print what it found as one JSON document.

    python probe.py <url> [--contact <email-or-url>] [--state <file>] [--max-requests 200]

It asks robots.txt first, waits at least a second between requests to one host, follows at most 5
redirects, gives up after 30 seconds and reads at most 50 MB. It never signs in, solves a bot check,
rotates user agents or sends cookies. It runs nothing it fetches: everything it prints is data.

The first live request to an address is the sample Fonti keeps, so the agent probes each candidate once.
Exit codes: 0 the address answered (even with an error status, which the output gives), 1 the request was
not made (robots.txt, a private address, or the request limit), 2 invalid input.
Only the Python standard library is used.
"""
from __future__ import annotations

import argparse
import csv
import datetime as dt
import html
import io
import ipaddress
import json
import os
import re
import socket
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import urllib.robotparser
import xml.etree.ElementTree as ET
from pathlib import Path

VERSION = "0.1"
TIMEOUT = 30
MAX_BYTES = 50 * 1024 * 1024
MAX_REDIRECTS = 5
MIN_DELAY = 1.0
ROBOTS_TTL = 24 * 3600
ROBOTS_RETRY = 10 * 60
MOST_ITEMS = 5
EXCERPT = 6000


class Refused(Exception):
    """The request was not made."""


def data_folder() -> Path:
    return Path(os.environ.get("FONTI_HOME") or Path.home() / ".fonti")


def contact_from_config() -> str | None:
    config = data_folder() / "config.json"
    try:
        return json.loads(config.read_text(encoding="utf-8")).get("contact") or None
    except (OSError, ValueError):
        return None


def now() -> float:
    return time.time()


def utc_iso() -> str:
    return dt.datetime.now(dt.timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z")


# ---------------------------------------------------------------------------------------------- state

class State:
    """Per-host timing, robots.txt cache and the request count, kept between runs of this script."""

    def __init__(self, path: Path):
        self.path = path
        try:
            self.data = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, ValueError):
            self.data = {}
        self.data.setdefault("requests", 0)
        self.data.setdefault("hosts", {})

    def host(self, name: str) -> dict:
        return self.data["hosts"].setdefault(name, {})

    def save(self) -> None:
        self.path.parent.mkdir(parents=True, exist_ok=True)
        self.path.write_text(json.dumps(self.data, indent=1), encoding="utf-8")


# ---------------------------------------------------------------------------------------------- safety

def check_public(url: str) -> urllib.parse.SplitResult:
    parts = urllib.parse.urlsplit(url)
    if parts.scheme not in ("http", "https") or not parts.hostname:
        raise Refused("Only http and https addresses with a host can be requested.")
    try:
        addresses = {info[4][0] for info in socket.getaddrinfo(parts.hostname, parts.port or None)}
    except socket.gaierror as error:
        raise Refused(f"The host {parts.hostname} could not be found ({error.strerror}).") from error
    for address in addresses:
        ip = ipaddress.ip_address(address.split("%")[0])
        if ip.is_loopback or ip.is_private or ip.is_link_local or ip.is_multicast or ip.is_reserved or ip.is_unspecified:
            raise Refused(f"{parts.hostname} resolves to a private or local address, so it is not requested.")
    return parts


# ---------------------------------------------------------------------------------------------- requests

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):  # Redirects are followed by hand, so each one is checked.
        return None


OPENER = urllib.request.build_opener(NoRedirect)


class Client:
    def __init__(self, contact: str, state: State, max_requests: int):
        self.agent = f"Fonti/{VERSION} (+{contact})"
        self.state = state
        self.max_requests = max_requests

    def _wait(self, host: str) -> None:
        entry = self.state.host(host)
        delay = max(MIN_DELAY, float(entry.get("crawl_delay") or 0))
        wait = entry.get("last", 0) + delay - now()
        if wait > 0:
            time.sleep(wait)

    def _send(self, url: str, limit: int = MAX_BYTES):
        if self.state.data["requests"] >= self.max_requests:
            raise Refused(f"The limit of {self.max_requests} requests for this run is reached.")
        host = urllib.parse.urlsplit(url).hostname or ""
        self._wait(host)
        self.state.data["requests"] += 1
        request = urllib.request.Request(url, headers={"User-Agent": self.agent, "Accept": "*/*"})
        try:
            try:
                response = OPENER.open(request, timeout=TIMEOUT)
            except urllib.error.HTTPError as error:
                response = error
            body = response.read(limit + 1)
            return response.status if hasattr(response, "status") else response.code, response.headers, body
        finally:
            self.state.host(host)["last"] = now()
            self.state.save()

    def robots_allows(self, url: str) -> tuple[bool, str]:
        parts = urllib.parse.urlsplit(url)
        host = parts.hostname or ""
        entry = self.state.host(host)
        cached = entry.get("robots")
        fresh = cached and now() - cached["at"] < (ROBOTS_TTL if cached["ok"] else ROBOTS_RETRY)
        if not fresh:
            robots_url = f"{parts.scheme}://{parts.netloc}/robots.txt"
            try:
                status, _, body = self._send(robots_url, limit=512 * 1024)
                if status in (404, 410):
                    cached = {"at": now(), "ok": True, "lines": []}
                elif 200 <= status < 300:
                    cached = {"at": now(), "ok": True, "lines": body.decode("utf-8", "replace").splitlines()}
                else:
                    cached = {"at": now(), "ok": False, "lines": []}
            except (urllib.error.URLError, TimeoutError, OSError):
                cached = {"at": now(), "ok": False, "lines": []}
            entry["robots"] = cached
            self.state.save()
        path = parts.path or "/"
        if not cached["ok"]:
            return False, f"Disallows {path}: robots.txt could not be read, so the host is treated as disallowed"
        parser = urllib.robotparser.RobotFileParser()
        parser.parse(cached["lines"])
        delay = parser.crawl_delay("Fonti") or parser.crawl_delay("*")
        if delay:
            entry["crawl_delay"] = float(delay)
        target = urllib.parse.urlunsplit((parts.scheme, parts.netloc, path, parts.query, ""))
        allowed = parser.can_fetch("Fonti", target)
        return allowed, f"{'Allows' if allowed else 'Disallows'} {path}"

    def fetch(self, url: str) -> dict:
        hops = []
        for _ in range(MAX_REDIRECTS + 1):
            check_public(url)
            allowed, verdict = self.robots_allows(url)
            if not allowed:
                raise Refused(f"Blocked by robots.txt ({verdict}).")
            status, headers, body = self._send(url)
            if status in (301, 302, 303, 307, 308) and headers.get("Location"):
                hops.append(url)
                url = urllib.parse.urljoin(url, headers["Location"])
                continue
            return {"final_url": url, "redirects": hops, "status": status, "headers": headers, "body": body, "robots": verdict}
        raise Refused(f"More than {MAX_REDIRECTS} redirects.")


# ---------------------------------------------------------------------------------------------- reading

def local(tag: str) -> str:
    return tag.rsplit("}", 1)[-1].lower()


def child_text(node: ET.Element, *names: str) -> str | None:
    for child in node:
        if local(child.tag) in names and (child.text or "").strip():
            return clean(child.text)
    return None


def clean(text: str | None, most: int = 300) -> str | None:
    if text is None:
        return None
    text = re.sub(r"[\x00-\x08\x0b-\x1f\x7f]", " ", html.unescape(re.sub(r"<[^>]+>", " ", str(text))))
    text = re.sub(r"\s+", " ", text).strip()
    return text[:most] if text else None


def detect(url: str, content_type: str, body: bytes) -> str:
    kind = content_type.split(";")[0].strip().lower()
    head = body[:2048].lstrip().lower()
    path = urllib.parse.urlsplit(url).path.lower()
    if head.startswith(b"<?xml") or head.startswith(b"<rss") or head.startswith(b"<feed") or head.startswith(b"<urlset") or "xml" in kind:
        if b"<rss" in head or b"<rdf:rdf" in head:
            return "rss"
        if b"<feed" in head:
            return "atom"
        if b"<urlset" in head or b"<sitemapindex" in head:
            return "sitemap"
    if "json" in kind or head[:1] in (b"{", b"["):
        return "graphql" if "graphql" in path else "json-api"
    if "csv" in kind or path.endswith(".csv"):
        return "csv"
    if "html" in kind or head.startswith(b"<!doctype html") or b"<html" in head:
        return "html"
    if kind.startswith("text/calendar") or path.endswith(".ics") or head.startswith(b"begin:vcalendar"):
        return "download"
    return "download"


def items_xml(body: bytes, kind: str) -> list[dict]:
    root = ET.fromstring(body)
    found = []
    if kind == "sitemap":
        for node in root.iter():
            if local(node.tag) == "loc" and node.text:
                found.append({"url": node.text.strip()})
    else:
        for node in root.iter():
            name = local(node.tag)
            if name not in ("item", "entry"):
                continue
            link = child_text(node, "link")
            if not link:
                for child in node:
                    if local(child.tag) == "link" and child.get("href"):
                        link = child.get("href")
                        break
            found.append({
                "title": child_text(node, "title"),
                "date": child_text(node, "startdate", "start", "dtstart", "pubdate", "published", "updated", "date"),
                "url": link,
                "summary": child_text(node, "description", "summary", "content"),
            })
    return found[:MOST_ITEMS]


def items_json(body: bytes) -> list[dict]:
    data = json.loads(body.decode("utf-8-sig"))
    queue = [data]
    while queue:  # The first list of objects, breadth first, is taken to be the items.
        node = queue.pop(0)
        if isinstance(node, list) and node and all(isinstance(entry, dict) for entry in node[:MOST_ITEMS]):
            return [{key: clean(json.dumps(value) if isinstance(value, (dict, list)) else str(value), 200) for key, value in list(entry.items())[:25]}
                    for entry in node[:MOST_ITEMS]]
        if isinstance(node, dict):
            queue.extend(node.values())
        elif isinstance(node, list):
            queue.extend(node)
    return []


def items_csv(body: bytes) -> list[dict]:
    text = body.decode("utf-8-sig", "replace")
    rows = csv.DictReader(io.StringIO(text))
    return [{key: clean(value, 200) for key, value in row.items() if key} for _, row in zip(range(MOST_ITEMS), rows)]


def items_ics(body: bytes) -> list[dict]:
    text = re.sub(r"\r?\n[ \t]", "", body.decode("utf-8", "replace"))  # Unfold long lines.
    events = []
    for block in re.findall(r"BEGIN:VEVENT(.*?)END:VEVENT", text, re.S):
        fields = {}
        for line in block.splitlines():
            if ":" in line:
                key, value = line.split(":", 1)
                fields[key.split(";")[0].upper()] = value
        events.append({"title": clean(fields.get("SUMMARY")), "date": fields.get("DTSTART"),
                       "venue": clean(fields.get("LOCATION")), "url": fields.get("URL")})
    return events[:MOST_ITEMS]


LINK = re.compile(r"<(a|link)\b([^>]*)>(.*?)(?=<|$)", re.I | re.S)
SOCIAL = re.compile(r"(^|\.)(facebook|instagram|twitter|x|bsky|linkedin|youtube|tiktok|threads|pinterest)\.(com|app|net)$", re.I)
ATTR = re.compile(r'([a-z-]+)\s*=\s*("[^"]*"|\'[^\']*\'|[^\s>]+)', re.I)


def read_html(base: str, body: bytes) -> tuple[str | None, str, dict]:
    text = body.decode("utf-8", "replace")
    title = clean((re.search(r"<title[^>]*>(.*?)</title>", text, re.I | re.S) or [None, None])[1])
    links = {"feeds": [], "terms": [], "data": []}
    for tag, attrs, label in LINK.findall(text):
        attributes = {key.lower(): value.strip("\"'") for key, value in ATTR.findall(attrs)}
        href = attributes.get("href")
        if not href or href.startswith(("#", "javascript:", "mailto:")):
            continue
        url = urllib.parse.urljoin(base, html.unescape(href))
        if SOCIAL.search(urllib.parse.urlsplit(url).hostname or ""):
            continue
        kind = attributes.get("type", "").lower()
        words = f"{label} {href}".lower()
        if tag.lower() == "link" and "alternate" in attributes.get("rel", "").lower() and ("rss" in kind or "atom" in kind or "json" in kind):
            links["feeds"].append(url)
        elif re.search(r"\b(terms|conditions|terms of use|legal)\b", words):
            links["terms"].append(url)
        elif re.search(r"(\.ics|\.ical|\.rss|\.csv|\.json|/feed\b|/rss\b|/api\b|ical|open ?data|developer)", words):
            links["data"].append(url)
    for key in links:
        links[key] = list(dict.fromkeys(links[key]))[:15]
    stripped = re.sub(r"<(script|style|noscript|svg)[^>]*>.*?</\1>", " ", text, flags=re.I | re.S)
    return title, clean(stripped, EXCERPT) or "", links


BOT_CHECK = re.compile(r"(captcha|cf-challenge|are you a robot|verify you are human|access denied|enable javascript and cookies)", re.I)
SIGN_IN = re.compile(r"(<input[^>]+type=[\"']?password|sign in to continue|log in to continue|please log in)", re.I)


def describe(result: dict) -> dict:
    headers, body, status = result["headers"], result["body"], result["status"]
    content_type = headers.get("Content-Type", "")
    out = {
        "status": status,
        "final_url": result["final_url"],
        "redirects": result["redirects"],
        "robots_verdict": result["robots"],
        "content_type": content_type,
        "bytes": len(body),
        "type": None,
        "items": [],
        "title": None,
        "text_excerpt": None,
        "links": {"feeds": [], "terms": [], "data": []},
        "problem": None,
    }
    if len(body) > MAX_BYTES:
        out["problem"] = "The response is larger than 50 MB."
        return out
    if status in (401, 407):
        out["problem"] = "needs-sign-in"
    elif status >= 400:
        out["problem"] = f"The address answered {status}."
    kind = detect(result["final_url"], content_type, body)
    out["type"] = kind
    try:
        if kind in ("rss", "atom", "sitemap"):
            out["items"] = items_xml(body, kind)
        elif kind in ("json-api", "graphql"):
            out["items"] = items_json(body)
        elif kind == "csv":
            out["items"] = items_csv(body)
        elif kind == "download" and b"BEGIN:VCALENDAR" in body[:4096].upper():
            out["items"] = items_ics(body)
        elif kind == "html":
            out["title"], out["text_excerpt"], out["links"] = read_html(result["final_url"], body)
            sample = body[:200_000].decode("utf-8", "replace")
            if out["problem"] is None and BOT_CHECK.search(sample) and len(out["text_excerpt"] or "") < 1500:
                out["problem"] = "bot-check"
            elif out["problem"] is None and SIGN_IN.search(sample):
                out["problem"] = "needs-sign-in"
    except (ET.ParseError, ValueError, csv.Error) as error:
        out["problem"] = out["problem"] or f"It could not be read as {kind}: {error}"
    return out


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("url")
    parser.add_argument("--contact", help="An email or web address for the User-Agent. Defaults to the contact in Fonti's config.json.")
    parser.add_argument("--state", help="Where per-host timing and the request count are kept between runs.")
    parser.add_argument("--max-requests", type=int, default=200)
    args = parser.parse_args()

    contact = args.contact or contact_from_config()
    if not contact:
        print("probe: No contact is set. Run: fonti config set contact <email-or-url>, or pass --contact.", file=sys.stderr)
        return 2
    state = State(Path(args.state) if args.state else data_folder() / "candidates" / ".probe-state.json")
    client = Client(contact, state, args.max_requests)
    started = utc_iso()
    try:
        result = client.fetch(args.url)
    except Refused as refusal:
        print(json.dumps({"url": args.url, "requested": False, "problem": str(refusal), "requests_used": state.data["requests"]}, indent=2))
        return 1
    except (urllib.error.URLError, TimeoutError, OSError) as error:
        reason = getattr(error, "reason", error)
        print(json.dumps({"url": args.url, "requested": True, "sampled_at": started, "status": None,
                          "problem": f"No answer: {reason}", "requests_used": state.data["requests"]}, indent=2))
        return 0
    out = {"url": args.url, "requested": True, "sampled_at": started, **describe(result), "requests_used": state.data["requests"]}
    print(json.dumps(out, indent=2, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
