#!/usr/bin/env python3
"""Build Fonti's design system pages.

    python docs/design-system/src/build.py

Fonti inherits Oggio's design system (tokens, components.css, admin.css and the pages for every
component Fonti's mocks use, adopted as the base design system). This script:
  1. writes one page per Fonti component from the specimens the mock builder draws,
  2. rebuilds the navigation on every page so it lists exactly the pages that exist,
  3. points inherited links to Oggio mocks at the Oggio repository, and
  4. writes index.html and README.md.
"""
from __future__ import annotations

import html
import importlib.util
import re
import sys
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent.parent
MOCKS = ROOT.parent / "mocks"

_spec = importlib.util.spec_from_file_location("mockbuild", MOCKS / "_build" / "build.py")
M = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(M)


def clean(markup: str) -> str:
    """Mock markup made safe on a documentation page: no navigation between mocks."""
    out = re.sub(r'\sdata-mock-href="[^"]*"', "", markup)
    out = re.sub(r'href="(?:\.\./)+(?:pages|dialogs|notifications)/[^"]*"', 'href="#"', out)
    return out


def block(markup: str, width: str = "100%") -> str:
    return f'<div class="adm ds-block ds-force" style="display: block; width: {width}">{clean(markup)}</div>'


def esc(text: str) -> str:
    return html.escape(text, quote=True)


# ── Specimens, drawn by the mock builder so they cannot drift ─────────────
def wm(size="", kind=""):
    cls = "wordmark" + (f" wordmark--{size}" if size else "") + (f" wordmark--{kind}" if kind else "")
    return f'<span class="{cls}" role="img" aria-label="Fonti">{M.LOCKUP}</span>'


def app_icon(px):
    return f'<img src="../assets/app-icon.svg" alt="Fonti app icon at {px} pixels" width="{px}" height="{px}">'


APP_ICONS = '<div class="cluster">' + "".join(app_icon(px) for px in (96, 64, 32, 16)) + "</div>"
WORDMARK = M.logo()
WORDMARK_SM = M.logo(False)
CONN = M.connection()
CONN_OFF = M.connection(False)
def agent_banner(kind, title, text, link="See jobs"):
    icon = "triangle" if kind == "warning" else "alert"
    return (f'<div class="alert alert--{kind} banner" role="{"alert" if kind == "danger" else "status"}"><span class="icon" aria-hidden="true"></span>'
            f'<div class="alert__body"><p class="alert__title">{title}</p><p>{text}</p><p><a href="#">{link}</a></p></div></div>')
AGENT_WORKING = agent_banner("info", "Claude Code is working on 2 jobs", "Running agent_0014 · Here")
AGENT_FAILED = agent_banner("danger", "agent_0011 failed", "Claude Code took longer than 300 seconds.")
AGENT_OFFLINE = agent_banner("warning", "The Claude Code agent is not running", "Install it with node scripts/install.mjs. Campaigns pause at their next checkpoint until it is back.", "See the agent")
SERVER = M.server_line()
SERVER_OFF = M.server_line(False)
STATS = M.dashboard_page("default")
STATS = STATS[STATS.index('<div class="stat-row">'):STATS.index('</div></div>', STATS.index('<div class="stat-row">')) + 12]
STAT_ONE = '<div class="stat-row" style="grid-template-columns: minmax(0, 14rem);"><div class="stat"><span class="stat__label">Events written today</span><span class="stat__value">1,284</span><small>9,412 this campaign</small></div></div>'
STAT_BAD = '<div class="stat-row" style="grid-template-columns: minmax(0, 14rem);"><div class="stat" data-level="bad"><span class="stat__label">Need attention</span><span class="stat__value">7</span><small><a href="#">See them</a></small></div></div>'
CAMP = M.camp_card(h="h3")
CAMP_WAIT = M.camp_card("waiting", "h3")
CAMP_STOP = M.camp_card("stopped", "h3", False)
CAMP_DONE = M.camp_card("complete", "h3", False)
COVER = M.coverage()
COVER_EMPTY = M.coverage(False)
LOG = M.log(M.LOG_OK)
LOG_FAIL = M.log([("9:58:31", "warn", "Selector .class-listing matched 0 elements"), ("9:58:32", "error", "Returned no items · last 3 successful runs returned items")])
EVENTS = M.event_table(M.EVENTS)
EVENTS_TWO = M.event_table(M.EVENTS[3:5])
LEFT = '<ul class="left-out"><li><span>Ended already</span><b>8</b></li><li><span>Undated</span><b>4</b></li><li><span>Out of scope (ages 4 and up)</span><b>19</b></li><li><span>Outside the area</span><b>0</b></li><li><span>Duplicate in this file</span><b>0</b></li></ul>'
_I = M.Is
STEPS_NOW = ('<ul class="steps-live" aria-live="polite">' + ''.join(f'<li data-step="{s}">{_I(i)}{t}</li>' for t, s, i in [
    ("Record a fixture from one live request", "done", "check"), ("Write the adapter", "done", "check"), ("Write its test from the fixture", "now", "clock"),
    ("Check what the adapter may do", "wait", "chevron-right"), ("Run the test", "wait", "chevron-right")]) + "</ul>")
STEPS_FAIL = ('<ul class="steps-live">' + ''.join(f'<li data-step="{s}">{_I(i)}{t}</li>' for t, s, i in [
    ("Check what the adapter may do", "done", "check"), ("Run the test", "failed", "x")]) + "</ul>")
SAMPLE = '<ul class="sample-list"><li>Prenatal class series (4 weeks)<small>Starts Tue Jan 13, 7:00 p.m. · Mississauga Hospital</small></li><li>Breastfeeding basics<small>Sat Jan 17, 10:00 a.m. · Credit Valley Hospital</small></li></ul>'
QUOTE = '<p class="quote">“Content on this site may not be reproduced without permission.”</p>'
SETTINGS = M.settings_page("default")
FIELDSET = SETTINGS[SETTINGS.index("<fieldset>"):SETTINGS.index("</fieldset>") + 11]
SETTINGS_BAD = M.settings_page("invalid")
FIELDSET_BAD = SETTINGS_BAD[SETTINGS_BAD.index("<fieldset>"):SETTINGS_BAD.index("</fieldset>") + 11]
SAVED = f'<span class="saved-note" role="status">{_I("check")}Saved at 10:44 a.m. New requests use these settings.</span>'
CATS = M.profile_page("default")
CATS = CATS[CATS.index('<ol class="cat-list">'):CATS.index("</ol>", CATS.index('<ol class="cat-list">')) + 5]
CHIPS = '<ul class="chips-inline"><li>Mississauga</li><li>Toronto</li><li>Brampton</li><li>Caledon</li><li>Markham</li></ul>'
FACTS = '<dl class="facts"><div><dt>Duration</dt><dd>72 h</dd></div><div><dt>Requests a day</dt><dd>20,000</dd></div><div><dt>Language model a day</dt><dd>2,000,000 tokens</dd></div><div><dt>Source schedule</dt><dd>Once a day</dd></div></dl>'
BOX = f'<div class="box"><p>Prenatal classes and workshops in Brampton · query 2 of 4</p></div>'
BOX_QUIET = '<div class="box box--quiet"><p><b>21 awaiting review.</b> They didn’t pass every automatic approval rule.</p><a href="#">Review them</a></div>'


def _menu(name, options, chosen=""):
    opts = '<option value="">All</option>' + "".join(f'<option{" selected" if o == chosen else ""}>{o}</option>' for o in options)
    return f'<label class="filter-menu"{" data-chosen" if chosen else ""}><span>{name}</span><select aria-label="{name}">{opts}</select></label>'


_TYPES = ["RSS feed", "JSON API", "Web page"]
_CATS = ["Drop-ins and play", "Health care"]
FILTERS = '<div class="filter-menus" role="group" aria-label="Filters">' + _menu("Type", _TYPES) + _menu("Category", _CATS) + "</div>"
FILTERS_ONE = '<div class="filter-menus" role="group" aria-label="Filters">' + _menu("Type", _TYPES, "RSS feed") + '<button type="button" class="btn btn--link btn--sm">Clear filters</button></div>'
FILTERS_CHOSEN = ('<div class="filter-menus" role="group" aria-label="Filters">' + _menu("Type", _TYPES, "RSS feed") + _menu("Category", _CATS, "Drop-ins and play")
                  + '<button type="button" class="btn btn--link btn--sm">Clear filters</button></div>')

TEXT = ("Text on surface", "--color-fg-default", "--color-bg-surface", 4.5)
MUTED = ("Muted text on surface", "--color-fg-muted", "--color-bg-surface", 4.5)
SUBTLE = ("Text on subtle", "--color-fg-default", "--color-bg-subtle", 4.5)
SUCCESS = ("Success", "--color-success-fg", "--color-success-bg", 4.5)
DANGER = ("Danger", "--color-danger-fg", "--color-danger-bg", 4.5)
ACCENT_BAR = ("Progress fill against track", "--color-brand-accent", "--color-bg-surface", 3)
RING = ("Focus ring on canvas", "--color-focus-ring", "--color-bg-canvas", 3)
NOT_INTERACTIVE = "Not interactive."


def a11y(role, label, pairs, keys=None, focus=None, motion="No motion of its own.", touch="Not a target of its own; links and buttons inside keep their own target size."):
    keys_html = ("<table class=\"ds-table\"><thead><tr><th scope=\"col\">Key</th><th scope=\"col\">Does</th></tr></thead><tbody>" +
                 "".join(f"<tr><td>{k}</td><td>{v}</td></tr>" for k, v in keys) + "</tbody></table>") if keys else \
        "<p>Not focusable and not interactive: there is no keyboard behaviour of its own.</p>"
    focus = focus or "Nothing here takes focus; links and buttons inside keep the shared focus ring."
    pairs_html = "".join(f'<div class="ds-pair"><span>{n}</span><span class="ds-pair__ratio" data-contrast="{fg}|{bg}" data-min="{m}"></span></div>' for n, fg, bg, m in pairs)
    return (f"<h3>Role and pattern</h3><p>{role}</p><h3>Keyboard</h3>{keys_html}<h3>Focus</h3><p>{focus}</p><h3>Labelling</h3><p>{label}</p>"
            f'<h3>Contrast</h3><div class="ds-example__canvas ds-example__canvas--stack">{pairs_html}</div><h3>Motion</h3><p>{motion}</p><h3>Touch</h3><p>{touch}</p>')


LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves to the next or previous link or button inside."), ("<kbd>Enter</kbd>", "Follows a link or presses a button.")]
SCROLL_KEYS = [("<kbd>Tab</kbd>", "Focuses the scrolling region."), ("<kbd>←</kbd> <kbd>→</kbd>", "Scroll it sideways once focused.")]

COMPONENTS = [
    {"slug": "fonti-logo", "name": "Fonti logo", "native": "<code>&lt;span&gt;</code>",
     "lead": "The mark and the wordmark: three sources run into one channel and come out as one record.",
     "overview": '<p>Use at the top of the side rail, in the phone header and on the sign-in link page. <em>Fonti</em> is Italian for “sources”, and for springs. Read the mark from top to bottom, the way data moves through the tool. In the shell a “Local” flag follows the lockup. The design is “Fonti Brand” in Magic Patterns; see <a href="../../design-parity.md">design parity</a>.</p>',
     "anatomy": (block(wm("xl")), [("Three sources", "Feeds, APIs and sites, as three strokes."), ("One channel", "The strokes meet without crossing."), ("One record", "The square below. It is the only colour in the mark."), ("Wordmark", "“fonti” in Inter Tight semibold. The dot of the i is the record again.")]),
     "variants": [("Horizontal", block(wm("xl")), "The primary lockup."),
                  ("Stacked", block(wm("xl", "stacked")), "Splash pages and empty states."),
                  ("One colour", block(wm("xl", "mono")), "Print and other places with a single ink."),
                  ("With the Local flag", block(WORDMARK_SM), "In the side rail and the phone header."),
                  ("App icon", block(APP_ICONS), "The mark on a night tile, for the browser tab and the dock. It looks the same in both themes. The file is <code>assets/app-icon.svg</code>.")],
     "sizes": ("The size is the height of the mark: 24px by default, 32px with <code>wordmark--lg</code> and 56px with <code>wordmark--xl</code>. Below 24px, use the mark alone.", block(f'<div class="cluster">{wm("xl")}{wm("lg")}{wm()}{M.mark()}</div>')),
     "states": None, "responsive": ["From 768px it sits at the top of the side rail.", "Below 768px it sits at the start of the header.", "It never wraps or drops its flag."],
     "theming": "Strokes and letters are ink in light and paper in dark. The record is Spring in light and Spring bright in dark.", "themes": block(wm("xl")),
     "a11y": a11y("An image with a name, beside a short text flag.", "Read as “Fonti Local”. The drawn letters and the mark are hidden from screen readers.", [("Local flag", "--color-fg-inverse", "--color-bg-inverse", 4.5), TEXT, ("Record on canvas", "--color-brand-accent", "--color-bg-canvas", 3)]),
     "content": ["The flag says “Local”, because Fonti only runs on this computer.", "Never “Admin” or “Beta”."],
     "dos": [(f'<div style="padding: 1rem">{block(wm("lg"))}</div>', "Keep clear space the height of the record on every side.", block(f'<div class="cluster" style="gap: 0">{wm("lg")}<b>Sources</b></div>'), "Text against the lockup reads as part of the name."),
             (block(wm("lg")), "Keep the record as the only colour.", block(wm("lg").replace('class="mark__streams"', 'class="mark__streams" style="stroke: var(--color-brand-accent)"')), "Coloured strokes hide the point of the mark.")],
     "tokens": ["--color-brand-ring", "--color-brand-accent", "--color-fg-default", "--font-family-brand", "--letter-spacing-brand", "--font-size-wordmark", "--font-size-wordmark-lg", "--font-size-wordmark-xl"],
     "code": '<span class="wordmark" role="img" aria-label="Fonti">\n  <svg class="mark" aria-hidden="true" viewBox="0 0 32 32">\n    <path class="mark__streams" d="…"/>\n    <rect class="mark__record" x="11.5" y="23" width="9" height="7.5" rx="2"/>\n  </svg>\n  <span class="wordmark__text" aria-hidden="true">font<span class="wordmark__i">ı</span></span>\n</span>',
     "classes": [(".wordmark", "The lockup. Its font size is the height of the mark."), (".wordmark--lg / --xl", "32px and 56px marks."), (".wordmark--stacked", "The mark above the letters."), (".wordmark--mono", "Everything in the current text colour."), (".mark", "The mark alone."), (".mark--muted", "The mark in subtle text colour, for empty states."), (".adm-logo", "The lockup with its flag.")],
     "sources": ["pages/dashboard/default", "pages/sign-in/default", "pages/sources/default"]},

    {"slug": "connection-indicator", "name": "Connection indicator", "native": "<code>&lt;span&gt;</code>",
     "lead": "The address Fonti listens on, with a dot while this page is connected.",
     "overview": '<p>Use once per shell: at the foot of the side rail from 768px, inside the <a href="server-line.html">server line</a>, and at the end of the header below it. It confirms that Fonti is bound to this computer only.</p>',
     "anatomy": (block(CONN), [("Dot", "Spring bright while connected; a hollow ring while reconnecting."), ("Address", "The host and port in the mono face, or “Reconnecting”.")]),
     "variants": [("Live", block(CONN), "Connected: updates arrive within 2 seconds."), ("Reconnecting", block(CONN_OFF), "The connection dropped; the page retries (L2-057).")],
     "sizes": None, "states": None, "responsive": ["In the side rail from 768px.", "In the header below 768px.", "A long address is cut with an ellipsis and never wraps."],
     "theming": "A hairline pill on whatever surface holds it. The dot is the same Spring bright in both themes.", "themes": block(CONN),
     "a11y": a11y("Plain text. It is not a button.", "Read as “Live at 127.0.0.1:4590”. The dot is decoration: when the connection drops, the words change, not only the colour.", [("Address on the rail", "--color-fg-muted", "--color-bg-rail", 4.5), MUTED, ("Reconnecting ring", "--color-border-strong", "--color-bg-rail", 3)]),
     "content": ["The address is exact, with the port.", "“Reconnecting”, never “Offline” or “Error”."],
     "dos": [(block(CONN), "Show the exact address.", block(CONN.replace("127.0.0.1:4590", "local server")), "The owner can’t check it against the terminal."),
             (block(CONN_OFF), "Say it is reconnecting.", block(CONN.replace("conn__dot\"", "conn__dot\" style=\"background: var(--color-danger-solid)\"")), "A red dot alone relies on colour.")],
     "tokens": ["--color-connection", "--color-border-default", "--color-border-strong", "--color-fg-muted", "--font-family-mono"],
     "code": '<span class="conn" data-state="live">\n  <span class="conn__dot" aria-hidden="true"></span>\n  <span class="sr-only">Live at </span><span class="conn__address">127.0.0.1:4590</span>\n</span>',
     "classes": [(".conn", "The pill."), ('[data-state="live"]', "The filled dot."), ('[data-state="reconnecting"]', "The hollow dot."), (".conn__dot", "The dot."), (".conn__address", "The address.")],
     "sources": ["pages/dashboard/default", "pages/sources/default"]},

    {"slug": "agent-banner", "name": "Agent banner", "native": "<code>&lt;fn-agent-banner&gt;</code>",
     "lead": "Local and Tutti execution on Campaign and Sources screens (L2-097, L2-101).",
     "overview": '<p>Use on screens whose work the agent does. It shows one thing at a time, in this order: the agent is offline, a job failed, or Claude Code is working on jobs. Label results with Here or Tutti. In Settings use labelled radio groups for destination and outage policy, a URL field and a text status badge. Keep credentials out of the form. Built from the <a href="alert.html">alert</a> in its banner form.</p>',
     "anatomy": (block(AGENT_WORKING), [("Title", "How many jobs, or which job failed."), ("Text", "The job running now, or why it failed."), ("Link", "“See jobs” goes to the Agent section of Settings.")]),
     "variants": [("Waiting", block(agent_banner("info", "Waiting for Tutti", "agent_0014")), "No executor yet."), ("Tutti", block(agent_banner("info", "Running · Tutti", "agent_0014")), "Use the executor recorded on the job, including Here after fallback."), ("Complete", block(agent_banner("success", "Succeeded · Tutti", "agent_0014")), "Show the executor with the outcome."), ("Working", block(AGENT_WORKING), "Jobs are queued or running."), ("Failed", block(AGENT_FAILED), "A job failed while this page was open. It can be dismissed."), ("Offline", block(AGENT_OFFLINE), "No heartbeat for 35 seconds. It stays until the agent is back.")],
     "sizes": None, "states": None, "responsive": ["Full width of the content column.", "The link wraps below the text on narrow screens."],
     "theming": "The alert’s info, danger and warning tones, in both themes.", "themes": block(AGENT_WORKING),
     "a11y": a11y("A status region; a failure is an alert, so it is announced at once.", "The title says what happened in words; the colour only repeats it.", [MUTED]),
     "content": ["Name the job by its ID, such as agent_0014.", "Say how to fix it: “Install it with node scripts/install.mjs.”", "Never show a job’s data: it can hold text from the web."],
     "dos": [(block(AGENT_OFFLINE), "Say how to start the agent.", block(agent_banner("warning", "Agent error", "Something went wrong.")), "The owner can’t act on it.")],
     "tokens": ["--color-info-subtle", "--color-danger-subtle", "--color-warning-subtle", "--color-fg-default"],
     "code": '<fn-agent-banner [online]="status.online" [queued]="status.queued" [running]="status.running"\n  [current]="status.currentJob" [failure]="failed" (dismissed)="dismiss()" />',
     "classes": [(".alert.banner", "The banner form of the alert."), (".alert--info / --danger / --warning", "Working, failed and offline.")],
     "sources": ["notifications/agent-banner/info", "notifications/agent-banner/danger", "notifications/agent-banner/warning"]},

    {"slug": "server-line", "name": "Server line", "native": "<code>&lt;div&gt;</code>",
     "lead": "Where Fonti listens and which version it is, at the foot of the side rail.",
     "overview": '<p>Use once, at the foot of the side rail under the appearance switch. Below 768px only its <a href="connection-indicator.html">connection indicator</a> shows, in the header.</p>',
     "anatomy": (block(SERVER, "16rem"), [("Connection indicator", "The address and its dot."), ("Note", "“Running on this computer” and the version.")]),
     "variants": [("Live", block(SERVER, "16rem"), "Connected."), ("Reconnecting", block(SERVER_OFF, "16rem"), "The note keeps the address, so the owner can check the terminal.")],
     "sizes": None, "states": None, "responsive": ["Shown in the side rail from 768px.", "Hidden below 768px; the header carries the indicator."],
     "theming": "Caption text is muted in both themes.", "themes": block(SERVER, "16rem"),
     "a11y": a11y("Plain text. In the app it is a polite status region.", "The words carry the state; colour only supports it.", [MUTED, ("Note on the rail", "--color-fg-muted", "--color-bg-rail", 4.5)]),
     "content": ["Say “this computer”, not “localhost” or “the server”.", "The note says what isn’t answering, not what to do; the page retries by itself."],
     "dos": [(block(SERVER_OFF, "16rem"), "Keep the address while reconnecting.", block(SERVER_OFF.replace("<code>127.0.0.1:4590</code> isn’t answering", "Something went wrong"), "16rem"), "It doesn’t say what or where.")],
     "tokens": ["--color-fg-muted", "--color-bg-rail", "--text-caption"],
     "code": '<div class="server-line">\n  <span class="conn" data-state="live">…</span>\n  <span>Running on this computer · Fonti 0.1</span>\n</div>',
     "classes": [(".server-line", "The indicator above its note.")],
     "sources": ["pages/dashboard/default", "pages/jobs/default"]},

    {"slug": "stat-row", "name": "Stat row", "native": "<code>&lt;div&gt;</code>",
     "lead": "The four numbers that matter, under a page heading, each with one line of context.",
     "overview": "<p>Use under the heading of the dashboard, a run and a campaign. Four stats at most; the first answers the page’s question.</p>",
     "anatomy": (block(STAT_ONE), [("Label", "A noun phrase."), ("Value", "Tabular figures in the brand font."), ("Context", "One caption line, or a link.")]),
     "variants": [("Four stats", block(STATS), "The dashboard."), ("Needs attention", block(STAT_BAD), "<code>data-level=\"bad\"</code> colours the value; the label still says what it is.")],
     "sizes": None, "states": None, "responsive": ["Two columns below 768px.", "Four columns from 768px."],
     "theming": "Each stat is a surface with a hairline; the bad value uses <code>--color-danger-fg</code>.", "themes": block(STATS),
     "a11y": a11y("Plain text in reading order: label, value, context.", "The label names the number; nothing relies on colour.", [TEXT, MUTED, ("Bad value", "--color-danger-fg", "--color-bg-surface", 4.5)]),
     "content": ["Numbers get thousands separators: 1,284.", "Context says what the number is out of or when: “89 approved · 21 to review”."],
     "dos": [(block(STAT_ONE), "Give one line of context.", block(STAT_ONE.replace("<small>9,412 this campaign</small>", "")), "A bare number asks “out of what?”."),
             (block(STAT_BAD), "Keep the label when the value turns red.", block(STAT_BAD.replace('<span class="stat__label">Need attention</span>', "")), "Colour alone doesn’t say what is wrong.")],
     "tokens": ["--color-bg-surface", "--color-border-default", "--color-fg-muted", "--color-danger-fg", "--font-family-brand", "--radius-lg"],
     "code": '<div class="stat-row">\n  <div class="stat"><span class="stat__label">Events written today</span><span class="stat__value">1,284</span><small>9,412 this campaign</small></div>\n</div>',
     "classes": [(".stat-row", "The grid."), (".stat", "One stat, from components.css."), ('.stat[data-level="bad"]', "A value that needs attention.")],
     "sources": ["pages/dashboard/default", "pages/run/default", "pages/campaign/default"]},

    {"slug": "filter-menus", "name": "Filter menus", "native": "<code>&lt;select&gt;</code> in a <code>&lt;label&gt;</code>",
     "lead": "A row of menus beside a list’s search, one for each way the list can be narrowed: Type, Topic, Category.",
     "overview": "<p>Use beside the search of a long list, after its tabs. Each menu offers only values the list holds and says “All” until one is chosen. The choices narrow the rows and the tab counts, and live in the address with the tab, search and page.</p>",
     "anatomy": (block(FILTERS_ONE), [("Pill", "The menu’s name, muted."), ("Select", "What is chosen, “All” until something is; the browser’s own menu opens on it."), ("Clear filters", "A link button, shown once any menu has a choice.")]),
     "variants": [("Nothing chosen", block(FILTERS), "Every menu says All."), ("Chosen", block(FILTERS_CHOSEN), "A chosen menu turns accent, and Clear filters appears.")],
     "sizes": None, "states": [("Menu", [("All", block(FILTERS.split('</label>')[0] + '</label></div>')), ("Chosen", block(FILTERS_ONE.split('<button')[0] + '</div>'))])],
     "responsive": ["Menus wrap after the search from 768px.", "Below 768px each menu takes the full width, under the search."],
     "theming": "The pill is a surface with a hairline; a chosen one uses <code>--color-accent-subtle</code> and an accent hairline in both themes.", "themes": block(FILTERS_CHOSEN),
     "a11y": a11y("A group named “Filters” of native selects, each named by its menu’s name.", "Arrow keys change a closed select’s choice on Windows; Space or Enter opens it. The words say what is chosen; the accent only supports them.",
                  [TEXT, MUTED, ("Chosen text", "--color-fg-default", "--color-accent-subtle", 4.5)]),
     "content": ["Name a menu with one noun: Type, Topic, Category.", "Show values as people say them: “RSS feed”, not <code>rss</code>.", "Say “All”, never “Any” or a dash."],
     "dos": [(block(FILTERS_CHOSEN), "Offer Clear filters once a choice is made.", block(FILTERS_CHOSEN.replace('<button type="button" class="btn btn--link btn--sm">Clear filters</button>', "")), "Leaves the owner to undo each menu.")],
     "tokens": ["--color-bg-surface", "--color-border-default", "--color-accent-subtle", "--color-fg-accent", "--color-fg-muted", "--radius-full", "--target-comfortable"],
     "code": '<div class="filter-menus" role="group" aria-label="Filters">\n  <label class="filter-menu" data-chosen><span>Type</span>\n    <select aria-label="Type"><option value="">All</option><option selected>RSS feed</option></select>\n  </label>\n  <button type="button" class="btn btn--link btn--sm">Clear filters</button>\n</div>',
     "classes": [(".src-find", "The search and the menus, wrapping."), (".filter-menus", "The group of menus."), (".filter-menu", "One pill: its name and its select."), (".filter-menu[data-chosen]", "A menu with a choice.")],
     "sources": ["pages/sources/filtered", "pages/sources/no-match", "pages/jobs/filtered"]},

    {"slug": "campaign-card", "name": "Campaign card", "native": "<code>&lt;article&gt;</code>",
     "lead": "One campaign with its state, its time window, its plan progress and what it found.",
     "overview": "<p>Use on the dashboard and the campaigns list. The heading links to the campaign; the status says where it stands.</p>",
     "anatomy": (block(CAMP), [("Title", "The profile’s name, a link."), ("Status", "Running, Waiting, Stopped or Plan complete."), ("When", "Start, end and time left."), ("Progress", "Plan steps done of the total."), ("Now", "The current step and the totals.")]),
     "variants": [("Running", block(CAMP), ""), ("Waiting for tomorrow’s budget", block(CAMP_WAIT), "The day’s requests are used."), ("Stopped", block(CAMP_STOP), ""), ("Plan complete", block(CAMP_DONE), "")],
     "sizes": None, "states": None, "responsive": ["Full width below 992px.", "Earlier campaigns sit two to a row from 992px."],
     "theming": "A surface with a hairline; the progress fill uses <code>--color-brand-accent</code> on the subtle track.", "themes": block(CAMP),
     "a11y": a11y("An article with a heading; the progress bar is a <code>progressbar</code> with <code>aria-valuenow</code>.", "The bar is named “Plan steps done”; the figure beside it says the same in words.",
                  [TEXT, MUTED, SUCCESS, ACCENT_BAR], keys=LINK_KEYS, motion="The bar width changes without animation under reduced motion."),
     "content": ["Times are local with a.m. and p.m.: “Mon Dec 15, 9:00 a.m.”.", "Steps as “412 of 1,184”, never a bare percentage."],
     "dos": [(block(CAMP), "Say the steps in words beside the bar.", block(CAMP.replace("<b>412 of 1,184</b>", "")), "A bar alone can’t be read exactly."),
             (block(CAMP_WAIT), "Say why it is waiting.", block(CAMP_WAIT.replace("Waiting for tomorrow’s budget", "Paused")), "“Paused” reads as stopped by someone.")],
     "tokens": ["--color-bg-surface", "--color-border-default", "--color-brand-accent", "--color-fg-muted", "--radius-xl", "--font-family-brand"],
     "code": '<article class="camp">\n  <div class="cluster cluster--between"><h3><a href="…">Pregnancy and the early years in the GTA</a></h3><span class="src-status src-status--good">Running</span></div>\n  <p>Started Mon Dec 15, 9:00 a.m. · 22 h left</p>\n  <div class="camp-progress"><p><span>Plan steps</span><b>412 of 1,184</b></p>\n    <div class="progress" role="progressbar" aria-label="Plan steps done" aria-valuenow="34.8" aria-valuemin="0" aria-valuemax="100"><div class="progress__bar" style="width: 34.8%"></div></div></div>\n</article>',
     "classes": [(".camp", "The card."), (".camp-progress", "Label, figure and bar."), (".camp-list", "The list; <code>.camp-list--two</code> for two columns.")],
     "sources": ["pages/dashboard/default", "pages/campaigns/default", "pages/campaign/default"]},

    {"slug": "coverage-grid", "name": "Coverage grid", "native": "<code>&lt;table&gt;</code>",
     "lead": "Sources and events found for each category in each municipality, so gaps in a campaign show at a glance.",
     "overview": "<p>Use on a campaign page. Rows are the profile’s categories in order; columns are municipalities in search order.</p>",
     "anatomy": (block(COVER), [("Category", "Row header, sticky when the grid scrolls."), ("Cell", "Sources found, and events in a caption."), ("Searching now", "An accent ring."), ("Legend", "What each fill means, in words.")]),
     "variants": [("During a campaign", block(COVER), ""), ("Just started", block(COVER_EMPTY), "Every cell says “Not yet”.")],
     "sizes": None,
     "states": [("Cell", [("Sources found", '<table class="ds-mini"><tr><td style="padding: var(--space-2) var(--space-3); background: var(--color-success-bg); color: var(--color-success-fg);">6</td></tr></table>'),
                          ("Little found", '<table class="ds-mini"><tr><td style="padding: var(--space-2) var(--space-3); background: var(--color-danger-bg); color: var(--color-danger-fg);">0</td></tr></table>'),
                          ("Searching now", '<table class="ds-mini"><tr><td style="padding: var(--space-2) var(--space-3); box-shadow: inset 0 0 0 var(--border-width-thick) var(--color-brand-accent);">1</td></tr></table>'),
                          ("Not yet", '<table class="ds-mini"><tr><td style="padding: var(--space-2) var(--space-3); color: var(--color-fg-subtle);">—</td></tr></table>')])],
     "responsive": ["The grid scrolls sideways inside its frame at every width; the page never does.", "The category column stays in place while it scrolls."],
     "theming": "Cells use the success and danger role pairs; the ring is the brand accent.", "themes": block(COVER),
     "a11y": a11y("A data table with a caption, column headers and row headers.", "The caption names the table; every cell says its number and a word, so colour is never the only cue.",
                  [SUCCESS, DANGER, ("Not yet", "--color-fg-subtle", "--color-bg-surface", 4.5), RING], keys=SCROLL_KEYS, focus="The scroll frame is focusable (<code>tabindex=\"0\"</code>) and shows the shared focus ring."),
     "content": ["Municipality names in full: “Whitchurch-Stouffville”.", "“Not yet” for cells the plan hasn’t reached; “—” alone is ambiguous."],
     "dos": [(block(COVER_EMPTY), "Say “Not yet” in each cell.", block(COVER_EMPTY.replace("<span>Not yet</span>", "")), "A dash alone can mean none found or not searched."),
             (block(COVER), "Keep the legend.", block(COVER[:COVER.index('<p class="legend-row">')]), "Without it the fills are guesswork.")],
     "tokens": ["--color-success-bg", "--color-success-fg", "--color-danger-bg", "--color-danger-fg", "--color-brand-accent", "--color-fg-subtle", "--radius-lg"],
     "code": '<div class="coverage" tabindex="0" role="group" aria-label="Coverage by category and municipality">\n  <table><caption class="sr-only">…</caption>\n    <thead><tr><th scope="col">Category</th><th scope="col">Mississauga</th>…</tr></thead>\n    <tbody><tr><th scope="row">Health care</th><td data-cov="ok">3<span>22 events</span></td>…</tr></tbody>\n  </table>\n</div>',
     "classes": [(".coverage", "The scroll frame and table."), ('[data-cov="ok|low|now|none"]', "Found, little found, searching now, not yet."), (".legend-row", "The legend.")],
     "sources": ["pages/campaign/default", "pages/campaign/starting", "pages/campaign/complete"]},

    {"slug": "run-log", "name": "Run log", "native": "<code>&lt;ol&gt;</code>",
     "lead": "A run’s log lines with their times, shown as plain text in code type.",
     "overview": "<p>Use on a run page and inside a running job. Lines come from the run record; source text inside them is never shown as HTML (L2-052).</p>",
     "anatomy": (block(LOG), [("Time", "Local time with seconds, muted."), ("Message", "What happened, in code type."), ("Level", "Warnings in the accent, errors in danger.")]),
     "variants": [("Successful run", block(LOG), ""), ("Warnings and errors", block(LOG_FAIL), "Level changes the colour; the message says what happened.")],
     "sizes": None, "states": None, "responsive": ["Lines wrap anywhere at every width, so a long URL never widens the page."],
     "theming": "The log sits on the subtle surface; time is muted.", "themes": block(LOG_FAIL),
     "a11y": a11y("An ordered list named “Log lines”.", "Each line starts with its time; warnings and errors also say so in words.", [SUBTLE, ("Error line", "--color-danger-fg", "--color-bg-subtle", 4.5), ("Warning line", "--color-fg-accent", "--color-bg-subtle", 4.5)]),
     "content": ["Start with the verb or the request: “GET … 200 412 KB”.", "Never log a secret: keys and cookies are replaced with *** (L2-031)."],
     "dos": [(block(LOG_FAIL), "Write the reason in the line.", block(LOG_FAIL.replace("Returned no items · last 3 successful runs returned items", "Error")), "“Error” alone sends the owner to the terminal."),
             (block(LOG), "Keep times on every line.", block(re.sub(r"<time>[^<]*</time>", "", LOG)), "Without times nobody can tell a slow request from a quick one.")],
     "tokens": ["--color-bg-subtle", "--color-fg-muted", "--color-fg-accent", "--color-danger-fg", "--text-code", "--radius-lg"],
     "code": '<ol class="run-log" aria-label="Log lines">\n  <li><time>10:41:12</time>Run run_4821 started</li>\n  <li data-level="warn"><time>10:41:49</time>4 items have no start date</li>\n</ol>',
     "classes": [(".run-log", "The list."), ('li[data-level="warn|error"]', "Line level.")],
     "sources": ["pages/run/default", "pages/run/failed", "pages/run/running"]},

    {"slug": "event-table", "name": "Event table", "native": "<code>&lt;table&gt;</code>",
     "lead": "The first events of an output file, in Oggio’s field names, with what the source didn’t state.",
     "overview": "<p>Use on a run page to show what the JSON file holds before it is downloaded. Column headings are Oggio’s field names, so the owner can match them with Import events.</p>",
     "anatomy": (block(EVENTS), [("Field headings", "Oggio’s names in lower case."), ("Values", "As written to the file."), ("Not stated", "In italic, subtle: the field is left out of the file.")]),
     "variants": [("Five events", block(EVENTS), ""), ("With missing fields", block(EVENTS_TWO), "Oggio imports these as drafts (L2-020).")],
     "sizes": None, "states": None, "responsive": ["Below 768px each event is a block of labelled lines.", "From 768px it is a table."],
     "theming": "A surface with hairlines; “Not stated” uses <code>--color-fg-subtle</code>.", "themes": block(EVENTS_TWO),
     "a11y": a11y("A data table with a visually hidden caption and column headers.", "Below 768px each value is preceded by its field name.", [TEXT, MUTED, ("Not stated", "--color-fg-subtle", "--color-bg-surface", 4.5)]),
     "content": ["Use Oggio’s field names exactly: <code>title</code>, <code>start</code>, <code>price</code>.", "Write “Not stated”, never “0” or “TBD”, for a value the source didn’t give."],
     "dos": [(block(EVENTS_TWO), "Say “Not stated”.", block(EVENTS_TWO.replace('<span class="missing">Not stated</span>', "0")), "A guessed 0 tells Oggio the event is free."),
             (block(EVENTS), "Use Oggio’s field names.", block(EVENTS.replace(">price<", ">Cost<").replace(">category<", ">Type<")), "The owner can’t match the columns with Import events.")],
     "tokens": ["--color-bg-surface", "--color-fg-muted", "--color-fg-subtle", "--color-border-default"],
     "code": '<table class="ev-table"><caption class="sr-only">First events in the file</caption>\n  <thead><tr><th scope="col">title</th>…<th scope="col">price</th></tr></thead>\n  <tbody><tr><td data-label="Title"><b>Toddler time</b></td>…<td data-label="Price"><span class="missing">Not stated</span></td></tr></tbody>\n</table>',
     "classes": [(".ev-table", "The table, stacked below 768px."), (".missing", "A value the source didn’t state.")],
     "sources": ["pages/run/default", "pages/run/long"]},

    {"slug": "left-out-list", "name": "Left-out list", "native": "<code>&lt;ul&gt;</code>",
     "lead": "Why items read from a source were not written, with a count for each reason.",
     "overview": "<p>Use beside the event table on a run page. The reasons are the ones in L2-050, always in the same order, zeros included.</p>",
     "anatomy": (block(LEFT, "20rem"), [("Reason", "Plain words."), ("Count", "Tabular figures, right-aligned.")]),
     "variants": [("A run", block(LEFT, "20rem"), "")], "sizes": None, "states": None, "responsive": ["The same at every width."],
     "theming": "Text only.", "themes": block(LEFT, "20rem"),
     "a11y": a11y("A list.", "Each item pairs its reason and its count in reading order.", [TEXT]),
     "content": ["Reasons, in order: Ended already, Undated, Out of scope, Outside the area, Duplicate in this file."],
     "dos": [(block(LEFT, "20rem"), "Show zeros.", block(LEFT.replace("<li><span>Outside the area</span><b>0</b></li><li><span>Duplicate in this file</span><b>0</b></li>", ""), "20rem"), "A missing reason looks like it wasn’t checked."),
             (block(LEFT, "20rem"), "Use plain reasons.", block(LEFT.replace("Out of scope (ages 4 and up)", "OOS"), "20rem"), "Codes need a glossary.")],
     "tokens": ["--color-fg-default"], "code": '<ul class="left-out"><li><span>Undated</span><b>4</b></li></ul>',
     "classes": [(".left-out", "The list.")], "sources": ["pages/run/default"]},

    {"slug": "generation-steps", "name": "Generation steps", "native": "<code>&lt;ul&gt;</code>",
     "lead": "The steps of generating and testing an adapter, each marked done, now, waiting or failed.",
     "overview": "<p>Use in the Generate adapter dialog. It updates live; the owner can close the dialog and the work carries on.</p>",
     "anatomy": (block(STEPS_NOW, "24rem"), [("Icon", "Check, clock, chevron or cross."), ("Step", "What the agent does, as a verb phrase.")]),
     "variants": [("In progress", block(STEPS_NOW, "24rem"), ""), ("Failed", block(STEPS_FAIL, "24rem"), "The failed step is in danger colour and says so in its icon.")],
     "sizes": None,
     "states": [("Step", [("Done", block(f'<ul class="steps-live"><li data-step="done">{_I("check")}Write the adapter</li></ul>')),
                          ("Now", block(f'<ul class="steps-live"><li data-step="now">{_I("clock")}Run the test</li></ul>')),
                          ("Waiting", block(f'<ul class="steps-live"><li data-step="wait">{_I("chevron-right")}Run the test</li></ul>')),
                          ("Failed", block(f'<ul class="steps-live"><li data-step="failed">{_I("x")}Run the test</li></ul>'))])],
     "responsive": ["The same at every width."], "theming": "Done uses the success colour, failed the danger colour, waiting the subtle colour.", "themes": block(STEPS_NOW, "24rem"),
     "a11y": a11y("A list inside a polite live region, so each change is announced.", "Every step’s state is in its icon and weight as well as its colour; the dialog text also says the result.",
                  [("Done", "--color-success-fg", "--color-bg-surface-raised", 4.5), ("Waiting", "--color-fg-subtle", "--color-bg-surface-raised", 4.5), ("Failed", "--color-danger-fg", "--color-bg-surface-raised", 4.5)]),
     "content": ["Steps start with a verb: “Record a fixture…”, “Run the test”."],
     "dos": [(block(STEPS_FAIL, "24rem"), "Mark the step that failed.", block(STEPS_FAIL.replace('data-step="failed"', 'data-step="wait"'), "24rem"), "The owner can’t tell where it stopped.")],
     "tokens": ["--color-success-fg", "--color-danger-fg", "--color-fg-subtle"], "code": '<ul class="steps-live" aria-live="polite">\n  <li data-step="done"><svg …/>Write the adapter</li>\n  <li data-step="now"><svg …/>Run the test</li>\n</ul>',
     "classes": [(".steps-live", "The list."), ('li[data-step="done|now|wait|failed"]', "Step state.")], "sources": ["dialogs/generate-adapter/busy", "dialogs/generate-adapter/failed", "dialogs/generate-adapter/success"]},

    {"slug": "sample-list", "name": "Sample and quote", "native": "<code>&lt;ul&gt;</code> and <code>&lt;p&gt;</code>",
     "lead": "A candidate’s sample items and the sentence of its terms the agent judged, shown as text.",
     "overview": "<p>Use in the source drawer for a candidate awaiting review, so the owner can decide without opening the site.</p>",
     "anatomy": (block(SAMPLE + QUOTE, "24rem"), [("Item", "Title, then when and where in a caption."), ("Quote", "The terms sentence, with a rule on its left.")]),
     "variants": [("Sample", block(SAMPLE, "24rem"), ""), ("Quote", block(QUOTE, "24rem"), "")], "sizes": None, "states": None, "responsive": ["The same at every width; the drawer fills the screen below 640px."],
     "theming": "Items sit on the subtle surface; the quote is muted.", "themes": block(SAMPLE, "24rem"),
     "a11y": a11y("A list and a paragraph.", "Text from the source is shown as plain text, never as HTML (L2-052).", [SUBTLE, ("Quote", "--color-fg-muted", "--color-bg-surface-raised", 4.5)]),
     "content": ["Quote one sentence at most.", "Say what the quote means for the decision in the next line."],
     "dos": [(block(QUOTE, "24rem"), "Quote one sentence.", block('<p class="quote">“Content on this site may not be reproduced without permission. All rights reserved. Links to third-party sites are provided for convenience only and do not constitute endorsement. We may change these terms at any time.”</p>', "24rem"), "A wall of terms hides the sentence that matters.")],
     "tokens": ["--color-bg-subtle", "--color-fg-muted", "--color-border-strong"], "code": '<ul class="sample-list"><li>Breastfeeding basics<small>Sat Jan 17, 10:00 a.m.</small></li></ul>\n<p class="quote">“…”</p>',
     "classes": [(".sample-list", "Sample items."), (".quote", "A quoted sentence.")], "sources": ["dialogs/source-drawer/proposed"]},

    {"slug": "settings-form", "name": "Settings form", "native": "<code>&lt;form&gt;</code> with <code>&lt;fieldset&gt;</code>",
     "lead": "One column of grouped fields on surfaces, with a save button and a saved note at the end.",
     "overview": '<p>Use for Settings. Each group is a fieldset with a legend; fields are standard <a href="form-field.html">form fields</a>.</p>',
     "anatomy": (block(f'<div class="form-col">{FIELDSET}</div>', "36rem"), [("Legend", "The group’s name."), ("Fields", "Label, input, help and error."), ("Actions", "Save, then the saved note.")]),
     "variants": [("Group", block(f'<div class="form-col">{FIELDSET}</div>', "36rem"), ""), ("Saved", block(f'<div class="form-col"><div class="form-actions"><button type="submit" class="btn btn--primary">Save settings</button>{SAVED}</div></div>', "36rem"), "")],
     "sizes": None,
     "states": [("Group", [("Default", block(f'<div class="form-col">{FIELDSET}</div>', "24rem")), ("Invalid", block(f'<div class="form-col">{FIELDSET_BAD}</div>', "24rem"))])],
     "responsive": ["One column at every width, at most 40rem wide.", "The save button sits at the end of the form."],
     "theming": "Fieldsets are surfaces with a hairline; errors use the danger role.", "themes": block(f'<div class="form-col">{FIELDSET}</div>', "24rem"),
     "a11y": a11y("A form with fieldsets and legends; invalid fields carry <code>aria-invalid</code> and <code>aria-describedby</code>, and a summary at the top links to them.", "Every input has a visible label; help and errors are connected by <code>aria-describedby</code>.",
                  [TEXT, MUTED, ("Error", "--color-danger-fg", "--color-bg-surface", 4.5), RING], keys=[("<kbd>Tab</kbd>", "Moves through fields in order."), ("<kbd>Enter</kbd>", "Submits the form from a text field.")], focus="Fields use the shared focus ring; on a failed save, focus moves to the error summary."),
     "content": ["Labels say the unit: “Time between requests to one site, in seconds”.", "Errors start with what to do: “Enter at least 1 second.”"],
     "dos": [(block(f'<div class="form-col">{FIELDSET_BAD}</div>', "24rem"), "Say how to fix it.", block(f'<div class="form-col">{FIELDSET_BAD.replace("Enter an email address or a web address, like you@example.com or https://example.com.", "Invalid value.")}</div>', "24rem"), "“Invalid” leaves the owner guessing.")],
     "tokens": ["--color-bg-surface", "--color-border-default", "--color-danger-fg", "--color-success-fg", "--radius-xl"], "code": '<form class="form-col" novalidate>\n  <fieldset><legend>Requests</legend>\n    <div class="field">…</div>\n  </fieldset>\n  <div class="form-actions"><button type="submit" class="btn btn--primary">Save settings</button></div>\n</form>',
     "classes": [(".form-col", "The column."), (".saved-note", "The saved confirmation.")], "sources": ["pages/settings/default", "pages/settings/invalid", "pages/settings/success"]},

    {"slug": "profile-lists", "name": "Category list and chips", "native": "<code>&lt;ol&gt;</code> and <code>&lt;ul&gt;</code>",
     "lead": "A profile’s ordered categories with descriptions, and short values such as municipalities as chips.",
     "overview": "<p>Use on a profile page. The category list is numbered because order decides an event’s category (L2-039).</p>",
     "anatomy": (block(CATS, "32rem"), [("Number", "Its order."), ("Name", "The category."), ("Description", "What it includes.")]),
     "variants": [("Categories", block(CATS, "32rem"), ""), ("Chips", block(CHIPS, "32rem"), "Municipalities and seed queries."), ("Facts", block(FACTS, "32rem"), "Label and value pairs."), ("Boxes", block(BOX + BOX_QUIET, "24rem"), "<code>.box</code> and <code>.box--quiet</code> group a block inside a page.")],
     "sizes": None, "states": None, "responsive": ["Facts sit in one column below 576px and two from 576px."],
     "theming": "Items and chips sit on the subtle surface.", "themes": block(CATS, "32rem"),
     "a11y": a11y("An ordered list, a list and a description list.", "Order is in the markup, not only in the numbers.", [SUBTLE, ("Caption on subtle", "--color-fg-muted", "--color-bg-subtle", 4.5)]),
     "content": ["Category names in sentence case.", "Chips are values, not actions; they aren’t buttons."],
     "dos": [(block(CHIPS, "32rem"), "Keep chips as text.", block('<div class="cluster"><button type="button" class="btn btn--sm">Mississauga</button><button type="button" class="btn btn--sm">Toronto</button></div>', "32rem"), "Buttons promise an action that doesn’t exist.")],
     "tokens": ["--color-bg-subtle", "--color-fg-muted", "--radius-lg", "--radius-full", "--color-bg-surface"], "code": '<ol class="cat-list"><li><b>Health care</b><small>Scheduled clinics only</small></li></ol>\n<ul class="chips-inline"><li>Mississauga</li></ul>',
     "classes": [(".cat-list", "Numbered categories."), (".chips-inline", "Value chips."), (".facts", "Label and value pairs."), (".box, .box--quiet", "Blocks.")], "sources": ["pages/profile/default", "pages/campaign/default"]},
]

# ── Source manager specimens (L2-063 to L2-076) ────────────────────────────
_ROW = M.mrow("src_0001")
_ROW_FAIL = M.mrow("src_0009")
_ROW_PRIVATE = M.mrow("src_0013")
_ROW_MATCHED = M.mrow("src_0004", matched="Matched in note")
_ROW_HIT = M.mrow("src_0014", hit="breastfeeding")
_TABLE = lambda rows: f'<section class="src-list" aria-label="Sources"><div class="src-table">{M.HEADS_PICK}{rows}</div></section>'
_MARKS = M.src_marks("Mississauga Library · events", M.MARKS["src_0001"])
_MARKS_ALL = M.src_marks("Credit Valley stroller walks", (False, 60, True, "Private", ["peel"], ["Needs troubleshooting", "Failing for 9 days"], "Matched in note"))
_MARKS_NONE = M.src_marks("Trillium Health · prenatal classes", M.MARKS["src_0005"])
CHIPS_TWO = '<div class="sm-chips"><ul aria-label="Filters in use">' + M.chip("Tag is #peel") + M.chip("Visibility is Public") + '</ul><button type="button" class="btn btn--sm btn--ghost">Add filter</button><button type="button" class="btn btn--sm btn--ghost">Clear all</button><p class="sm-matching" aria-live="polite">11 of 148 sources match</p></div>'
CHIPS_NONE = '<div class="sm-chips"><button type="button" class="btn btn--sm btn--ghost">Add filter</button><p class="sm-matching" aria-live="polite">148 of 148 sources match</p></div>'
CHIP_NOT = '<div class="sm-chips"><ul aria-label="Filters in use">' + M.chip("Visibility is not Private") + '</ul></div>'
CHIP_ANY = '<div class="sm-chips"><ul aria-label="Filters in use">' + M.chip("Health is Failing or Needs attention") + M.chip("Score at least 60", False) + '</ul></div>'
BULK_TWO = M.bulk_bar(2, matching=21)
BULK_ALL = M.bulk_bar(148, every=True)
BULK_BUSY = M.bulk_bar(148, every=True, busy=True)
FAILURE = ('<div class="sm-failure" role="alert"><p><b>Approved 2 of 3 sources.</b> These could not change, and the others did:</p>'
           '<ul><li>GTA Baby &amp; Kids Show: Its terms forbid automated access, so it can’t be approved.</li></ul>'
           '<button type="button" class="btn btn--sm btn--ghost">Dismiss</button></div>')
PANEL = M.side_panel("Awaiting review")
PANEL_MOVING = M.side_panel(None, True)
MOVING = '<p class="sm-moving" role="status" style="position: static; transform: none; width: auto;">Moving 2 sources. Drop on a collection to add them, or on a visibility or review state to change them. A view is a filter, so it doesn’t take sources. Esc cancels, or use Move to… from the keyboard.</p>'
_G = lambda name, summary, opened=False, inner="": (f'<li><button type="button" class="sm-group" aria-expanded="{"true" if opened else "false"}">{M.Is("chevron-left" if opened else "chevron-right")}'
                                                     f'<span><b>{name}</b>, {summary}</span></button>{inner}</li>')
GROUPS = ('<div class="sm-groups"><ul class="sm-group-list">' + _G("Public", "97 sources · average score 71 · 6 need attention") +
          _G("Private", "12 sources · average score 64", True, _TABLE(_ROW_PRIVATE)) + _G("Not decided", "39 sources · not scored · 1 needs attention") + '</ul></div>')
GROUP_ONE = '<div class="sm-groups"><ul class="sm-group-list">' + _G("Public", "97 sources · average score 71 · 6 need attention") + '</ul></div>'
GROUP_OPEN = '<div class="sm-groups"><ul class="sm-group-list">' + _G("Private", "12 sources · average score 64", True) + '</ul></div>'
GROUP_NESTED = ('<div class="sm-groups"><ul class="sm-group-list">' + _G(M.PROFILE, "148 sources · average score 68 · 7 need attention", True,
                '<ul class="sm-group-list">' + _G("Working", "82 sources · average score 79") + _G("Needs attention", "7 sources · average score 38 · 7 need attention") + '</ul>') + '</ul></div>')
GROUP_TARGET = '<div class="sm-groups"><ul class="sm-group-list"><li class="sm-target">' + _G("Private", "12 sources · average score 64")[4:] + '</ul></div>'
OVERVIEW = M.overview()
WIDEN = ('<div class="src-none sm-none" role="status"><h2>No sources match this view</h2><p>Each filter on its own matches some sources. Remove one to widen the view.</p>'
         '<ul aria-label="Ways to widen this view"><li><span>Visibility is Private alone matches 12 sources</span><button type="button" class="btn btn--sm">Remove<span class="sr-only"> Visibility is Private</span></button></li>'
         '<li><span>Tag is #peel alone matches 11 sources</span><button type="button" class="btn btn--sm">Remove<span class="sr-only"> Tag is #peel</span></button></li></ul></div>')

SM_COMPONENTS = [
    {"slug": "source-marks", "name": "Source marks", "native": "<code>&lt;div&gt;</code> with a toggle <code>&lt;button&gt;</code>",
     "lead": "The owner’s marks under a source row: favourite, score, visibility in words, flags, tags and where a search matched.",
     "overview": "<p>Use under the facts of a source row, in every list, group and collection of the Sources screen (L2-063, L2-064, L2-072, L2-074). The owner chooses which of score, visibility and tags show with Fields; the favourite and the flags always show. Discovery, jobs and campaigns never change these marks.</p>",
     "anatomy": (block(_MARKS_ALL), [("Favourite", "A toggle star; filled and warm when on."), ("Score", "A bar out of 100 and the number in words, “set by you” when the owner set it."),
                                     ("Visibility", "“Public”, “Private” or “Visibility not decided”, always in words."), ("Flags", "“Needs troubleshooting” and “Failing for 9 days”, in the danger colours."),
                                     ("Tags", "Each with its #."), ("Matched in", "Which hidden field a search matched, such as “Matched in note”.")]),
     "variants": [("On a row", block(_TABLE(_ROW)), "A favourite, scored, public source with two tags."),
                  ("Failing", block(_TABLE(_ROW_FAIL)), "Flags join the marks when a source is flagged or has needed attention for 7 days or more."),
                  ("Private", block(_TABLE(_ROW_PRIVATE)), "Private shows in the warning colours and in words (L2-074)."),
                  ("Search words marked", block(_TABLE(_ROW_HIT)), "The words a search matched are marked in the name and the address."),
                  ("Matched in a hidden field", block(_TABLE(_ROW_MATCHED)), "The search found the words in the source’s note, which the row doesn’t show."),
                  ("Not scored", block(_MARKS_NONE), "No finished run in 30 days: the bar is empty and says “Not scored”.")],
     "sizes": ("One size. In dense rows (<code>.src-list--dense</code>) the row is tighter; the marks keep their size.", block(_MARKS)),
     "states": [("Favourite", [("Off", block(M.src_marks("Brampton Library · events", M.MARKS["src_0010"], ()))), ("On", block(M.src_marks("Mississauga Library · events", M.MARKS["src_0001"], ())))])],
     "responsive": ["Below 55.5rem of list width the marks wrap under the facts.", "From 55.5rem they take their own line under the source name, across the fact columns."],
     "theming": "Labels use the subtle surface; Private uses the warning pair, flags the danger pair, tags the accent text. The star is <code>--color-warning-icon</code> in both themes.", "themes": block(_MARKS_ALL),
     "a11y": a11y("Plain text, and one toggle button with <code>aria-pressed</code> for the favourite.", "The star is named “Add … to favourites” or “Remove … from favourites”. The score bar is hidden; the number says the score. Visibility and flags are words, never colour alone.",
                  [SUBTLE, DANGER, ("Private label", "--color-warning-fg", "--color-warning-bg", 4.5), ("Tag", "--color-fg-accent", "--color-bg-surface", 4.5),
                   ("Favourite star", "--color-warning-icon", "--color-bg-surface", 3), ("Marked search words", "--color-fg-default", "--color-warning-bg", 4.5), ("Score fill on its track", "--color-brand-accent", "--color-bg-subtle", 3)],
                  keys=[("<kbd>Tab</kbd>", "Moves to the star."), ("<kbd>Enter</kbd> / <kbd>Space</kbd>", "Toggles the favourite."), ("<kbd>f</kbd>", "On the Sources screen, toggles the favourite of the focused row.")]),
     "content": ["“Score 92”, “Score 60, set by you”, “Not scored”.", "“Visibility not decided”, never “Unknown”.", "Tags are written as their owner wrote them, with a #.", "“Failing for 9 days”, from 7 days on."],
     "dos": [(block(M.src_marks("OntarioKids events API", (False, None, False, "Private", [], [], None))), "Say Private in words.",
              block('<div class="src-marks"><span class="src-vis" data-vis="Private" aria-hidden="true">&nbsp;&nbsp;</span></div>'), "A coloured dot alone relies on colour.")],
     "tokens": ["--color-warning-icon", "--color-warning-bg", "--color-warning-fg", "--color-danger-bg", "--color-danger-fg", "--color-bg-subtle", "--color-fg-accent", "--color-brand-accent", "--radius-full"],
     "code": '<div class="src-marks">\n  <button type="button" class="src-fav" aria-pressed="true" aria-label="Remove Mississauga Library · events from favourites">…</button>\n  <span class="src-score"><span class="src-score__bar" aria-hidden="true"><span style="inline-size: 92%"></span></span>Score 92</span>\n  <span class="src-vis" data-vis="Public">Public</span>\n  <span class="src-flag">Needs troubleshooting</span>\n  <span class="src-tag">#peel</span>\n  <span class="src-matched">Matched in note</span>\n</div>',
     "classes": [(".src-marks", "The line of marks."), (".src-fav", "The favourite toggle."), ('.src-fav[aria-pressed="true"]', "A favourite."), (".src-score, .src-score__bar", "The score and its bar."),
                 (".src-vis", "Visibility in words."), ('.src-vis[data-vis="Private"]', "Private, in the warning pair."), (".src-flag", "A troubleshooting or failing flag."), (".src-tag", "A tag."),
                 (".src-matched", "Where a search matched, when the row doesn’t show that field."), (".src-name mark", "The words a search matched, in the name and the address."), (".src-row--focused", "The row J and K have reached."), (".src-list--dense", "Dense rows.")],
     "sources": ["pages/sources/default", "pages/sources/searched", "pages/sources/dense"]},

    {"slug": "filter-chips", "name": "Filter chips", "native": "<code>&lt;li&gt;</code> with <code>&lt;button&gt;</code>s",
     "lead": "Each filter in use as a chip that removes it or turns it into “is not”, with Add filter, Clear all and how many sources match.",
     "overview": "<p>Use under the filter menus of the Sources screen (L2-066). A chip reads as a sentence: “Visibility is Public”. Values of one filter join with “or”; separate filters all apply. A range, such as a score, can’t be turned into “is not”.</p>",
     "anatomy": (block(CHIPS_TWO), [("Chip", "The filter as a sentence."), ("not", "Turns the chip into “is not”."), ("Remove", "An ×, named “Remove filter …”."),
                                    ("Add filter", "Opens the Add a filter dialog."), ("Clear all", "Shown once a chip is."), ("Count", "“11 of 148 sources match”, announced as it changes.")]),
     "variants": [("No filters", block(CHIPS_NONE), "Only Add filter and the count."), ("Two filters", block(CHIPS_TWO), "Every source must match both."),
                  ("Is not", block(CHIP_NOT), "Leaves out the sources that have the value."), ("Any of, and a range", block(CHIP_ANY), "Two values of one filter, and a range with no “not”.")],
     "sizes": None, "states": [("Chip", [("Default", block(CHIP_NOT)), ("With a range", block('<div class="sm-chips"><ul aria-label="Filters in use">' + M.chip("Score at least 60", False) + '</ul></div>'))])],
     "responsive": ["Chips wrap; the count moves to the end of the last line.", "At 320px each chip may take a line of its own."],
     "theming": "Chips are the accent wash with accent text in both themes; their buttons darken the wash on hover.", "themes": block(CHIPS_TWO),
     "a11y": a11y("A list named “Filters in use”; each chip holds up to two buttons.", "Each button is named in full: “Turn Visibility is Public into is not”, “Remove filter Visibility is Public”. The count is a polite live region.",
                  [("Chip text", "--color-fg-accent", "--color-accent-subtle", 4.5), ("Chip text, button hovered", "--color-fg-accent", "--color-accent-subtle-hover", 4.5), MUTED], keys=LINK_KEYS,
                  touch="Each chip button is at least 28px, inside a 32px chip; Add filter and Clear all are small buttons."),
     "content": ["Write the filter as a sentence: field, “is” or “is not”, values.", "Join values with “or”, and with “nor” after “is not”.", "“11 of 148 sources match”."],
     "dos": [(block(CHIP_NOT), "Write the whole sentence.", block('<div class="sm-chips"><ul aria-label="Filters in use"><li class="sm-chip">!private<button type="button" aria-label="Remove filter">×</button></li></ul></div>'), "Address syntax means nothing to the owner.")],
     "tokens": ["--color-accent-subtle", "--color-accent-subtle-hover", "--color-fg-accent", "--color-fg-muted", "--radius-full"],
     "code": '<div class="sm-chips">\n  <ul aria-label="Filters in use">\n    <li class="sm-chip">Visibility is Public\n      <button type="button" aria-label="Turn Visibility is Public into is not">not</button>\n      <button type="button" aria-label="Remove filter Visibility is Public">…</button>\n    </li>\n  </ul>\n  <button type="button" class="btn btn--sm btn--ghost">Add filter</button>\n  <button type="button" class="btn btn--sm btn--ghost">Clear all</button>\n  <p class="sm-matching" aria-live="polite">11 of 148 sources match</p>\n</div>',
     "classes": [(".sm-tools", "Menus, chips and view controls, stacked."), (".sm-chips", "The chips row."), (".sm-chip", "One chip."), (".sm-matching", "The count."), (".sm-view", "Group, Sort, Fields, density and Shortcuts."), (".sm-density", "Comfortable or Dense.")],
     "sources": ["pages/sources/filtered", "pages/sources/widen", "dialogs/add-filter/default"]},

    {"slug": "bulk-action-bar", "name": "Bulk action bar", "native": "<code>&lt;div role=\"toolbar\"&gt;</code>",
     "lead": "What can be done to the selected sources, with how many are selected and a way to select every match.",
     "overview": "<p>Use once on the Sources screen, while any source is selected (L2-070). It sticks to the bottom of the screen. Reject, Retire, and any action on more than 50 sources ask first; a partly failed action lists each source that could not change with the reason.</p>",
     "anatomy": (block(BULK_TWO), [("Count", "“2 selected”, or “148 selected, every source that matches”."), ("Select all matching", "Takes in the sources on other pages."),
                                   ("Actions", "Approve, Reject, Retire, Move to…, Tag, Visibility, Favourite, Flag, Run now, Compare and More."), ("Clear selection", "Empties it; so does Esc.")]),
     "variants": [("Some selected", block(BULK_TWO), "Compare shows for 2 to 4 sources."), ("Every match", block(BULK_ALL), "The count says it is every match, not only this page."),
                  ("Partly failed", block(FAILURE), "An alert after the bar: what changed, then each source that didn’t and why.")],
     "sizes": None, "states": [("Bar", [("Ready", block(BULK_TWO)), ("Working", block(BULK_BUSY))])],
     "responsive": ["Actions wrap onto as many lines as they need.", "Below 768px the bar sits above the bottom bar."],
     "theming": "The inverse surface in both themes: ink in light, paper in dark. Buttons keep their own styles on it.", "themes": block(BULK_TWO),
     "a11y": a11y("A toolbar named “Act on the selected sources”. Menus are menu buttons. The count is a polite live region; the partly failed list is an alert.",
                  "Every action is a button with words and an icon. Esc clears the selection.", [("Bar text", "--color-fg-inverse", "--color-bg-inverse", 4.5), DANGER],
                  keys=LINK_KEYS + [("<kbd>Esc</kbd>", "Clears the selection.")]),
     "content": ["Name actions with a verb: “Approve”, “Run now”.", "Confirmations repeat the count: “Reject 2 sources?”, “Set 148 sources to private?”.", "A failure names the source and the rule it broke."],
     "dos": [(block(BULK_ALL), "Say when every match is selected.", block(BULK_ALL.replace(", every source that matches", "")), "148 looks like the rows on screen.")],
     "tokens": ["--color-bg-inverse", "--color-fg-inverse", "--color-danger-bg", "--color-danger-fg", "--shadow-3", "--radius-xl", "--z-sticky"],
     "code": '<div class="sm-bulk" role="toolbar" aria-label="Act on the selected sources">\n  <p aria-live="polite"><b>2</b> selected <button type="button" class="btn btn--link">Select all 21 matching</button></p>\n  <div class="sm-bulk__actions">\n    <button type="button" class="btn btn--sm">Approve</button> …\n  </div>\n</div>',
     "classes": [(".sm-bulk", "The bar."), (".sm-bulk__actions", "Its buttons, wrapping."), (".sm-failure", "The partly failed alert.")],
     "sources": ["pages/sources/selected", "pages/sources/all-matching", "pages/sources/partly-failed"]},

    {"slug": "views-panel", "name": "Views and collections panel", "native": "<code>&lt;nav&gt;</code> and <code>&lt;section&gt;</code>",
     "lead": "Saved views and the owner’s collections beside the list, with counts, options and the drop targets of a drag.",
     "overview": "<p>Use once, beside the list of the Sources screen; it stays in view as the list scrolls from 992px (L2-068, L2-069, L2-071). Built-in views come first and can’t be renamed or deleted. While sources are dragged, collections take them and a “Drop to change” panel offers visibility and review states.</p>",
     "anatomy": (block(PANEL, "16rem"), [("Views", "A navigation list; the open view is the current page."), ("Count", "How many sources each holds."), ("Options", "⋯ opens Rename, Move up, Move down and Delete."),
                                         ("Collections", "With a + to create one.")]),
     "variants": [("At rest", block(PANEL, "16rem"), "“Awaiting review” is open."), ("While dragging", block(PANEL_MOVING, "16rem"), "Collections and the drop panel are outlined targets."),
                  ("The drag message", block(MOVING), "Says how many move, where they can go and what a view does with them.")],
     "sizes": None, "states": [("Item", [("Default", block('<div class="sm-panel"><ul><li><a href="#">Failing<span class="sm-count">9</span></a></li></ul></div>', "14rem")),
                                         ("Current", block('<div class="sm-panel"><ul><li><a href="#" aria-current="page">Failing<span class="sm-count">9</span></a></li></ul></div>', "14rem")),
                                         ("Drop target", block('<div class="sm-panel"><ul><li class="sm-target"><a href="#">Ready for Oggio<span class="sm-count">41</span></a></li></ul></div>', "14rem"))])],
     "responsive": ["From 992px a 14rem column beside the list, sticky.", "Below 992px it sits above the list, full width."],
     "theming": "Plain text on the canvas; the current item uses the rail’s current fill; targets use the accent wash with a dashed accent outline.", "themes": block(PANEL_MOVING, "16rem"),
     "a11y": a11y("Views are a navigation landmark named “Views”; collections a region. Options are menu buttons named “Options for …”.", "Alt+↑ and Alt+↓ move a custom view or a collection; Move to… does everything a drag does. The drag message is a status.",
                  [TEXT, MUTED, ("Current item", "--color-fg-default", "--color-bg-nav-current", 4.5), ("Drop target text", "--color-fg-default", "--color-accent-subtle", 4.5)],
                  keys=LINK_KEYS + [("<kbd>Alt</kbd> + <kbd>↑</kbd> <kbd>↓</kbd>", "Moves a custom view or a collection."), ("<kbd>Esc</kbd>", "Stops a drag.")]),
     "content": ["Name views by what they show: “Peel libraries by score”.", "“No collections yet. A collection keeps sources by hand, in your order.”", "Drop targets start with a verb: “Make private”."],
     "dos": [(block(MOVING), "Say what a drop will do.", block(MOVING.split(".")[0] + '.</p>'), "Leaves the owner guessing which places take sources.")],
     "tokens": ["--color-bg-nav-current", "--color-accent-subtle", "--color-brand-accent", "--color-info-bg", "--color-info-fg", "--radius-md"],
     "code": '<aside class="sm-side">\n  <nav class="sm-panel" aria-label="Views"><h2 class="sm-label">Views</h2>\n    <ul><li><a href="/sources?favourite=true">Favourites<span class="sm-count">12</span></a></li></ul>\n  </nav>\n  <section class="sm-panel sm-drops" aria-label="Drop to change">\n    <p class="sm-label">Drop to change</p><ul><li class="sm-target">Make private</li></ul>\n  </section>\n</aside>',
     "classes": [(".sm-layout", "The panel beside the main column."), (".sm-side", "The panel column."), (".sm-panel", "One list."), (".sm-count", "A count."), (".sm-options", "The ⋯ menu."),
                 (".sm-target", "A place that takes a drop."), (".sm-drops", "The Drop to change panel."), (".sm-moving", "The drag message."), (".sm-changed", "“You changed what … shows”.")],
     "sources": ["pages/sources/default", "pages/sources/dragging", "dialogs/new-collection/default"]},

    {"slug": "group-header", "name": "Group header", "native": "<code>&lt;button aria-expanded&gt;</code>",
     "lead": "A group of sources, named with how many it holds, their average score and how many need attention, that opens to list them.",
     "overview": "<p>Use when the Sources list is grouped (L2-067). Groups open one at a time or all at once; an open group lists its sources 50 at a time. A second grouping nests one level. While dragging, a group by visibility, state, tag or collection takes the sources dropped on it.</p>",
     "anatomy": (block(GROUP_ONE), [("Chevron", "Right when closed, down when open."), ("Name", "The group’s value in words."), ("Summary", "Sources, average score, and how many need attention.")]),
     "variants": [("Groups, one open", block(GROUPS), "Grouped by visibility."), ("Nested", block(GROUP_NESTED), "Topic, then health.")],
     "sizes": None, "states": [("Header", [("Closed", block(GROUP_ONE)), ("Open", block(GROUP_OPEN)), ("Drop target", block(GROUP_TARGET))])],
     "responsive": ["Full width at every size.", "Nested groups indent by 24px."],
     "theming": "The subtle surface with muted text and a default-colour name, in both themes.", "themes": block(GROUP_ONE),
     "a11y": a11y("A disclosure button with <code>aria-expanded</code>; the open group’s list follows it.", "The button reads its name and summary, such as “Private, 12 sources · average score 64”.",
                  [("Group name", "--color-fg-default", "--color-bg-subtle", 4.5), ("Group summary", "--color-fg-muted", "--color-bg-subtle", 4.5)],
                  keys=[("<kbd>Enter</kbd> / <kbd>Space</kbd>", "Opens or closes the group.")], touch="At least 44px tall."),
     "content": ["“12 sources · average score 64 · 1 needs attention”.", "“not scored” when no source in it has a score."],
     "dos": [(block(GROUP_ONE), "Give the count and the score.", block(GROUP_ONE.replace(", 97 sources · average score 71 · 6 need attention", "")), "A bare name doesn’t say whether it is worth opening.")],
     "tokens": ["--color-bg-subtle", "--color-fg-muted", "--color-fg-default", "--radius-lg"],
     "code": '<div class="sm-groups">\n  <ul class="sm-group-list">\n    <li><button type="button" class="sm-group" aria-expanded="false">…<span><b>Public</b>, 97 sources · average score 71 · 6 need attention</span></button></li>\n  </ul>\n</div>',
     "classes": [(".sm-groups", "Expand all, Collapse all and the groups."), (".sm-group-list", "A level of groups; nested ones indent."), (".sm-group", "The header button.")],
     "sources": ["pages/sources/grouped"]},
]

SM_PATTERN = {
    "slug": "source-manager", "name": "Source manager",
    "lead": "The Sources screen for a large catalog: overview, views and collections, search, chips, groups, marks and actions on many sources at once.",
    "overview": "<p>The owner looks after thousands of sources from one screen (L2-063 to L2-076). The overview says what the catalog holds; views and collections narrow it; chips, sort and grouping shape the list; selection and drag act on many sources at once. Every state of the screen lives in the address.</p>" + block(OVERVIEW),
    "when": "<ul><li>Use for the Sources screen only. Jobs and the dashboard keep the plain <a href=\"../components/source-list.html\">source list</a>.</li><li>Don’t use views for picking sources by hand: that is a collection.</li><li>Don’t add a filter that only one view needs; save the view instead.</li></ul>",
    "structure": "<ol><li><b>Heading</b> with Troubleshoot, Save view, Export and Start a campaign.</li><li><b>Overview</b>: counts, score bands and changes since the last visit, each a link (<code>.sm-overview</code>).</li><li><b>Panel</b>: views and collections (<a href=\"../components/views-panel.html\">views and collections panel</a>).</li><li><b>Main column</b>: Needs you, then the list with tabs, search, <a href=\"../components/filter-menus.html\">filter menus</a>, <a href=\"../components/filter-chips.html\">filter chips</a>, Group, Sort, Fields, density and Shortcuts.</li><li><b>Rows</b> with <a href=\"../components/source-marks.html\">source marks</a>, or <a href=\"../components/group-header.html\">groups</a>.</li><li><b>Bulk action bar</b> while anything is selected (<a href=\"../components/bulk-action-bar.html\">bulk action bar</a>).</li></ol>",
    "states": "<p>Each state has a mock: default, loading, empty, error, no results, searched, filtered, no match, widen, selected, every match selected, busy, partly failed, grouped, dragging and dense.</p>" + block(WIDEN) + "<p>A view that matches nothing names each filter and how many sources it alone would match, with a way to remove it.</p>",
    "responsive": "<ul><li>From 992px the panel is a 14rem sticky column beside the list, and the overview takes three columns.</li><li>Below 992px the overview, panel and list stack.</li><li>Below 768px the bulk bar and the drag message sit above the bottom bar.</li><li>At 320px chips, menus and actions wrap; nothing scrolls sideways but the comparison table.</li></ul>",
    "accessibility": "<ul><li>Keys: <kbd>/</kbd> search, <kbd>j</kbd> <kbd>k</kbd> move, <kbd>x</kbd> select, <kbd>Enter</kbd> open, <kbd>f</kbd> favourite, <kbd>t</kbd> flag, <kbd>?</kbd> shortcuts, <kbd>Esc</kbd> clear or stop a drag. None fires while typing.</li><li>Every drag has a keyboard way: Move to… and Alt+arrows.</li><li>Counts, the match count and the drag message are polite live regions; a partly failed action is an alert.</li><li>Private, flags and health are words, never colour alone.</li></ul>",
    "content": "<ul><li>Counts are sentences: “11 of 148 sources match”, “2 selected”.</li><li>Confirm with the count and the verb: “Reject 2 sources?”.</li><li>“Visibility not decided”, “Not scored”, “Never run”.</li></ul>",
    "dos": [(block(CHIPS_TWO), "Show every filter in use as a chip with the match count.", block(CHIPS_NONE.replace("148 of 148", "11 of 148")), "A narrowed list with no chips hides why sources are missing.")],
    "sources": ["pages/sources/default", "pages/sources/selected", "pages/sources/grouped", "pages/sources/dragging", "pages/troubleshoot/default", "pages/compare/default"],
}
COMPONENTS.extend(SM_COMPONENTS)

# ── Tags (L2-077, L2-078) ──────────────────────────────────────────────────
_PILLS = '<div class="cluster">' + "".join(M.pill(c, c.lower()) for c in M.TAG_COLOURS) + "</div>"
_PILL = M.pill("Prenatal", "plum")
import itertools
_SW_N = itertools.count()
_SW = lambda chosen="plum", extra="": (lambda n: '<fieldset class="tag-swatches"><legend>Colour <span>· ' + chosen.capitalize() + '</span></legend>' + "".join(
    f'<label class="tag-swatch" data-colour="{c.lower()}" title="{c}"{extra if c.lower() == "sky" else ""}><input type="radio" name="ds-colour-{n}" value="{c.lower()}" aria-label="{c}"{" checked" if c.lower() == chosen else ""}>{M.I("check")}</label>'
    for c in M.TAG_COLOURS) + "</fieldset>")(next(_SW_N))
_TAGROWS = lambda names: M.tag_table("".join(M.tag_row(*t) for t in M.TAGS if t[0] in names))
_TAG_PAIRS = [(f"{c} pill", f"--color-tag-{c.lower()}-fg", f"--color-tag-{c.lower()}-bg", 4.5) for c in M.TAG_COLOURS]
TAG_COMPONENTS = [
    {"slug": "tag-pill", "name": "Tag pill", "native": "<code>&lt;span&gt;</code>",
     "lead": "One of the owner’s tags, by name, in the colour the owner gave it.",
     "overview": "<p>Use wherever a shared tag is shown by name: in Manage tags, in the tag dialog’s preview and, later, on the records that hold it (L2-077, L2-078). The colour is the owner’s choice and means nothing by itself; the name always shows.</p>",
     "anatomy": (block(_PILL), [("Fill", "The soft colour of the tag."), ("Name", "As the owner wrote it, capitals kept, in the strong colour of the tag.")]),
     "variants": [("Six colours", block(_PILLS), "Spring, Sky, Amber, Plum, Clay and Slate. A tag made by tagging a record is Slate."),
                  ("Long name", block(M.pill("Prenatal classes at hospitals and birth centres in Peel 2027", "plum"), "14rem"), "A name is cut with an ellipsis, never wrapped."),
                  ("Asked for", block('<span class="tag-pill tag-pill--sm" data-colour="plum" data-match>Prenatal</span>'), "A thin accent outline, with <code>data-match</code>, on a tag that a search in Find by tag asked for (L2-079). It comes first among the record’s tags, so the outline is not the only sign.")],
     "sizes": ("13px by default, and 11px with <code>tag-pill--sm</code> for a row that holds many.", block(f'<div class="cluster">{_PILL}{M.pill("Prenatal", "plum", True)}</div>')),
     "states": None, "responsive": ["It never grows wider than what holds it.", "The same at every width."],
     "theming": "Each colour is a pair of tokens, text on fill, with its own values in light and in dark.", "themes": block(_PILLS),
     "a11y": a11y("Text. No role of its own.", "The name is the label. The colour is never the only thing that tells two tags apart.", _TAG_PAIRS),
     "content": ["The name as the owner wrote it: “EarlyON”, not “earlyon”.", "No “#” before the name; the pill already says it is a tag."],
     "dos": [(block(_PILL), "Show the name.", block('<span class="tag-pill" data-colour="plum" style="min-width: 1.5rem;">&nbsp;</span>'), "A dot of colour alone says nothing to someone who can’t tell plum from clay."),
             (block(_PILLS), "Use the six colours.", block('<span class="tag-pill" style="background: var(--color-danger-bg); color: var(--color-danger-fg);">Prenatal</span>'), "The danger colours mean something is wrong.")],
     "tokens": [f"--color-tag-{c.lower()}-{k}" for c in M.TAG_COLOURS for k in ("bg", "fg")] + ["--radius-full", "--text-caption"],
     "code": '<span class="tag-pill" data-colour="plum">Prenatal</span>',
     "classes": [(".tag-pill", "The pill; Slate without a colour."), ('[data-colour="spring|sky|amber|plum|clay|slate"]', "Its colour."), (".tag-pill--sm", "The small size.")],
     "sources": ["pages/tags-manage/default", "pages/tags-manage/edge", "dialogs/new-tag/default"]},

    {"slug": "tag-swatches", "name": "Colour swatches", "native": "<code>&lt;fieldset&gt;</code> of <code>&lt;input type=\"radio\"&gt;</code>",
     "lead": "Chooses one of the six tag colours, with the chosen one ticked, ringed and named in words.",
     "overview": '<p>Use in the tag dialog (L2-078). It is a group of radio buttons drawn as round swatches. The preview below it shows the <a href="tag-pill.html">tag pill</a> in the chosen colour.</p>',
     "anatomy": (block(_SW()), [("Legend", "“Colour”, then the name of the chosen colour."), ("Swatch", "A 32px round target in the strong colour of the tag."), ("Tick and ring", "On the chosen swatch.")]),
     "variants": [("Plum chosen", block(_SW()), ""), ("Spring chosen", block(_SW("spring")), "A new tag starts on Spring.")],
     "sizes": None,
     "states": [("Swatch", [("Default and chosen", block(_SW("amber"))), ("Focus", block(_SW("clay", ' data-state="focus"')))])],
     "responsive": ["The swatches wrap onto a second line when six do not fit.", "Each keeps its 32px target at every width."],
     "theming": "A swatch is the tag’s text colour, so it is dark in light and light in dark; the tick is the dialog’s surface.", "themes": block(_SW()),
     "a11y": a11y("A radio group in a fieldset with a legend (WAI-ARIA radio group, with the browser’s own radio buttons).", "Each radio is named by its colour, “Plum”. The legend names the chosen colour in words too.",
                  [(f"{c} swatch on the dialog", f"--color-tag-{c.lower()}-fg", "--color-bg-surface-raised", 3) for c in M.TAG_COLOURS] + [RING],
                  keys=[("<kbd>Tab</kbd>", "Moves to the chosen swatch, then on."), ("<kbd>←</kbd> <kbd>→</kbd> <kbd>↑</kbd> <kbd>↓</kbd>", "Choose the previous or next colour."), ("<kbd>Space</kbd>", "Chooses the focused colour.")],
                  focus="The focused swatch has the shared focus ring outside its own ring.", touch="Each swatch is 32px with 12px between them, above the 24px minimum."),
     "content": ["Name colours as the design system does: Spring, Sky, Amber, Plum, Clay, Slate.", "Don’t give a colour a meaning, such as “red for broken”."],
     "dos": [(block(_SW()), "Say the chosen colour in words.", block(_SW().replace("<span>· Plum</span>", "")), "A ring alone is hard to see for some, and says nothing to a screen reader between swatches."),
             (block(_SW()), "Keep one choice always made.", block(_SW("none")), "A tag always has a colour; an empty group has no place to start.")],
     "tokens": [f"--color-tag-{c.lower()}-fg" for c in M.TAG_COLOURS] + ["--color-bg-surface-raised", "--color-fg-default", "--color-focus-ring", "--radius-full"],
     "code": '<fieldset class="tag-swatches">\n  <legend>Colour <span>· Plum</span></legend>\n  <label class="tag-swatch" data-colour="plum" title="Plum">\n    <input type="radio" name="colour" value="plum" aria-label="Plum" checked>\n    <svg class="icon" aria-hidden="true" viewBox="0 0 24 24"><path d="M20 6 9 17l-5-5"/></svg>\n  </label>\n  …\n</fieldset>',
     "classes": [(".tag-swatches", "The group."), (".tag-swatch", "One swatch around its radio button."), ('[data-colour]', "Its colour."), (".tag-preview", "The preview line under the fields."), (".tag-name-foot", "The help and the count under Name.")],
     "sources": ["dialogs/new-tag/default", "dialogs/edit-tag/default", "dialogs/new-tag/invalid"]},

    {"slug": "tag-list", "name": "Tag list", "native": "<code>&lt;div role=\"table\"&gt;</code>",
     "lead": "Every tag with its meaning, how many sources, jobs and campaigns hold it, who made it and when, and its actions.",
     "overview": '<p>Use in Manage tags (L2-078), under its tools: Find a tag, Sort and how many tags are unused. Each row shows the <a href="tag-pill.html">tag pill</a>.</p>',
     "anatomy": (block(M.tag_tools() + _TAGROWS(("Prenatal",))), [("Tools", "Find a tag with Clear, Sort, and the number unused."), ("Tag", "The pill, and its meaning or “No description”."), ("Numbers", "Sources, jobs and campaigns, each its own number."), ("Made by", "Who, and the day."), ("Actions", "Rename or edit, Merge into another tag, and Delete (L2-082).")]),
     "variants": [("Rows", block(_TAGROWS(("Prenatal", "Breastfeeding", "Twins"))), "A tag with a meaning, one without, and one nothing holds."),
                  ("Searching", block(M.tag_tools("birth") + _TAGROWS(("Prenatal", "Postpartum"))), "Clear appears once there is text."),
                  ("No match", block(M.tag_tools("swimming") + '<p class="tag-none" role="status">No tag name or description contains “swimming”.</p>'), "")],
     "sizes": None,
     "states": [("Delete", [("Rest", block(_TAGROWS(("Twins",)))), ("Hover and focus", block(_TAGROWS(("Twins",)).replace("data-danger", 'data-danger data-state="hover"')))])],
     "responsive": ["Below 768px a row stacks: the tag, then the three numbers each with its label, then who made it and the three actions.", "From 768px the labels become column headings and each row is one line of six columns.", "Find a tag takes the full width below 768px."],
     "theming": "Rows are divided by hairlines on the page; a zero is muted, not hidden.", "themes": block(_TAGROWS(("Prenatal", "Twins"))),
     "a11y": a11y("A table of rows and cells; the search is a search landmark.", "Each action names its tag: “Rename or edit Prenatal”, “Merge Prenatal into another tag”, “Delete Prenatal”, and has a tooltip with the action alone. Each number keeps its label for screen readers at every width.",
                  [("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5), ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Delete, hovered or focused", "--color-danger-fg", "--color-danger-bg", 3), RING], keys=LINK_KEYS,
                  touch="Each action is a 40px target with 4px between them."),
     "content": ["“No description”, in italics, for a tag without a meaning.", "Numbers are plain: 0, not a dash.", "The owner is “You”."],
     "dos": [(block(_TAGROWS(("Twins",))), "List a tag nothing holds, with zeros.", block('<p class="tag-none">No tags are in use.</p>'), "Hiding unused tags hides the ones the owner just made."),
             (block(_TAGROWS(("Prenatal",))), "Keep three numbers.", block(M.tag_table(M.tag_row("Prenatal", "plum", "Classes and care before birth.", "May 2").replace("<span>Sources </span><b>3</b>", "<span>Records </span><b>7</b>"))), "One total hides whether a tag is on sources or only on old job runs.")],
     "tokens": ["--color-border-default", "--color-fg-muted", "--color-fg-default", "--color-danger-bg", "--color-danger-fg", "--font-family-mono", "--text-caption", "--text-body-sm"],
     "code": '<div class="tag-table" role="table" aria-label="Tags">\n  <div role="row" class="tag-heads"><span role="columnheader">Tag</span>…</div>\n  <div role="row" class="tag-row">\n    <div role="cell" class="tag-row__tag"><span class="tag-pill" data-colour="plum">Prenatal</span><p>Classes and care before birth.</p></div>\n    <span role="cell" class="tag-count"><span>Sources </span><b>3</b></span>\n    …\n    <span role="cell" class="tag-row__by">You · May 2</span>\n    <span role="cell" class="tag-row__acts"><button type="button" class="btn btn--ghost btn--icon" aria-label="Rename or edit Prenatal" title="Rename or edit">…</button>\n      <button type="button" class="btn btn--ghost btn--icon" aria-label="Merge Prenatal into another tag" title="Merge into another tag">…</button>\n      <button type="button" class="btn btn--ghost btn--icon" data-danger aria-label="Delete Prenatal" title="Delete">…</button></span>\n  </div>\n</div>',
     "classes": [(".tag-tools", "Find a tag, Sort and the unused count."), (".tag-table, .tag-heads, .tag-row", "The list, its headings and a row."), (".tag-count", "One number with its label; <code>data-zero</code> mutes a zero."), (".tag-row__acts", "The row’s actions; <code>data-danger</code> on Delete turns it to the danger pair on hover and focus."), (".tag-none", "The line when a search finds nothing."), (".tag-lock, .tag-tabs", "The lock line and the tabs under the Tags heading.")],
     "sources": ["pages/tags-manage/default", "pages/tags-manage/searched", "pages/tags-manage/no-results", "pages/tags-manage/edge"]},
]
COMPONENTS.extend(TAG_COMPONENTS)

# ── Merge and delete a tag (L2-082) ────────────────────────────────────────
_MERGE = lambda name="Drop-ins", into="Drop-in": (f'<div class="tag-merge">{M.pill(name, M.TAG_COLOUR[name])}{M.I("arrow-right", "icon", "into")}{M.pill(into, M.TAG_COLOUR[into])}</div>'
                                                   f'<p class="tag-effect">{M.merge_effect(name, into)}</p>')
_DOOMED = lambda name, text: f'<div class="tag-doomed">{M.pill(name, M.TAG_COLOUR[name])}</div><p class="tag-effect">{text} Every record stays — only the tag goes.</p>'
_VIEWS = ('<div class="tag-views"><p>2 saved views filter by this tag. Each keeps its filter:</p><ul><li><b>Public in Peel</b> needs it, so it will find no sources.</li>'
          '<li><b>Outside Peel</b> leaves it out, so it will stop leaving sources out.</li></ul></div>')
CHANGE_COMPONENTS = [
    {"slug": "tag-change", "name": "Tag change summary", "native": "<code>&lt;div&gt;</code> and <code>&lt;p&gt;</code>",
     "lead": "What merging or deleting a tag will do, said in the dialog before the owner confirms.",
     "overview": '<p>Use in the Merge tags and Delete dialogs (L2-082), above their buttons. It shows the <a href="tag-pill.html">tag pill</a> that goes, the one that stays for a merge, how many records change, and the saved views that filter by a tag about to be deleted. Nothing in it is a control: Merge into is an ordinary select between the strip and the sentence.</p>',
     "anatomy": (block(_MERGE()), [("Strip", "The tag that goes, an arrow read as “into”, and the tag that stays."), ("Sentence", "How many records change, how many hold both, which tag stays and which is removed. The tags’ names are in the strong text colour.")]),
     "variants": [("Merge", block(_MERGE()), "Each record is counted once, whatever kind it is."),
                  ("Merge a tag nothing holds", block(_MERGE("Twins", "Breastfeeding")), ""),
                  ("Delete", block(_DOOMED("Prenatal", "3 sources, 3 jobs and 1 campaign will lose this tag.")), "The pill alone, and what loses it by kind."),
                  ("Delete a tag nothing holds", block(_DOOMED("Twins", "Nothing is tagged with it.")), ""),
                  ("Delete a tag that saved views filter by", block(_DOOMED("Peel", "2 sources, 1 job and 1 campaign will lose this tag.") + _VIEWS), "Each view is named with what becomes of it. A view keeps its filter, so it never shows more than it was saved to show without the owner being told.")],
     "sizes": None, "states": None,
     "responsive": ["The strip wraps: a long name is cut inside its pill, and the tag that stays moves under the arrow when the two do not fit.", "The sentence and the list wrap at every width down to 320px."],
     "theming": "The strip is the subtle fill; the sentence is muted text with the names in the default text colour, in both themes.", "themes": block(_MERGE() + _VIEWS),
     "a11y": a11y("Text. The arrow is an image named “into”. The sentence of a merge is a polite live region, because it changes with Merge into.", "The select is described by the sentence, so a screen reader hears what the chosen destination will do. Names are text, never colour alone.",
                  [("Muted text on the dialog", "--color-fg-muted", "--color-bg-surface-raised", 4.5), ("Names on the dialog", "--color-fg-default", "--color-bg-surface-raised", 4.5), ("Arrow on the strip", "--color-fg-muted", "--color-bg-subtle", 3)] + _TAG_PAIRS),
     "content": ["Say the number and the kind: “2 records will change to Drop-in.”, “3 sources, 3 jobs and 1 campaign will lose this tag.”", "Say what stays: “Drop-in stays; Drop-ins is removed.”, “Every record stays — only the tag goes.”",
                 "A tag nothing holds: “Nothing is tagged with it.”", "Name each saved view and what becomes of it: “needs it, so it will find no sources”, “leaves it out, so it will stop leaving sources out”."],
     "dos": [(block(_MERGE()), "Name the tag that stays.", block(f'<div class="tag-merge">{M.pill("Drop-ins", "slate")}{M.pill("Drop-in", "slate")}</div><p class="tag-effect">2 records will change.</p>'), "Two pills side by side do not say which one survives."),
             (block(_DOOMED("Peel", "2 sources, 1 job and 1 campaign will lose this tag.") + _VIEWS), "Say what happens to a saved view.", block(_DOOMED("Peel", "2 sources, 1 job and 1 campaign will lose this tag.")), "A view that silently shows every source after its tag is deleted looks like data came back.")],
     "tokens": ["--color-bg-subtle", "--color-fg-muted", "--color-fg-default", "--color-border-default", "--radius-md", "--text-body-sm", "--text-caption"],
     "code": '<div class="tag-merge">\n  <span class="tag-pill" data-colour="slate">Drop-ins</span>\n  <svg class="icon" role="img" aria-label="into" viewBox="0 0 24 24">…</svg>\n  <span class="tag-pill" data-colour="slate">Drop-in</span>\n</div>\n<p class="tag-effect" aria-live="polite">2 records will change to <b>Drop-in</b>. 1 already has both, so it keeps one. <b>Drop-in</b> stays; <b>Drop-ins</b> is removed.</p>',
     "classes": [(".tag-merge", "The strip: the tag that goes, the arrow and the tag that stays."), (".tag-merge__none", "What the strip says when there is no other tag."), (".tag-doomed", "The pill of a tag about to be deleted."),
                 (".tag-effect", "The sentence that says what will change."), (".tag-views", "The saved views that filter by the tag, or the line that says they are being checked.")],
     "sources": ["dialogs/merge-tag/default", "dialogs/merge-tag/unused", "dialogs/delete-tag/default", "dialogs/delete-tag/unused", "dialogs/delete-tag/views"]},
]
COMPONENTS.extend(CHANGE_COMPONENTS)

_BOTH = ("Prenatal", "Toronto")
_RECS = lambda has=_BOTH, out=(), any_=False: "".join(M.rec_row(r, has) for r in M.found_records(has, out, any_))
_RECLIST = lambda *a: f'<ul class="rec-list" aria-label="Records">{_RECS(*a)}</ul>'
_FIND_KEYS = [("<kbd>↓</kbd> <kbd>↑</kbd>", "Open the list and move the highlight."), ("<kbd>Enter</kbd>", "The highlighted tag becomes one a record must have."),
              ("<kbd>Shift</kbd>+<kbd>Enter</kbd>", "The highlighted tag is left out."), ("<kbd>Backspace</kbd> in the empty box", "Removes the last tag chosen, a left-out tag first."),
              ("<kbd>Esc</kbd>", "Closes the list."), ("<kbd>Tab</kbd>", "Moves through each chosen tag’s remove button, the box, Popular, and the two ways to match.")]
FIND_COMPONENTS = [
    {"slug": "tag-finder", "name": "Tag finder", "native": "<code>&lt;section&gt;</code> with <code>&lt;input role=\"combobox\"&gt;</code>",
     "lead": "Chooses the tags a record must have and the tags to leave out, and whether it needs all of them or any.",
     "overview": '<p>Use at the top of Find by tag (L2-079). It holds the chosen tags, a box that offers the tags not chosen yet, the most used tags, and the search read back as a query. Edit as query puts an editor for that query in place of the picker (L2-081), and Back to tags brings the picker back. The <a href="record-list.html">record list</a> below shows what it finds.</p>',
     "anatomy": (block(M.tag_finder(_BOTH, ("Online",))), [("Match", "All of them · AND, or Any of them · OR: two radio buttons."), ("Chosen tags", "Each with its own remove button; AND or OR between the needed ones; a left-out tag is struck through after NOT."),
                                                             ("Box", "Type to find a tag that is not chosen."), ("Popular", "Up to six of the most used tags not chosen."), ("Query", "The search in words a query would use, in code type, with Edit as query beside it.")]),
     "variants": [("Nothing chosen", block(M.tag_finder()), "Everything shows, tagged or not."),
                  ("Any of them", block(M.tag_finder(_BOTH, ("Online",), True)), "OR between the needed tags. A left-out tag still wins."),
                  ("Only left-out tags", block(M.tag_finder((), ("Online",))), "Every record that holds none of them."),
                  ("List open", block('<div style="min-height: 26rem;">' + M.tag_finder(("Prenatal",), (), False, "o", True).replace(M.tag_menu(("Prenatal",), (), ""), M.tag_menu(("Prenatal",), (), "o")) + "</div>"), "Up to eight tags: names that start with the text first, then the most used. Each row has how many records hold it, Must have and Leave out."),
                  ("Query editor", block(M.query_editor(M.QUERY_EXAMPLE)), "Edit as query puts the search in an editor, in code type, with what can be written below it. Back to tags brings the picker back with the tags it had."),
                  ("Query that cannot be read", block(M.query_editor('tags has all ("Prenatal", "Toronot") and not', ("No tag called “Toronot”", 27))), "What is wrong and the character it is at, in an alert tied to the editor.")],
     "sizes": None,
     "states": [("Box", [("Rest", block(M.tag_finder(("Prenatal",)))), ("Focus", block(M.tag_finder(("Prenatal",)).replace('class="tag-picker__box"', 'class="tag-picker__box" data-state="focus"')))])],
     "responsive": ["The chosen tags and the box wrap onto as many lines as they need.", "Below 768px the two ways to match move under the title.", "The list is as wide as the box and scrolls inside itself after about eight rows.", "The query line and Edit as query share a row and wrap; the editor is as wide as the panel and its hint wraps."],
     "theming": "The panel is the subtle fill with a hairline border; the box and the list are surfaces. A left-out tag uses the danger pair in both themes.", "themes": block(M.tag_finder(_BOTH, ("Online",))),
     "a11y": a11y("A combobox with a grid popup: each row is a tag, with Must have and Leave out as buttons in its cells. The two ways to match are a radio group.",
                  "The box is “Add a tag to the search”. Each row is named by its tag and its use, “Prenatal, on 7 records”. Remove buttons name their tag: “Remove Prenatal”, “Stop leaving out Online”. AND and OR between pills are decoration; the query line says the same in text. The editor is labelled “Query”; its hint and its error are its description, and the error is an alert with an icon and words.",
                  [(f"{c} pill", f"--color-tag-{c.lower()}-fg", f"--color-tag-{c.lower()}-bg", 4.5) for c in M.TAG_COLOURS] +
                  [("Left-out tag", "--color-danger-fg", "--color-danger-bg", 4.5), ("Muted text on the panel", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Chosen way to match", "--color-bg-surface", "--color-fg-default", 4.5), ("Query error on the panel", "--color-danger-fg", "--color-bg-subtle", 4.5), RING],
                  keys=_FIND_KEYS, focus="The focus stays in the box while the list is open; the highlighted row is its active descendant. Removing a tag puts the focus back in the box. Edit as query puts the focus in the editor, and Back to tags puts it on Edit as query.",
                  motion="Colour changes take 150ms and are off with reduced motion. The list opens at once.", touch="Remove buttons are 24px inside a pill with space around; Must have and Leave out are 32px."),
     "content": ["“Must have” and “Leave out”, never plus and minus alone.", "The placeholder is “Type a tag, e.g. Prenatal” when nothing is chosen, then “Add a tag”.", "The query line is “No tags chosen — showing everything” when nothing is chosen.", "An error says what is wrong, then “at character 27”, counted from 1.", "The hint lists what can be written, in the words of the language."],
     "dos": [(block(M.tag_finder(_BOTH, ("Online",))), "Say NOT in words on a left-out tag.", block(M.tag_finder(_BOTH + ("Online",)).replace("AND</span>" + M.chosen_pill("Online"), "AND</span>" + M.chosen_pill("Online").replace("data-colour", "style=\"opacity: .5\" data-colour"))), "A faded pill does not say that its records are left out."),
             (block(M.tag_finder(_BOTH)), "Offer a chosen tag only once.", block(M.tag_finder(("Prenatal",), ("Prenatal",))), "A tag on both sides finds nothing and says nothing about why.")],
     "tokens": ["--color-bg-subtle", "--color-bg-surface", "--color-bg-surface-raised", "--color-border-default", "--color-border-strong", "--color-danger-bg", "--color-danger-fg", "--color-focus-ring", "--shadow-3", "--z-dropdown", "--font-family-mono"],
     "code": '<section class="tag-finder" aria-labelledby="tag-finder-title">\n  <div class="tag-finder__head">\n    <h2 id="tag-finder-title">Tagged with</h2>\n    <fieldset class="tag-match"><legend class="sr-only">Match</legend>\n      <label><input type="radio" name="match" value="all" checked>All of them · AND</label>\n      <label><input type="radio" name="match" value="any">Any of them · OR</label>\n    </fieldset>\n  </div>\n  <div class="tag-picker">\n    <div class="tag-picker__box">\n      <span class="tag-chosen" data-colour="plum"><span>Prenatal</span><button type="button" aria-label="Remove Prenatal">…</button></span>\n      <span class="tag-chosen" data-colour="sky" data-out><b>NOT</b><span>Online</span><button type="button" aria-label="Stop leaving out Online">…</button></span>\n      <input type="text" role="combobox" aria-label="Add a tag to the search" aria-haspopup="grid" aria-expanded="false" aria-controls="tag-menu">\n    </div>\n    <div class="tag-picker__menu" id="tag-menu" role="grid" aria-label="Matching tags">…</div>\n  </div>\n  <div class="tag-popular"><span>Popular</span>…</div>\n  <div class="tag-query">\n    <p>tags has "Prenatal" and not tags has "Online"</p>\n    <button type="button" class="tag-query__btn">… Edit as query</button>\n  </div>\n</section>\n\n<!-- Edit as query -->\n<section class="tag-finder" aria-labelledby="tag-finder-title">\n  <div class="tag-finder__head">\n    <h2 id="tag-finder-title"><label for="tag-query-text">Query</label></h2>\n    <button type="button" class="tag-query__btn">… Back to tags</button>\n  </div>\n  <textarea class="textarea tag-query__text" id="tag-query-text" rows="3" spellcheck="false" aria-invalid="true" aria-describedby="tag-query-error tag-query-hint"></textarea>\n  <p class="tag-query__error" id="tag-query-error" role="alert">…<b>No tag called “Toronot”</b> <span>at character 27</span></p>\n  <p class="tag-query__hint" id="tag-query-hint">AND · OR · NOT · ( ) — …</p>\n</section>',
     "classes": [(".tag-finder, .tag-finder__head", "The panel and its title row."), (".tag-match", "The two ways to match, as radio buttons."), (".tag-picker, .tag-picker__box, .tag-picker__word", "The box, its chosen tags and the AND or OR between them."),
                 (".tag-chosen", "A chosen tag with its remove button; <code>data-out</code> for a left-out tag."), (".tag-picker__menu, .tag-option, .tag-option__n, .tag-option__act, .tag-picker__hint", "The list, a row, its number, its two actions and the hint."),
                 (".tag-popular", "The most used tags."), (".tag-query, .tag-query__btn", "The search as a query, and the button that opens or leaves the editor."), (".tag-query__text, .tag-query__error, .tag-query__hint", "The query editor, what is wrong with it and what can be written.")],
     "sources": ["pages/tags/default", "pages/tags/filtered", "pages/tags/any", "pages/tags/no-tags", "pages/tags/picking", "pages/tags/query", "pages/tags/query-error"]},

    {"slug": "record-list", "name": "Record list", "native": "<code>&lt;ul&gt;</code>",
     "lead": "Sources, job runs and campaigns in one list, each with its kind, status, title, context and tags.",
     "overview": '<p>Use under the <a href="tag-finder.html">tag finder</a> in Find by tag (L2-079). Its tools switch each kind of record on or off and search titles and tags. A line says the result in words. Each row opens the record where it lives: the source drawer, the run page or the campaign page.</p>',
     "anatomy": (block(M.rec_tools((2, 2, 1)) + f'<p class="rec-summary">{M.rec_summary(5, _BOTH, (), False)}</p>' + _RECLIST()),
                 [("Record types", "Three toggles, each with how many records of its kind match, counted before any is switched off."), ("Search", "Titles and tag names, with Clear."), ("Summary", "The result in words."),
                  ("Row", "The kind’s icon; kind and status; the title, which is the link; context in code type; the tags, those the search asked for first with an outline."), ("Actions", "Edit tags, at the end of each row, opens the <a href=\"tag-editor.html\">tag editor</a> under it.")]),
     "variants": [("A kind switched off", block(M.rec_tools((2, 2, 1), ("campaign",)) + f'<p class="rec-summary">{M.rec_summary(4, _BOTH, (), False, "", ("campaign",))}</p>'), "The number stays; the rows of that kind go."),
                  ("Private source, failed run, stopped campaign", block('<ul class="rec-list" aria-label="Records">' + "".join(M.rec_row(M.RECORDS[i], _BOTH) for i in (1, 8, 13)) + "</ul>"), "A private source keeps its label (L2-074). A failed status is in the danger colour and a stopped one in the warning colour, each in words."),
                  ("Nothing to show", block(M.rec_empty("No records match", "Try fewer tags, another record type or a shorter search.")), "With All of them and two or more tags it offers Match any of them instead.")],
     "sizes": None, "states": [("List", [("Shown", block(_RECLIST(_BOTH, ("Online",)))), ("Being replaced", block(_RECLIST(_BOTH, ("Online",)).replace('class="rec-list"', 'class="rec-list" aria-busy="true"')))])],
     "responsive": ["Below 768px the search takes the full width under the toggles, and a row’s actions sit under its text.", "From 768px the search sits at the right and a row’s actions at its end.", "A title wraps; an address is cut with an ellipsis; a long tag is cut inside its pill."],
     "theming": "Rows are divided by hairlines on the page. A toggle that is on has a strong border on a surface; one that is off is muted.", "themes": block(M.rec_tools((2, 2, 1), ("job",)) + _RECLIST(_BOTH, ("Online",))),
     "a11y": a11y("A list. The toggles are buttons with a pressed state in a group named “Record types”. The search is a search landmark.",
                  "The title link is the row’s name. Kind, status and “Private” are text, never colour alone. The tags are a list named “Tags”. The summary is a status, so a new result is announced.",
                  [("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5), ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Failed status", "--color-danger-fg", "--color-bg-canvas", 4.5), ("Stopped status", "--color-warning-fg", "--color-bg-canvas", 4.5), RING],
                  keys=LINK_KEYS + [("<kbd>Space</kbd>", "Switches a record type on or off.")], motion="A replaced result dims over 150ms, off with reduced motion.", touch="Toggles are 32px tall with space between; a title is a full line."),
     "content": ["Status in Fonti’s words: Healthy, Needs attention, Succeeded, Failed, Running, Stopped.", "“No tags” in italics for a record that holds none.", "A run is named by its source; if the source is gone, by its run ID."],
     "dos": [(block(M.rec_tools((2, 2, 1), ("campaign",))), "Keep the number on a kind that is off.", block(M.rec_tools((2, 2, 0), ("campaign",))), "A zero would say that no campaign matches."),
             (block('<ul class="rec-list">' + M.rec_row(M.RECORDS[0], _BOTH) + "</ul>"), "Put the tags the search asked for first.", block('<ul class="rec-list">' + M.rec_row(M.RECORDS[0]) + "</ul>"), "Without the outline nobody sees why the record is here.")],
     "tokens": ["--color-border-default", "--color-fg-muted", "--color-fg-default", "--color-accent", "--color-danger-fg", "--color-warning-fg", "--font-family-mono", "--text-caption", "--text-body"],
     "code": '<div class="rec-tools">\n  <div class="rec-kinds" role="group" aria-label="Record types">\n    <button type="button" class="rec-kind" aria-pressed="true">Sources <b>2</b></button>…\n  </div>\n  <div class="search" role="search"><input class="input" type="search" aria-label="Search titles and tags"></div>\n</div>\n<p class="rec-summary" role="status">5 records tagged with all of ‘Prenatal’ and ‘Toronto’</p>\n<ul class="rec-list" aria-label="Records">\n  <li class="rec-row">\n    <div class="rec-row__main">\n      <span class="rec-row__mark" aria-hidden="true">…</span>\n      <div class="rec-row__body">\n        <p class="rec-row__meta">Source · <span>Healthy</span></p>\n        <a class="rec-row__title" href="/sources/src_0001">Toronto Public Health · prenatal classes</a>\n        <p class="rec-row__context">torontopublichealth.example/prenatal</p>\n        <ul class="rec-row__tags" aria-label="Tags"><li><span class="tag-pill tag-pill--sm" data-colour="plum" data-match>Prenatal</span></li>…</ul>\n      </div>\n    </div>\n    <div class="rec-row__acts"><div class="rec-edit"><button type="button" class="rec-edit__trigger" aria-haspopup="dialog" aria-expanded="false" aria-label="Edit tags for Toronto Public Health · prenatal classes">Edit tags</button></div></div>\n  </li>\n</ul>',
     "classes": [(".rec-tools, .rec-kinds, .rec-kind", "The tools and the three toggles."), (".rec-summary", "The result in words."), (".rec-list, .rec-row", "The list and a row; <code>aria-busy</code> dims a result that is being replaced."),
                 (".rec-row__mark, .rec-row__meta, .rec-row__title, .rec-row__context, .rec-row__tags", "The parts of a row; <code>data-tone=\"bad|warn\"</code> colours a status."), (".rec-row__acts", "The place for a row’s actions: <a href=\"tag-editor.html\">Edit tags</a>."),
                 (".rec-panel", "The bordered surface of an empty or failed result."), (".tag-pill[data-match]", "The outline on a tag the search asked for.")],
     "sources": ["pages/tags/default", "pages/tags/filtered", "pages/tags/searched", "pages/tags/no-match", "pages/tags/long", "pages/tags/edge"]},
]
COMPONENTS.extend(FIND_COMPONENTS)

_ED_TITLE = "Toronto Public Health · prenatal classes"
_ED_HELD = ["Prenatal", "Toronto", "Free"]
_ED = lambda *a, **k: f'<div style="min-height: 27rem; max-width: 20rem;">{M.edit_tags(_ED_TITLE, M.tag_editor(_ED_TITLE, *a, **k))}</div>'
_ED_KEYS = [("<kbd>Enter</kbd> or <kbd>Space</kbd> on Edit tags", "Opens the editor with the focus in the box, or closes it."), ("<kbd>↓</kbd> <kbd>↑</kbd>", "Move the highlight through the tags and Create tag."),
            ("<kbd>Enter</kbd> or <kbd>,</kbd>", "Adds the highlighted option to the record."), ("<kbd>Backspace</kbd> in the empty box", "Removes the tag assigned last."),
            ("<kbd>Esc</kbd>", "Closes the editor and puts the focus back on Edit tags."), ("<kbd>Tab</kbd>", "Moves through each tag’s remove button, the box and Try again.")]
EDIT_COMPONENTS = [
    {"slug": "tag-editor", "name": "Tag editor", "native": "<code>&lt;button&gt;</code> and a <code>role=\"dialog\"</code> with <code>&lt;input role=\"combobox\"&gt;</code>",
     "lead": "Changes the tags of one source, job run or campaign from its row, without leaving the list.",
     "overview": '<p>Use beside each row of the <a href="record-list.html">record list</a> in Find by tag (L2-080). Edit tags opens the editor under its row. Each change is saved as it is made, so the editor has nothing to save or cancel. For the tags a search looks for, use the <a href="tag-finder.html">tag finder</a>.</p>',
     "anatomy": (block(_ED(_ED_HELD)), [("Edit tags", "The action in the row. It says whether the editor is open."), ("Title", "The record being changed, cut with an ellipsis."), ("Tags", "What the record holds, in the order it was assigned, each with its remove button."),
                                         ("Box", "Finds a tag or names a new one."), ("Options", "Up to six tags the record does not hold, the most used first, each with how many records hold it; then Create tag."), ("Hint", "The keys, in words.")]),
     "variants": [("Create a tag", block(_ED(_ED_HELD, text="New")), "Offered after the tags when the text is a valid name that no tag has. The new tag is Slate and has no description."),
                  ("No tags yet", block(_ED([])), "A record that holds none."),
                  ("At the limit", block(_ED([t[0] for t in M.TAGS] + M.MORE_TAGS, full=True).replace("27rem", "20rem")), "A record holds at most 20 tags. Nothing is offered until one is removed."),
                  ("Leaving the result", block(_ED(["Prenatal", "Free"], leaving=True)), "The record no longer matches the search. Its row stays until the editor closes, then a line above the list says that it left.")],
     "sizes": None,
     "states": [("Edit tags", [("Rest", block(M.edit_tags(_ED_TITLE))), ("Open", block(M.edit_tags(_ED_TITLE).replace('aria-expanded="false"', 'aria-expanded="true"')))]),
                ("Editor", [("Cannot be added", block(_ED(_ED_HELD, text="prenatal", note="“Prenatal” is already on this record."))), ("Saving", block(_ED(_ED_HELD, saving=True))),
                            ("Refused", block(_ED(_ED_HELD, alert=M.edit_alert("Couldn’t add “Online”.", "A record can have at most 20 tags.")).replace("27rem", "34rem"))),
                            ("No answer", block(_ED(_ED_HELD, alert=M.edit_alert("Couldn’t remove “Free”.", 'Fonti isn’t answering. Start it again with <span class="mono">fonti serve</span>, then try again.')).replace("27rem", "36rem")))])],
     "responsive": ["Below 768px Edit tags sits under the row’s text and the editor is as wide as the text.", "From 768px Edit tags sits at the end of the row and the editor is 320px wide, its right edge under the button.", "The page scrolls to show all of the editor, clear of the bottom bar on a phone.", "The options scroll inside the editor after about six rows."],
     "theming": "The editor is a raised surface with a hairline border and a shadow. The box is the page colour. A failed change uses the danger pair and the leaving note the warning colour, both with words.", "themes": block(_ED(_ED_HELD)),
     "a11y": a11y("A button that says it opens a dialog, and a dialog that does not trap the focus. Inside, a combobox with a list box: each option is a tag, and the last may be Create tag.",
                  "The button and the dialog are both “Edit tags for” and the record’s title. The box is “Find or create a tag”. An option is named by what it shows, with the words a sighted reader does not need hidden: “Online, on 4 records”. A remove button names its tag and its record. Saving, a failed change and the leaving note are announced.",
                  [(f"{c} pill", f"--color-tag-{c.lower()}-fg", f"--color-tag-{c.lower()}-bg", 4.5) for c in M.TAG_COLOURS] +
                  [("Text on the editor", "--color-fg-default", "--color-bg-surface-raised", 4.5), ("Muted text on the editor", "--color-fg-muted", "--color-bg-surface-raised", 4.5), ("Reason it cannot be added", "--color-danger-fg", "--color-bg-surface-raised", 4.5),
                   ("Leaving note", "--color-warning-fg", "--color-bg-surface-raised", 4.5), ("Failed change", "--color-danger-fg", "--color-danger-bg", 4.5), RING],
                  keys=_ED_KEYS, focus="Opening puts the focus in the box, and it stays there after each change. Escape puts it back on Edit tags. If the row left the result, it goes to Edit tags of the next row.",
                  motion="The editor fades in over 150ms; with reduced motion it opens at once.", touch="Edit tags and each option are 32px tall; remove buttons are 24px inside a pill with space around."),
     "content": ["“Edit tags”, with the record’s title in its accessible name.", "“Create tag “…””, with the name as it will be kept.", "A failed change says what was not done, “Couldn’t add “Online”.”, then why, then Try again.", "“No tags yet” in italics for a record that holds none."],
     "dos": [(block(_ED(_ED_HELD, alert=M.edit_alert("Couldn’t add “Online”.", "A record can have at most 20 tags.")).replace("27rem", "34rem")), "Keep the tags as Fonti last confirmed them when a change fails.",
              block(_ED(_ED_HELD + ["Online"], alert=M.edit_alert("Couldn’t add “Online”.", "A record can have at most 20 tags.")).replace("27rem", "34rem")), "A tag shown before it is kept says something that is not true."),
             (block(_ED(["Prenatal", "Free"], leaving=True)), "Say that the record is leaving, and keep its row until the editor closes.", block(M.rec_empty("No records match", "Try fewer tags, another record type or a shorter search.")), "A row that goes mid-edit takes the editor and the focus with it.")],
     "tokens": ["--color-bg-surface-raised", "--color-bg-surface", "--color-bg-canvas", "--color-bg-subtle", "--color-border-default", "--color-border-strong", "--color-danger-fg", "--color-warning-fg", "--color-info-bg", "--color-focus-ring", "--shadow-3", "--z-dropdown", "--layout-bottom-nav-height"],
     "code": '<div class="rec-edit">\n  <button type="button" class="rec-edit__trigger" aria-haspopup="dialog" aria-expanded="true" aria-label="Edit tags for Toronto Public Health · prenatal classes">Edit tags</button>\n  <div class="tag-editor" role="dialog" aria-label="Edit tags for Toronto Public Health · prenatal classes">\n    <p class="tag-editor__title">Toronto Public Health · prenatal classes</p>\n    <ul class="tag-editor__held" aria-label="Tags on this record">\n      <li><span class="tag-chosen" data-colour="plum"><span>Prenatal</span><button type="button" aria-label="Remove Prenatal from Toronto Public Health · prenatal classes">…</button></span></li>\n    </ul>\n    <input class="tag-editor__box" type="text" role="combobox" aria-label="Find or create a tag" aria-autocomplete="list" aria-expanded="true" aria-controls="tag-edit-options" aria-activedescendant="tag-edit-opt-0">\n    <ul class="tag-editor__options" id="tag-edit-options" role="listbox" aria-label="Tags to add">\n      <li role="option" class="tag-option" id="tag-edit-opt-0" aria-selected="true"><span class="tag-pill tag-pill--sm" data-colour="sky">Online</span><span class="tag-option__n"><span class="sr-only">, on </span>4<span class="sr-only"> records</span></span></li>\n      <li role="option" class="tag-option" data-create id="tag-edit-opt-1" aria-selected="false">Create tag <b>“New”</b></li>\n    </ul>\n    <p class="tag-editor__hint">↑ ↓ choose · Enter or comma adds · Esc closes</p>\n  </div>\n</div>\n<p class="rec-notice" role="status">“…” no longer matches this search, so it left the list. Your search is unchanged.</p>',
     "classes": [(".rec-edit, .rec-edit__trigger", "The action in a row and what the editor is placed against."), (".tag-editor, .tag-editor__title, .tag-editor__held", "The editor, the record’s title and its tags."),
                 (".tag-editor__box, .tag-editor__options, .tag-option", "The box and its options; <code>data-create</code> on Create tag."), (".tag-editor__note, .tag-editor__leaving, .tag-editor__status, .tag-editor__alert", "Why the text cannot be added, the leaving note, Saving and a failed change."),
                 (".tag-editor__hint", "The keys."), (".rec-notice", "The line above the list that says a record left the result.")],
     "sources": ["pages/tags/editing", "pages/tags/editing-create", "pages/tags/editing-invalid", "pages/tags/editing-busy", "pages/tags/editing-failed", "pages/tags/editing-offline", "pages/tags/editing-full", "pages/tags/editing-leaving", "pages/tags/editing-none", "pages/tags/left"]},
]
COMPONENTS.extend(EDIT_COMPONENTS)


def pattern_page(c):
    p = "../"
    toc = [("overview", "Overview"), ("when", "When to use"), ("structure", "Structure"), ("states", "States"), ("responsive", "Responsive behaviour"),
           ("accessibility", "Accessibility"), ("content", "Content"), ("do-dont", "Do and don't"), ("sources", "Sources")]
    out = head(c["name"], c["lead"], p) + f'''<main id="main" class="ds-main">
<header class="ds-header">
<p class="ds-kicker">Pattern · Fonti</p>
<h1>{esc(c["name"])}</h1>
<p class="ds-lead">{c["lead"]}</p>
<div class="ds-meta"><span class="ds-pill ds-pill--ok">WCAG 2.2 AA</span><span class="ds-pill">Status: stable</span></div>
<ul class="ds-toc">{"".join(f'<li><a href="#{s}">{l}</a></li>' for s, l in toc)}</ul>
</header>
'''
    for sid, label in toc:
        if sid == "do-dont":
            body = "".join(f'<div class="ds-dodont"><figure class="ds-do"><div class="ds-example__canvas">{a}</div><figcaption>{b}</figcaption></figure>'
                           f'<figure class="ds-dont"><div class="ds-example__canvas">{x}</div><figcaption>{y}</figcaption></figure></div>' for a, b, x, y in c["dos"])
        elif sid == "sources":
            body = "<p>Mocks it was drawn from:</p><ul>" + "".join(f'<li><a href="../../mocks/{s}.html">{s}</a></li>' for s in c["sources"]) + "</ul><p>Styles live in <code>assets/fonti.css</code>, section “pattern: source-manager”.</p>"
        else:
            body = c[sid]
        out += section(sid, label, body)
    return out + FOOT.format(p=p)


PATTERNS = [SM_PATTERN]


INHERITED_GROUP = {"admin-logo": "Shell", "app-shell": "Shell", "sidebar-navigation": "Shell", "bottom-navigation": "Shell", "more-tab": "Shell",
                   "back-link-admin": "Shell", "status-flag": "Shell", "auth-page": "Shell", "source-list": "Shell", "source-attention": "Shell",
                   "source-panel": "Shell", "error-page": "Feedback", "skip-link": "Navigation", "tabs": "Navigation", "pagination": "Navigation",
                   "button": "Actions", "link": "Actions", "menu": "Actions"}


# ── Page shell ─────────────────────────────────────────────────────────────
def title_of(path: Path) -> str:
    m = re.search(r"<h1>(.*?)</h1>", path.read_text(encoding="utf-8"), re.S)
    return re.sub(r"<[^>]+>", "", m.group(1)).strip() if m else path.stem


def nav(prefix: str) -> str:
    def group(name, folder):
        items = sorted(((title_of(p), p.name) for p in (ROOT / folder).glob("*.html")), key=lambda x: x[0].lower())
        lis = "".join(f'<li><a href="{prefix}{folder}/{f}">{esc(t)}</a></li>' for t, f in items)
        return f"<details open><summary>{name}</summary><ul>{lis}</ul></details>"
    return (f'<nav class="ds-nav" aria-label="Design system">\n<div class="ds-nav__brand"><a href="{prefix}index.html">Fonti DS</a>'
            f'<button class="ds-theme-toggle" type="button" aria-pressed="false">☾ Dark</button></div>\n'
            + group("Foundations", "foundations") + group("Components", "components") + group("Patterns", "patterns") + "\n</nav>")


def head(title, desc, prefix):
    return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{esc(title)} — Fonti design system</title>
<meta name="description" content="{esc(desc)}">
<link rel="icon" type="image/svg+xml" href="{prefix}assets/app-icon.svg">
<link rel="stylesheet" href="{prefix}tokens/tokens.css">
<link rel="stylesheet" href="{prefix}assets/components.css">
<link rel="stylesheet" href="{prefix}assets/admin.css">
<link rel="stylesheet" href="{prefix}assets/fonti.css">
<link rel="stylesheet" href="{prefix}assets/ds.css">
</head>
<body id="top">
<a class="skip-link" href="#main">Skip to content</a>
<div class="ds-shell">
<!--NAV-->
'''


FOOT = '</main>\n</div>\n<script src="{p}assets/ds.js"></script>\n</body>\n</html>\n'
TOC = [("overview", "Overview"), ("anatomy", "Anatomy"), ("variants", "Variants"), ("sizes", "Sizes"), ("states", "States"), ("responsive", "Responsive behaviour"),
       ("theming", "Theming"), ("accessibility", "Accessibility"), ("content", "Content"), ("do-dont", "Do and don't"), ("tokens", "Tokens"), ("code", "Code"), ("sources", "Sources")]


def section(sid, label, body, na=None):
    if na:
        return f'<section class="ds-section" id="{sid}" data-na="{esc(na)}"><h2><a href="#{sid}">{label}</a></h2><p class="ds-na">{na}</p></section>\n'
    return f'<section class="ds-section" id="{sid}"><h2><a href="#{sid}">{label}</a></h2>\n{body}\n</section>\n'


def example(markup, caption="", code=None):
    cap = f'<div class="ds-example__caption"><span>{caption}</span></div>' if caption else ""
    c = f'<details class="ds-example__code"><summary>HTML</summary><pre><code>{esc(code)}</code></pre></details>' if code else ""
    return f'<div class="ds-example"><div class="ds-example__canvas ds-example__canvas--canvas">{markup}</div>{cap}{c}</div>'


def token_table(tokens):
    rows = "".join(f'<tr><td><code>{t}</code></td>' + "".join(
        f'<td><span class="ds-swatch-cell" data-theme="{th}">' + (f'<i data-token="{t}" data-swatch></i>' if t.startswith("--color") else "") + f'<span data-token="{t}"></span></span></td>'
        for th in ("light", "dark")) + "</tr>" for t in tokens)
    return f'<div class="ds-table-wrap"><table class="ds-table"><thead><tr><th scope="col">Token</th><th scope="col">Light</th><th scope="col">Dark</th></tr></thead><tbody>{rows}</tbody></table></div>'


def component_page(c):
    p = "../"
    out = head(c["name"], c["lead"], p) + f'''<main id="main" class="ds-main">
<header class="ds-header">
<p class="ds-kicker">Component · Fonti</p>
<h1>{esc(c["name"])}</h1>
<p class="ds-lead">{c["lead"]}</p>
<div class="ds-meta"><span class="ds-pill ds-pill--ok">WCAG 2.2 AA</span><span class="ds-pill">Status: stable</span><span class="ds-pill">{c["native"]}</span></div>
<ul class="ds-toc">{"".join(f'<li><a href="#{s}">{l}</a></li>' for s, l in TOC)}</ul>
</header>
'''
    fig, parts = c["anatomy"]
    out += section("overview", "Overview", c["overview"])
    out += section("anatomy", "Anatomy", f'<div class="ds-anatomy"><figure class="ds-anatomy__figure">{fig}</figure><ol class="ds-anatomy__list">' +
                   "".join(f"<li><div><b>{a}</b><small>{b}</small></div></li>" for a, b in parts) + "</ol></div>")
    var = ""
    for i, (t, m, cap) in enumerate(c["variants"]):
        var += (f"<h3>{t}</h3>" if i else "") + example(m, cap, c["code"] if i == 0 else None)
    out += section("variants", "Variants", var)
    out += section("sizes", "Sizes", f"<p>{c['sizes'][0]}</p>" + example(c["sizes"][1]) if c["sizes"] else "", None if c["sizes"] else "One size.")
    if c["states"]:
        body = '<p>Each state as it appears in the mocks.</p>'
        for row_name, cells in c["states"]:
            body += ('<div class="ds-matrix"><table><thead><tr><th scope="col">Part</th>' + "".join(f'<th scope="col">{n}</th>' for n, _ in cells) +
                     f'</tr></thead><tbody><tr><th scope="row">{row_name}</th>' + "".join(f"<td>{m}</td>" for _, m in cells) + "</tr></tbody></table></div>")
        out += section("states", "States", body)
    else:
        out += section("states", "States", "", NOT_INTERACTIVE + " Links and buttons inside use their own states.")
    out += section("responsive", "Responsive behaviour", "<ul>" + "".join(f"<li>{r}</li>" for r in c["responsive"]) + "</ul>")
    out += section("theming", "Theming", f'<p>{c["theming"]}</p><div class="ds-themes"><div data-theme="light"><div class="ds-example__canvas">{c["themes"]}</div></div><div data-theme="dark"><div class="ds-example__canvas">{c["themes"]}</div></div></div>')
    out += section("accessibility", "Accessibility", c["a11y"])
    out += section("content", "Content", "<ul>" + "".join(f"<li>{x}</li>" for x in c["content"]) + "</ul>")
    dd = "".join(f'<div class="ds-dodont"><figure class="ds-do"><div class="ds-example__canvas">{a}</div><figcaption>{b}</figcaption></figure>'
                 f'<figure class="ds-dont"><div class="ds-example__canvas">{x}</div><figcaption>{y}</figcaption></figure></div>' for a, b, x, y in c["dos"])
    out += section("do-dont", "Do and don't", dd)
    out += section("tokens", "Tokens", token_table(c["tokens"]))
    cls = '<div class="ds-table-wrap"><table class="ds-table"><thead><tr><th scope="col">Class / attribute</th><th scope="col">Effect</th></tr></thead><tbody>' + \
          "".join(f"<tr><td><code>{esc(a)}</code></td><td>{b}</td></tr>" for a, b in c["classes"]) + "</tbody></table></div>"
    out += section("code", "Code", f'<pre><code>{esc(c["code"])}</code></pre>{cls}<p>Styles live in <code>assets/fonti.css</code>.</p>')
    out += section("sources", "Sources", "<p>Mocks it was extracted from:</p><ul>" + "".join(f'<li><a href="../../mocks/{s}.html">{s}</a></li>' for s in c["sources"]) +
                   "</ul><p>Drift fixed during extraction: none; the mocks already use these classes from <code>docs/mocks/../design-system/assets/fonti.css</code>.</p>")
    return out + FOOT.format(p=p)


# ── Inherited pages ────────────────────────────────────────────────────────
def adopt(path: Path, prefix: str) -> None:
    s = path.read_text(encoding="utf-8")
    s = s.replace("— Oggio design system</title>", "— Fonti design system</title>")
    s = s.replace('<p class="ds-kicker">Component · Oggio Admin</p>', '<p class="ds-kicker">Component · Shell</p>')
    if '<link rel="stylesheet" href="' + prefix + 'assets/fonti.css">' not in s:
        s = s.replace(f'<link rel="stylesheet" href="{prefix}assets/ds.css">', f'<link rel="stylesheet" href="{prefix}assets/fonti.css">\n<link rel="stylesheet" href="{prefix}assets/ds.css">')
        if f'{prefix}assets/admin.css' not in s:
            s = s.replace(f'<link rel="stylesheet" href="{prefix}assets/fonti.css">', f'<link rel="stylesheet" href="{prefix}assets/admin.css">\n<link rel="stylesheet" href="{prefix}assets/fonti.css">')
    if 'rel="icon"' not in s:
        s = s.replace(f'<link rel="stylesheet" href="{prefix}tokens/tokens.css">', f'<link rel="icon" type="image/svg+xml" href="{prefix}assets/app-icon.svg">\n<link rel="stylesheet" href="{prefix}tokens/tokens.css">')
    # The base system's ring mark and wordmark become Fonti's, in specimens and in code samples.
    ring = r'<circle class="mark__ring"[^>]*/><circle class="mark__dot"[^>]*/></svg>'
    for enc in (lambda t: t, esc):
        s = re.sub(enc('<span aria-hidden="true">') + "oggi" + enc("</span>") + r"\s*" + re.escape(enc('<svg aria-hidden="true" viewBox="0 0 100 100">')) + (ring if enc("<") == "<" else r".*?" + esc("</svg>")),
                   lambda _: enc(M.LOCKUP), s)
    s = re.sub(r'<svg class="(mark[^"]*)" aria-hidden="true" viewBox="0 0 100 100">' + ring, lambda m: M.mark(m.group(1)), s)
    # Links to mocks and docs that Fonti doesn't have become plain text; their images are dropped.
    s = re.sub(r'<a href="\.\./\.\./mocks/([^"#]+)[^"]*"[^>]*>(.*?)</a>', lambda m: m.group(0) if (MOCKS / m.group(1)).exists() else m.group(2), s, flags=re.S)
    s = re.sub(r'<a href="\.\./\.\./([\w./-]+\.md)[^"]*"[^>]*>(.*?)</a>', lambda m: m.group(0) if (ROOT.parent / m.group(1)).exists() else m.group(2), s, flags=re.S)
    s = re.sub(r'<img[^>]*src="\.\./\.\./mocks/[^"]*"[^>]*>', '', s)
    # Links to pages that were not carried over become plain text.
    def keep(m):
        target = (path.parent / m.group(1).split("#")[0]).resolve()
        return m.group(0) if target.exists() else None
    s = re.sub(r'<a href="((?:\.\./)?(?:components|patterns|foundations)?/?[\w-]+\.html(?:#[\w-]+)?)"[^>]*>(.*?)</a>',
               lambda m: m.group(0) if (path.parent / m.group(1).split("#")[0]).resolve().exists() else m.group(2), s)
    s = s.replace('<p>Mocks it was extracted from:</p>', '<p>Inherited from the base design system. Examples it was extracted from:</p>')
    # No Oggio name in inherited text: text nodes and accessible names say Fonti.
    def defang(t):
        t = re.sub(r"Oggio Admin", "Fonti", t)
        t = re.sub(r"Oggio([’']s)", r"Fonti\1", t)
        return t.replace("Oggio", "Fonti")
    s = s.replace('<p class="ds-kicker">Component · Shell (from Oggio Admin)</p>', '<p class="ds-kicker">Component · Shell</p>')
    s = re.sub(r">([^<]*)<", lambda m: ">" + defang(m.group(1)) + "<", s)
    s = re.sub(r'((?:aria-label|alt|title|content)=")([^"]*)(")', lambda m: m.group(1) + defang(m.group(2)) + m.group(3), s)
    if "<!--NAV-->" not in s:
        s = re.sub(r'<nav class="ds-nav".*?</nav>', "<!--NAV-->", s, count=1, flags=re.S)
    path.write_text(s, encoding="utf-8")


def fill_nav(path: Path, prefix: str) -> None:
    s = path.read_text(encoding="utf-8")
    s = s.replace("<!--NAV-->", nav(prefix))
    path.write_text(s, encoding="utf-8")


# ── Index and README ───────────────────────────────────────────────────────
def lead_of(path: Path) -> str:
    m = re.search(r'<p class="ds-lead">(.*?)</p>', path.read_text(encoding="utf-8"), re.S)
    return re.sub(r"<[^>]+>", "", m.group(1)).strip() if m else ""


def index_page():
    p = ""
    cards = lambda folder: '<div class="ds-cards">' + "".join(
        f'<a class="ds-card" href="{folder}/{f.name}"><b>{esc(title_of(f))}</b><span>{esc(lead_of(f))}</span></a>'
        for f in sorted((ROOT / folder).glob("*.html"), key=lambda x: title_of(x).lower())) + "</div>"
    fonti_cards = '<div class="ds-cards">' + "".join(f'<a class="ds-card" href="components/{c["slug"]}.html"><b>{esc(c["name"])}</b><span>{esc(re.sub("<[^>]+>", "", c["lead"]))}</span></a>' for c in COMPONENTS) + "</div>"
    out = head("Fonti design system", "Fonti’s visual and interaction language.", p).replace("<title>Fonti design system — Fonti design system</title>", "<title>Fonti design system</title>")
    out += f'''<main id="main" class="ds-main">
<header class="ds-header">
<p class="ds-kicker">Design system</p>
<h1>Fonti design system</h1>
<p class="ds-lead">The visual and interaction language of Fonti’s local web interface: a base admin system plus the components Fonti adds for sources, runs and campaigns. Light and dark, WCAG 2.2 AA.</p>
<ul class="ds-toc"><li><a href="#start">Start here</a></li><li><a href="#fonti">Fonti components</a></li><li><a href="#foundations">Foundations</a></li><li><a href="#components">All components</a></li><li><a href="#patterns">Patterns</a></li><li><a href="#use">How to use</a></li><li><a href="#provenance">Provenance</a></li></ul>
</header>
{section("start", "Start here", '<div class="ds-cards"><a class="ds-card" href="foundations/color.html"><b>Color</b><span>Start here</span></a><a class="ds-card" href="foundations/layout.html"><b>Layout</b><span>Start here</span></a><a class="ds-card" href="components/app-shell.html"><b>App shell</b><span>Start here</span></a><a class="ds-card" href="components/source-list.html"><b>Source list</b><span>Start here</span></a><a class="ds-card" href="components/dialog.html"><b>Dialog</b><span>Start here</span></a><a class="ds-card" href="components/campaign-card.html"><b>Campaign card</b><span>Start here</span></a></div>')}
{section("fonti", "Fonti components", "<p>Added for Fonti, drawn by the mock builder and styled in <code>assets/fonti.css</code>.</p>" + fonti_cards)}
{section("foundations", "Foundations", cards("foundations"))}
{section("components", "All components", cards("components"))}
{section("patterns", "Patterns", cards("patterns"))}
{section("use", "How to use", "<ol><li>Link <code>tokens/tokens.css</code>, <code>assets/components.css</code>, <code>assets/admin.css</code> and <code>assets/fonti.css</code>, in that order.</li><li>Build the shell from <a href=\"components/app-shell.html\">App shell</a>: side rail from 768px, bottom bar below it.</li><li>Change a colour, size or duration only in <code>tokens/tokens.css</code>; the Angular <code>components</code> library reads the same tokens.</li><li>Rebuild these pages with <code>python docs/design-system/src/build.py</code> after a mock changes.</li></ol>")}
{section("provenance", "Provenance", f'<p>Tokens, <code>components.css</code>, <code>admin.css</code>, the foundations, the patterns and the inherited component pages are the base design system, adopted in full. Their examples come from the product it was first drawn for. Fonti’s pages and <code>fonti.css</code> come from <a href="../mocks/README.md">Fonti’s mocks</a>.</p>')}
'''
    return out + FOOT.format(p=p)


def readme():
    rows = lambda folder: "\n".join(f"| [{title_of(f)}]({folder}/{f.name}) | {lead_of(f)} |" for f in sorted((ROOT / folder).glob("*.html"), key=lambda x: title_of(x).lower()))
    fonti = "\n".join(f"| [{c['name']}](components/{c['slug']}.html) | {re.sub('<[^>]+>', '', c['lead'])} | {', '.join(c['sources'][:3])} |" for c in COMPONENTS)
    slugs = {c["slug"] for c in COMPONENTS}
    inherited = "\n".join(f"| [{title_of(f)}](components/{f.name}) | {lead_of(f)} |" for f in sorted((ROOT / "components").glob("*.html"), key=lambda x: title_of(x).lower()) if f.stem not in slugs)
    return f"""# Fonti design system

Fonti's local web interface (`fonti serve`) uses one shared admin shell. This design system is a base system adopted in full, plus the components Fonti adds. It was set up on 17 December 2026 from [docs/mocks](../mocks/README.md). Open [index.html](index.html) locally.

## Files

| File | What it is |
|---|---|
| [tokens/tokens.css](tokens/tokens.css) | Every colour, type, space, radius, shadow, motion and layout value, light and dark. |
| [tokens/tokens.json](tokens/tokens.json) | The same tokens in DTCG format. |
| [tokens/contrast-pairs.json](tokens/contrast-pairs.json) | Every text and background pairing the components use, checked for WCAG 2.2 AA. |
| [assets/components.css](assets/components.css) | The base component styles. |
| [assets/admin.css](assets/admin.css) | The admin shell, lists, drawers and source styles. |
| [assets/fonti.css](assets/fonti.css) | Fonti's additions. Tokens only. |
| [src/build.py](src/build.py) | Writes Fonti's component pages, the navigation, this README and the index. |

The mocks link these files directly, so a token change shows in every mock.

## Foundations

| Page | Covers |
|---|---|
{rows("foundations")}

## Fonti components

| Component | Purpose | Source mocks |
|---|---|---|
{fonti}

## Components from the base system

These pages come from the base design system, unchanged apart from navigation. Their examples come from the product it was first drawn for; the classes are the ones Fonti's mocks use.

| Component | Purpose |
|---|---|
{inherited}

## Patterns

| Pattern | Covers |
|---|---|
{rows("patterns")}

## Drift log

| Mock | Issue | Resolution |
|---|---|---|
| All mocks | Linked a vendored copy of the base files in `docs/mocks/assets/base`. | The mocks now link this design system; the copy is gone. |
| pages/dashboard/default | Running jobs showed "…" for events written. | Shows "—" until the run ends. |
| dialogs/source-drawer/* | The source address sat between the header and the body, which pushed the body down. | It sits inside the drawer header. |
| pages/sources/default | A view’s count wrapped one digit to a line beside its options menu, and the score bands broke “scored” mid-word. | `.sm-count` no longer shrinks; `.sm-bands a` has a minimum width and normal wrapping. |
| pages/sources/selected at 320px | The bulk bar sat over the bottom bar, and “Sort” broke over two lines. | Below 768px `.sm-bulk` and `.sm-moving` sit above the bottom bar; `.sm-view` labels don’t wrap. |

## Verification

- `python .claude/skills/extracting-design-systems/scripts/check_design_system.py docs/design-system`: 0 errors.
- `python .claude/skills/extracting-design-systems/scripts/check_contrast.py docs/design-system/tokens/tokens.css`: every pair passes in both themes.
- `python .claude/skills/writing-html-mocks/scripts/check_mocks.py docs/mocks`: 0 errors after the mocks were pointed here.
- Screenshots reviewed: index, the color foundation and Fonti component pages at 360 and 1280 px, light and dark.

## Changelog

- 17 December 2026: adopted the base design system; kept the {len(list((ROOT / "components").glob("*.html"))) - len(COMPONENTS)} components Fonti's mocks use; added {len(COMPONENTS) - len(SM_COMPONENTS)} Fonti components.
- 18 December 2026: added the source manager (L2-063 to L2-076): {len(SM_COMPONENTS)} components ({", ".join(c["name"].lower() for c in SM_COMPONENTS)}) and the source-manager pattern.
- 18 December 2026: added tags (L2-077, L2-078): the {len(TAG_COMPONENTS)} components {", ".join(c["name"].lower() for c in TAG_COMPONENTS)}, and the twelve `--color-tag-*` tokens with their primitives, from the Tags design. Tags joined the sidebar and the More tab.
- 18 December 2026: added Find by tag (L2-079): the {len(FIND_COMPONENTS)} components {", ".join(c["name"].lower() for c in FIND_COMPONENTS)}, the outline on a tag pill that a search asked for, and the link on a Manage tags pill that finds its records.
- 18 December 2026: added merging and deleting a tag (L2-082): the component tag change summary, the Merge and Delete actions of a tag list row with the danger pair on Delete, and the icons for merge, delete and “into”.
"""


def main():
    for c in COMPONENTS:
        (ROOT / "components" / f"{c['slug']}.html").write_text(component_page(c), encoding="utf-8")
    for c in PATTERNS:
        (ROOT / "patterns" / f"{c['slug']}.html").write_text(pattern_page(c), encoding="utf-8")
    slugs = {c["slug"] for c in COMPONENTS + PATTERNS}
    for folder in ("components", "patterns", "foundations"):
        for f in (ROOT / folder).glob("*.html"):
            if f.stem not in slugs:
                adopt(f, "../")
    (ROOT / "index.html").write_text(index_page(), encoding="utf-8")
    for folder in ("components", "patterns", "foundations"):
        for f in (ROOT / folder).glob("*.html"):
            fill_nav(f, "../")
    fill_nav(ROOT / "index.html", "")
    (ROOT / "README.md").write_text(readme(), encoding="utf-8")
    print(len(list((ROOT / "components").glob("*.html"))), "components,", len(COMPONENTS), "from Fonti")


if __name__ == "__main__":
    main()
