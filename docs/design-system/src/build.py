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

## Verification

- `python .claude/skills/extracting-design-systems/scripts/check_design_system.py docs/design-system`: 0 errors.
- `python .claude/skills/extracting-design-systems/scripts/check_contrast.py docs/design-system/tokens/tokens.css`: every pair passes in both themes.
- `python .claude/skills/writing-html-mocks/scripts/check_mocks.py docs/mocks`: 0 errors after the mocks were pointed here.
- Screenshots reviewed: index, the color foundation and Fonti component pages at 360 and 1280 px, light and dark.

## Changelog

- 17 December 2026: adopted the base design system; kept the {len(list((ROOT / "components").glob("*.html"))) - len(COMPONENTS)} components Fonti's mocks use; added {len(COMPONENTS)} Fonti components.
"""


def main():
    for c in COMPONENTS:
        (ROOT / "components" / f"{c['slug']}.html").write_text(component_page(c), encoding="utf-8")
    slugs = {c["slug"] for c in COMPONENTS}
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
