#!/usr/bin/env python3
"""Writes Fonti's HTML mocks into docs/mocks from one cast and one shell, in Oggio Admin's layout."""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

# ── Icons (Lucide, ISC) ────────────────────────────────────────────────────
P = {
    'dashboard': '<rect x="3" y="3" width="7" height="9" rx="1.5"/><rect x="14" y="3" width="7" height="5" rx="1.5"/><rect x="14" y="12" width="7" height="9" rx="1.5"/><rect x="3" y="16" width="7" height="5" rx="1.5"/>',
    'sources': '<ellipse cx="12" cy="5" rx="9" ry="3"/><path d="M3 5v14a9 3 0 0 0 18 0V5"/><path d="M3 12a9 3 0 0 0 18 0"/>',
    'jobs': '<path d="m3 17 2 2 4-4"/><path d="m3 7 2 2 4-4"/><path d="M13 6h8M13 12h8M13 18h8"/>',
    'campaigns': '<circle cx="12" cy="12" r="10"/><path d="m16.2 7.8-2.1 6.3-6.3 2.1 2.1-6.3z"/>',
    'profiles': '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6M16 13H8M16 17H8M10 9H8"/>',
    'settings': '<path d="M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M1 14h6M9 8h6M17 16h6"/>',
    'more': '<circle cx="5" cy="12" r="1"/><circle cx="12" cy="12" r="1"/><circle cx="19" cy="12" r="1"/>',
    'play': '<path d="M6 3.5v17L20 12z"/>',
    'plus': '<path d="M12 5v14M5 12h14"/>',
    'minus': '<path d="M5 12h14"/>',
    'x': '<path d="M18 6 6 18M6 6l12 12"/>',
    'check': '<path d="M20 6 9 17l-5-5"/>',
    'check-circle': '<circle cx="12" cy="12" r="10"/><path d="m8 12 3 3 5-6"/>',
    'alert': '<circle cx="12" cy="12" r="10"/><path d="M12 8v4M12 16h.01"/>',
    'triangle': '<path d="M10.3 3.9 1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z"/><path d="M12 9v4M12 17h.01"/>',
    'refresh': '<path d="M3 12a9 9 0 0 1 15-6.7L21 8"/><path d="M21 3v5h-5"/><path d="M21 12a9 9 0 0 1-15 6.7L3 16"/><path d="M8 16H3v5"/>',
    'retry': '<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5"/>',
    'download': '<path d="M12 3v12m-5-5 5 5 5-5M3 15v4a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-4"/>',
    'search': '<circle cx="11" cy="11" r="8"/><path d="m21 21-4.3-4.3"/>',
    'external': '<path d="M15 3h6v6M10 14 21 3M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/>',
    'stop': '<rect x="6" y="6" width="12" height="12" rx="1.5"/>',
    'shield': '<path d="M12 2 4 5v6c0 5 3.5 9.5 8 11 4.5-1.5 8-6 8-11V5Z"/><path d="m9 12 2 2 4-4"/>',
    'clock': '<circle cx="12" cy="12" r="10"/><path d="M12 6v6l4 2"/>',
    'code': '<path d="m16 18 6-6-6-6M8 6l-6 6 6 6"/>',
    'ban': '<circle cx="12" cy="12" r="10"/><path d="m4.9 4.9 14.2 14.2"/>',
    'archive': '<rect x="2" y="3" width="20" height="5" rx="1"/><path d="M4 8v11a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8M10 12h4"/>',
    'calendar': '<rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18"/>',
    'key': '<circle cx="7.5" cy="15.5" r="5.5"/><path d="m21 2-9.6 9.6M15.5 7.5l3 3L22 7l-3-3"/>',
    'rss': '<path d="M4 11a9 9 0 0 1 9 9M4 4a16 16 0 0 1 16 16"/><circle cx="5" cy="19" r="1"/>',
    'globe': '<circle cx="12" cy="12" r="10"/><path d="M2 12h20M12 2a15 15 0 0 1 0 20M12 2a15 15 0 0 0 0 20"/>',
    'braces': '<path d="M8 3H7a2 2 0 0 0-2 2v5a2 2 0 0 1-2 2 2 2 0 0 1 2 2v5a2 2 0 0 0 2 2h1M16 21h1a2 2 0 0 0 2-2v-5a2 2 0 0 1 2-2 2 2 0 0 1-2-2V5a2 2 0 0 0-2-2h-1"/>',
    'terminal': '<path d="m4 17 6-6-6-6M12 19h8"/>',
    'wifi-off': '<path d="M12 20h.01M8.5 16.4a5 5 0 0 1 7 0M5 12.9a10 10 0 0 1 5.2-2.7M19 12.9a10 10 0 0 0-2.4-1.7M2 8.8a15 15 0 0 1 4.2-2.8M22 8.8a15 15 0 0 0-11.3-3.8M2 2l20 20"/>',
    'pause': '<rect x="6" y="4" width="4" height="16" rx="1"/><rect x="14" y="4" width="4" height="16" rx="1"/>',
    'sun': '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M6.3 17.7l-1.4 1.4M19.1 4.9l-1.4 1.4"/>',
    'moon': '<path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z"/>',
    'monitor': '<rect x="2" y="3" width="20" height="14" rx="2"/><path d="M8 21h8M12 17v4"/>',
    'file': '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6"/>',
    'chevron-left': '<path d="m15 18-6-6 6-6"/>',
    'chevron-right': '<path d="m9 18 6-6-6-6"/>',
    'inbox': '<path d="M22 12h-6l-2 3h-4l-2-3H2"/><path d="M5.5 5.1 2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.5-6.9A2 2 0 0 0 16.8 4H7.2a2 2 0 0 0-1.7 1.1z"/>',
    'lock': '<rect x="3" y="11" width="18" height="11" rx="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/>',
    'compass': '<circle cx="12" cy="12" r="10"/><path d="m16.2 7.8-2.1 6.3-6.3 2.1 2.1-6.3z"/>',
    'folder': '<path d="M20 20a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.9a2 2 0 0 1-1.7-.9l-.8-1.2A2 2 0 0 0 7.9 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2Z"/>',
    'tag': '<path d="M12.6 2.6A2 2 0 0 0 11.2 2H4a2 2 0 0 0-2 2v7.2a2 2 0 0 0 .6 1.4l8.7 8.7a2.4 2.4 0 0 0 3.4 0l6.6-6.6a2.4 2.4 0 0 0 0-3.4z"/><circle cx="7.5" cy="7.5" r="1"/>',
    'star': '<path d="m12 2 3.1 6.3 6.9 1-5 4.9 1.2 6.8L12 17.8 5.8 21l1.2-6.8-5-4.9 6.9-1z"/>',
    'star-filled': '<path fill="currentColor" d="m12 2 3.1 6.3 6.9 1-5 4.9 1.2 6.8L12 17.8 5.8 21l1.2-6.8-5-4.9 6.9-1z"/>',
    'pencil': '<path d="M21.2 6.8a2.8 2.8 0 0 0-4-4L3.8 16.2a2 2 0 0 0-.5.8l-1.3 4.4a.5.5 0 0 0 .6.6l4.4-1.3a2 2 0 0 0 .8-.5z"/><path d="m15 5 4 4"/>',
    'merge': '<circle cx="18" cy="18" r="3"/><circle cx="6" cy="6" r="3"/><path d="M6 21V9a9 9 0 0 0 9 9"/>',
    'trash': '<path d="M3 6h18M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2M10 11v6M14 11v6"/>',
    'arrow-right': '<path d="M5 12h14M12 5l7 7-7 7"/>',
    'flag': '<path d="M4 22V4a1 1 0 0 1 .4-.8A6 6 0 0 1 8 2c3 0 5 2 8 2a6 6 0 0 0 3.2-.9 1 1 0 0 1 .8.8v11a1 1 0 0 1-.4.8A6 6 0 0 1 16 16c-3 0-5-2-8-2a6 6 0 0 0-4 1.5"/>',
}


def I(name, cls='icon', label=None):
    aria = f' role="img" aria-label="{label}"' if label else ' aria-hidden="true"'
    return f'<svg class="{cls}"{aria} viewBox="0 0 24 24">{P[name]}</svg>'


def Is(name):
    return I(name, 'icon icon--sm')


# ── Links between mocks ────────────────────────────────────────────────────
def pg(screen, state='default'):
    return f'../../pages/{screen}/{state}.html'


def dl(screen, state='default'):
    return f'../../dialogs/{screen}/{state}.html'


def nt(screen, state):
    return f'../../notifications/{screen}/{state}.html'


# ── Cast: one computer, one profile, one campaign, one day ─────────────────
TODAY = 'Thu Dec 17, 2026'
PROFILE = 'Pregnancy and the early years in the GTA'
PROFILE_ID = 'gta-pregnancy-early-years'

# id, name, address, type, symbol, status (good|bad|quiet), status word, approved how, schedule, next, last, last small, events, health, health level, reason
SOURCES = [
    ('src_0001', 'Mississauga Library · events', 'mississaugalibrary.example/events.rss', 'RSS feed', 'rss', 'good', 'Healthy', 'Approved by rule', 'Daily', 'Next in 21 h', '2 h ago', '+12 · 3 changed', '46', '100%', None, None),
    ('src_0006', 'City of Mississauga · drop-in programs', 'mississauga.example/api/drop-ins', 'JSON API', 'braces', 'good', 'Running', 'Approved by rule', 'Daily', 'Running now', 'Yesterday', '+31 · 8 changed', '211', '100%', None, None),
    ('src_0004', 'Peel Public Health · prenatal classes', 'peelhealth.example/prenatal-classes', 'Web page', 'globe', 'bad', 'Needs attention', 'Approved by rule', 'Daily', 'Skipped', '1 h ago', 'Returned no items', '0', '62%', 'bad', 'Returned no items · 3 runs in a row'),
    ('src_0002', 'Toronto Public Library · programs', 'tpl.example/api/programs', 'JSON API', 'braces', 'good', 'Healthy', 'Approved by you', 'Daily', 'Next in 19 h', '4 h ago', '+9 · 14 changed', '128', '100%', None, None),
    ('src_0003', 'EarlyON Peel · calendar', 'earlyonpeel.example/calendar', 'Web page', 'globe', 'good', 'Running', 'Approved by rule', 'Daily', 'Running now', 'Yesterday', '+5 · 2 changed', '63', '97%', None, None),
    ('src_0005', 'Trillium Health · prenatal classes', 'trilliumhealth.example/classes', 'Web page', 'globe', 'quiet', 'Awaiting review', 'Not approved', 'Not yet', '', 'never', '', '—', '—', None, None),
    ('src_0007', "Little Steps kids' consignment sale", 'littlesteps.example/sales', 'Web page', 'globe', 'good', 'Healthy', 'Approved by rule', 'Daily', 'Next in 22 h', '1 h ago', '+1 · 0 changed', '4', '100%', None, None),
    ('src_0009', 'Credit Valley stroller walks', 'cvstrollerwalks.example/schedule', 'Web page', 'globe', 'bad', 'Needs attention', 'Approved by rule', 'Daily', 'Skipped', '40 min ago', 'Asked for a bot check', '9', '71%', 'bad', 'The source asked for a sign-in or a bot check'),
    ('src_0010', 'Brampton Library · events', 'bramptonlibrary.example/events.atom', 'Atom feed', 'rss', 'good', 'Healthy', 'Approved by rule', 'Daily', 'Next in 20 h', '3 h ago', 'Nothing new', '37', '100%', None, None),
    ('src_0014', 'Toronto Public Health · breastfeeding drop-ins', 'toronto.example/health/breastfeeding', 'Web page', 'globe', 'good', 'Healthy', 'Approved by rule', 'Daily', 'Next in 23 h', '25 min ago', '+6 · 1 changed', '18', '94%', 'fair', None),
    ('src_0011', 'Halton Region · breastfeeding clinics', 'halton.example/breastfeeding-clinics', 'Web page', 'globe', 'quiet', 'Awaiting review', 'Not approved', 'Not yet', '', 'never', '', '—', '—', None, None),
    ('src_0013', 'OntarioKids events API', 'ontariokids.example/api/v2/events', 'JSON API', 'braces', 'quiet', 'Awaiting review', 'Not approved', 'Not yet', '', 'never', 'Needs an API key to sample', '—', '—', None, None),
    ('src_0008', 'GTA Baby & Kids Show', 'gtababyshow.example/dates', 'Web page', 'globe', 'quiet', 'Rejected', 'Rejected by you', 'Never', '', 'never', '', '—', '—', None, "Terms forbid automated access"),
    ('src_0012', 'York Region · childcare open houses', 'york.example/childcare/open-houses', 'Web page', 'globe', 'quiet', 'Retired', 'Retired by you', 'Never', '', 'Nov 30', '', '—', '—', None, None),
]
SRC = {s[0]: s for s in SOURCES}

COUNTS = dict(all=148, approved=89, attention=7, review=21, rejected=25, retired=6)


# ── Shell: Oggio Admin's rail, phone header and bottom bar ─────────────────
# From the Magic Patterns design "Fonti Brand": the mark on a 32-unit grid and the wordmark with its own tittle.
MARK_SHAPES = ('<path class="mark__streams" d="M6.5 4.5v3.2c0 6.3 9.5 6.6 9.5 12.8M25.5 4.5v3.2c0 6.3-9.5 6.6-9.5 12.8M16 3.5v17"/>'
               '<rect class="mark__record" x="11.5" y="23" width="9" height="7.5" rx="2"/>')


def mark(cls='mark'):
    return f'<svg class="{cls}" aria-hidden="true" viewBox="0 0 32 32">{MARK_SHAPES}</svg>'


WORD = '<span class="wordmark__text" aria-hidden="true">font<span class="wordmark__i">\u0131</span></span>'
LOCKUP = mark() + WORD


def wordmark(lg=True):
    size = ' wordmark--lg' if lg else ''
    return f'<span class="wordmark{size}" role="img" aria-label="Fonti">{LOCKUP}</span>'


def logo(lg=True):
    return f'<span class="adm-logo">{wordmark(lg)}<span class="adm-flag adm-ink">Local</span></span>'


def appearance(name):
    opts = [('light', 'Light', 'sun'), ('dark', 'Dark', 'moon'), ('system', 'Auto', 'monitor')]
    out = []
    for v, lab, ic in opts:
        title = 'Match this device' if v == 'system' else lab
        checked = ' checked' if v == 'system' else ''
        out.append(f'<label class="appearance__option" title="{title}"><input type="radio" name="{name}" value="{v}"{checked} aria-label="{lab}">{I(ic)}</label>')
    return f'<div class="appearance appearance--compact" role="radiogroup" aria-label="Appearance">{"".join(out)}</div>'


NAV = [('dashboard', 'Dashboard', 'dashboard'), ('sources', 'Sources', 'sources'), ('jobs', 'Jobs', 'jobs'),
       ('campaigns', 'Campaigns', 'campaigns'), ('tags', 'Tags', 'tag'), ('profiles', 'Profiles', 'profiles'), ('settings', 'Settings', 'settings')]
SECTION_OF = {'dashboard': 'dashboard', 'sources': 'sources', 'jobs': 'jobs', 'run': 'jobs', 'campaigns': 'campaigns',
              'campaign': 'campaigns', 'tags': 'tags', 'tags-manage': 'tags', 'profiles': 'profiles', 'troubleshoot': 'sources', 'compare': 'sources', 'profile': 'profiles', 'settings': 'settings',
              'not-found': None, 'server-error': None}


def side_nav(active):
    links = []
    for sid, lab, ic in NAV:
        cur = ' aria-current="page"' if sid == active else ''
        badge = ''
        if sid == 'sources':
            badge = f' <span class="badge badge--count" aria-label="{COUNTS["review"]} awaiting review">{COUNTS["review"]}</span>'
        links.append(f'<a href="{pg(sid)}"{cur}>{I(ic)}{lab}{badge}</a>')
    return f'<nav class="side-nav" aria-label="Fonti">{"".join(links)}</nav>'


def bottom_nav(active):
    items = []
    for sid, lab, ic in NAV[:4]:
        cur = ' aria-current="page"' if sid == active else ''
        items.append(f'<li><a href="{pg(sid)}"{cur}>{I(ic)}{lab}</a></li>')
    more_cur = active in ('tags', 'profiles', 'settings')
    menu = ''.join(f'<a href="{pg(sid)}"{" aria-current=\"page\"" if sid == active else ""}>{I(ic)}{lab}</a>' for sid, lab, ic in NAV[4:])
    items.append(f'<li><details class="adm-navmore"><summary{" aria-current=\"page\"" if more_cur else ""}>{I("more")}More</summary>'
                 f'<div class="adm-menu">{menu}<div class="adm-option">{appearance("appearance-more")}</div></div></details></li>')
    return f'<nav class="bottom-nav" aria-label="Fonti"><ul>{"".join(items)}</ul></nav>'


ADDRESS = '127.0.0.1:4590'


def connection(live=True):
    """The design's connection indicator: a dot and the address, or the state in words when it drops."""
    if live:
        return f'<span class="conn" data-state="live"><span class="conn__dot" aria-hidden="true"></span><span class="sr-only">Live at </span><span class="conn__address">{ADDRESS}</span></span>'
    return '<span class="conn" data-state="reconnecting"><span class="conn__dot" aria-hidden="true"></span>Reconnecting</span>'


def server_line(live=True):
    note = 'Running on this computer · <span class="server-line__version">Fonti 0.1</span>' if live else f'<code>{ADDRESS}</code> isn’t answering'
    return f'<div class="server-line">{connection(live)}<span>{note}</span></div>'


def shell(active, main, live=True):
    return f'''<div class="app adm">
  <aside class="app__side">
    <div class="app__brand">{logo(False)}</div>
    {side_nav(active)}
    <div class="app__household">{appearance("appearance-rail")}
      {server_line(live)}</div>
  </aside>
  <div class="app__body">
    <header class="app__top">{logo(False)}{connection(live)}</header>
    <main id="main" class="app__main">{main}</main>
  </div>
  {bottom_nav(active)}
</div>'''


def mock_bar(title, states, current):
    lis = ''.join(f'<li><a href="{s}.html"{" aria-current=\"page\"" if s == current else ""}>{s}</a></li>' for s in states)
    return f'''<nav class="mock-bar" aria-label="Mock navigation">
  <a class="mock-bar__home" href="../../index.html" aria-label="All mocks">⌂</a>
  <span class="mock-bar__screen">{title}</span>
  <ul class="mock-bar__states">{lis}</ul>
  <button type="button" data-theme-toggle aria-pressed="false">☾ Dark</button>
  <button type="button" data-chrome-toggle aria-label="Hide mock chrome">×</button>
</nav>'''


def document(kind, screen, state, title, reqs, desc, body, states):
    return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title} · {state} — Fonti mocks</title>
<meta name="mock:kind" content="{kind}">
<meta name="mock:screen" content="{screen}">
<meta name="mock:state" content="{state}">
<meta name="mock:requirements" content="{' '.join(reqs)}">
<meta name="description" content="{desc}">
<link rel="icon" type="image/svg+xml" href="../../../design-system/assets/app-icon.svg">
<link rel="stylesheet" href="../../../design-system/tokens/tokens.css">
<link rel="stylesheet" href="../../../design-system/assets/components.css">
<link rel="stylesheet" href="../../../design-system/assets/admin.css">
<link rel="stylesheet" href="../../../design-system/assets/fonti.css">
<link rel="stylesheet" href="../../assets/mock.css">
</head>
<body>
<a class="skip-link" href="#main">Skip to content</a>
{body}
{mock_bar(title, states, state)}
<script src="../../assets/mock.js"></script>
</body>
</html>
'''


# ── Building blocks ────────────────────────────────────────────────────────
def heading(title, sub, actions='', back=None):
    b = f'<a class="adm-back" href="{back[0]}">{Is("chevron-left")}{back[1]}</a>' if back else ''
    acts = f'<div class="src-actions">{actions}</div>' if actions else ''
    return f'{b}<div class="page-head adm-heading src-heading"><div><h1>{title}</h1><p class="text-muted">{sub}</p></div>{acts}</div>'


def empty(icon, title, text, action='', error=False):
    cls = 'empty empty--error' if error else 'empty'
    return f'<div class="{cls}"><span class="empty__icon">{I(icon)}</span><h2 class="empty__title">{title}</h2><p class="text-muted">{text}</p>{action}</div>'


def skeleton_rows(n=5):
    row = '<div class="adm-placeholder"><span class="skeleton skeleton--row"></span><div><div class="skeleton skeleton--text"></div><div class="skeleton skeleton--text"></div></div></div>'
    return '<p class="sr-only" role="status">Loading…</p><div aria-hidden="true">' + row * n + '</div>'


def btn(label, href=None, kind='', icon=None, extra=''):
    cls = f'btn {kind}'.strip()
    ic = Is(icon) if icon else ''
    if href and href.startswith('../../pages'):
        return f'<a class="{cls}" href="{href}"{extra}>{ic}{label}</a>'
    data = f' data-mock-href="{href}"' if href else ''
    return f'<button type="button" class="{cls}"{data}{extra}>{ic}{label}</button>'


def src_status(cls, word):
    return f'<span class="src-status src-status--{cls}">{word}</span>'


# ── Sources list ───────────────────────────────────────────────────────────
def source_row(s, opened=False, marks=None, picked=None, focused=False, fields=('score', 'visibility', 'tags')):
    sid, name, addr, typ, sym, cls, word, how, sched, nxt, last, lastsm, ev, health, level, reason = s
    state = {'good': 'default', 'bad': 'attention', 'quiet': 'proposed'}[cls]
    if word == 'Rejected':
        state = 'rejected'
    if word == 'Retired':
        state = 'retired'
    if word == 'Running':
        state = 'default'
    link = dl('source-drawer', state)
    reasoned = ' src-row--reasoned' if reason or marks else ''
    chosen = ' src-row--chosen' if opened or picked else ''
    chosen += ' src-row--focused' if focused else ''
    pick = '<span></span>' if picked is None else (f'<label class="src-pick"><input type="checkbox" id="row-{sid}" aria-label="Select {name}"'
                                                    f'{" checked" if picked else ""}></label>')
    drag = '' if picked is None else ' draggable="true"'
    lv = f' data-level="{level}"' if level else ''
    reason_p = f'<p class="src-reason">{reason}</p>' if reason else ''
    if word in ('Awaiting review',):
        go = f'<a class="src-go" href="{link}">Review<span class="sr-only"> {name}</span></a>'
    elif word in ('Rejected', 'Retired'):
        go = f'<a class="src-go" href="{link}">Open<span class="sr-only"> {name}</span></a>'
    elif word == 'Running':
        go = f'<button type="button" class="src-go" disabled>{Is("clock")}Running<span class="sr-only"> {name}</span></button>'
    elif cls == 'bad':
        go = f'<button type="button" class="src-go" data-mock-href="{nt("job-toast", "info")}">{Is("retry")}Retry<span class="sr-only"> {name}</span></button>'
    else:
        go = f'<button type="button" class="src-go" data-mock-href="{nt("job-toast", "info")}">{Is("play")}Run<span class="sr-only"> {name}</span></button>'
    return f'''<article class="src-row{reasoned}{chosen}"{drag}>
          {pick}
          <div class="src-name"><span class="src-symbol">{I(sym)}</span><div><a href="{link}">{name}</a><p class="mono">{addr}</p></div></div>
          {src_status(cls, word)}
          <div class="src-facts"><p class="src-often">{sched}<small>{nxt}</small></p>
          <p class="src-last"><span class="src-word">Last run </span>{last}<small>{lastsm}</small></p>
          <p class="src-live"><b>{ev}</b><span class="src-word"> upcoming events</span></p>
          <p class="src-health"{lv}><b>{health}</b><span class="src-word"> healthy</span></p>{reason_p}{src_marks(name, marks, fields) if marks else ""}</div>
          {go}</article>'''

TYPE_CHOICES = ['RSS feed', 'Atom feed', 'JSON API', 'CSV file', 'Sitemap', 'Web page']
TOPIC_CHOICES = [PROFILE]
CATEGORY_CHOICES = ['Prenatal classes and workshops', 'Health care', 'Postpartum and parent support', 'Drop-ins and play',
                    'Stroller and fitness', 'Baby shows and fairs', 'Clothing, gear and stroller sales', 'Childcare']


def filter_menus(menus):
    """A row of filter menus beside a list's search: (name, choices, chosen) each, "All" until one is chosen (L2-054, L2-055)."""
    pills = ''.join(
        f'<label class="filter-menu"{" data-chosen" if chosen else ""}><span>{name}</span><select aria-label="{name}">'
        + '<option value="">All</option>'
        + ''.join(f'<option{" selected" if c == chosen else ""}>{c}</option>' for c in choices)
        + '</select></label>'
        for name, choices, chosen in menus)
    clear = (f'<button type="button" class="btn btn--link btn--sm" data-mock-href="{{href}}">Clear filters</button>'
             if any(chosen for _, _, chosen in menus) else '')
    return f'<div class="filter-menus" role="group" aria-label="Filters">{pills}{clear}</div>'


SRC_TABS = [('All', 'all', 'default'), ('Approved', 'approved', None), ('Needs attention', 'attention', 'attention'),
            ('Awaiting review', 'review', 'review'), ('Rejected', 'rejected', None), ('Retired', 'retired', None)]


def pager(text, prev=False):
    return (f'<nav class="cluster cluster--between" aria-label="Pages" style="margin-top: var(--space-4);"><p class="text-muted">{text}</p>'
            f'<div class="cluster"><button type="button" class="btn btn--sm"{" disabled" if not prev else ""}>{Is("chevron-left")}Previous</button>'
            f'<button type="button" class="btn btn--sm">Next{Is("chevron-right")}</button></div></nav>')


# ── Source manager: marks, overview, views, collections, chips, bulk actions (L2-063 to L2-076) ──
# id: favourite, score (None = not scored), set by you, visibility, tags, flags, matched in
MARKS = {
    'src_0001': (True, 92, False, 'Public', ['storytime', 'peel'], [], None),
    'src_0006': (False, 88, False, 'Public', ['drop-in'], [], None),
    'src_0004': (False, 41, False, 'Public', ['peel'], ['Needs troubleshooting'], None),
    'src_0002': (True, 95, False, 'Public', ['toronto'], [], None),
    'src_0003': (False, 79, False, 'Visibility not decided', [], [], None),
    'src_0005': (False, None, False, 'Visibility not decided', [], [], None),
    'src_0007': (False, 60, True, 'Public', ['sales'], [], None),
    'src_0009': (False, 33, False, 'Public', [], ['Needs troubleshooting', 'Failing for 9 days'], None),
    'src_0010': (False, 84, False, 'Public', ['peel'], [], None),
    'src_0014': (True, 71, False, 'Public', ['toronto', 'breastfeeding'], [], None),
    'src_0011': (False, None, False, 'Visibility not decided', ['breastfeeding'], [], None),
    'src_0013': (False, None, False, 'Private', [], [], None),
    'src_0008': (False, None, False, 'Public', [], [], None),
    'src_0012': (False, 64, False, 'Public', [], [], None),
}


def src_marks(name, m, fields=('score', 'visibility', 'tags')):
    """The owner's marks under a row, in words: favourite, score, visibility, flags, tags and where a search matched (L2-063, L2-064, L2-074)."""
    fav, score, mine, vis, tags, flags, matched = m
    star = I('star-filled' if fav else 'star', 'icon icon--sm')
    label = f'Remove {name} from favourites' if fav else f'Add {name} to favourites'
    out = f'<button type="button" class="src-fav" aria-pressed="{"true" if fav else "false"}" aria-label="{label}">{star}</button>'
    if 'score' in fields:
        words = 'Not scored' if score is None else f'Score {score}{", set by you" if mine else ""}'
        out += f'<span class="src-score"><span class="src-score__bar" aria-hidden="true"><span style="inline-size: {score or 0}%;"></span></span>{words}</span>'
    if 'visibility' in fields:
        out += f'<span class="src-vis" data-vis="{vis}">{vis}</span>'
    out += ''.join(f'<span class="src-flag">{f}</span>' for f in flags)
    if 'tags' in fields:
        out += ''.join(f'<span class="src-tag">#{t}</span>' for t in tags)
    if matched:
        out += f'<span class="src-matched">{matched}</span>'
    return f'<div class="src-marks">{out}</div>'


def mrow(sid, picked=False, focused=False, matched=None, fields=('score', 'visibility', 'tags'), hit=None):
    m = MARKS[sid]
    if matched:
        m = m[:6] + (matched,)
    s = SRC[sid]
    if hit:
        # The words a search matched, marked in the name and the address (L2-065.3).
        mark_hit = lambda text: re.sub(f'({re.escape(hit)})', r'<mark>\1</mark>', text, flags=re.I)
        s = (s[0], mark_hit(s[1]), mark_hit(s[2])) + s[3:]
    return source_row(s, marks=m, picked=picked, focused=focused, fields=fields)


VIEWS = [('Favourites', 12, 'filtered', True), ('Needs troubleshooting', 4, 'attention', True), ('Failing', 9, 'attention', True),
         ('Awaiting review', 21, 'review', True), ('Private', 12, 'filtered', True), ('Awaiting a visibility decision', 5, 'filtered', True),
         ('Peel libraries by score', 11, 'filtered', False)]
COLLECTIONS = [('Ready for Oggio', 41), ('Prenatal classes, best of', 9), ('Fix this weekend', 4)]


def options_menu(name):
    """An fn-menu trigger; the CSS draws it as ⋯ and its name says what it is for."""
    return f'<div class="sm-options"><button type="button" class="btn" aria-haspopup="menu" aria-expanded="false">Options for {name}</button></div>'


def menu_btn(label, href=None):
    data = f' data-mock-href="{href}"' if href else ''
    return f'<button type="button" class="btn btn--sm" aria-haspopup="menu" aria-expanded="false"{data}>{label}</button>'


def overview():
    counts = [('148', 'sources', 'default', ''), ('82', 'working', 'filtered', ''), ('9', 'failing', 'attention', ' data-tone="bad"'),
              ('21', 'awaiting review', 'review', ''), ('31', 'never run', 'filtered', ''), ('97', 'public', 'filtered', ''),
              ('12', 'private', 'filtered', ''), ('39', 'visibility not decided', 'filtered', '')]
    lis = ''.join(f'<li{tone}><a href="{pg("sources", st)}"><b>{n}</b> {w}</a></li>' for n, w, st, tone in counts)
    bands = [(4, 0, 19), (9, 20, 39), (18, 40, 59), (31, 60, 79), (35, 80, 100)]
    bl = ''.join(f'<li><a href="{pg("sources", "filtered")}"><span class="sm-band" aria-hidden="true"><span style="block-size: {n / 148 * 100:.1f}%;"></span></span>'
                 f'<b>{n}</b> scored {a}–{b}</a></li>' for n, a, b in bands)
    changes = [('6 found', 'default'), ('2 stopped working', 'attention'), ('1 recovered', 'filtered'), ('3 scores moved 20 or more', 'default')]
    cl = ''.join(f'<li><a href="{pg("sources", st)}">{w}</a></li>' for w, st in changes)
    return (f'<section class="sm-overview" aria-label="Catalog overview"><ul class="sm-counts">{lis}</ul>'
            f'<div class="sm-bands"><p class="sm-label">Scores</p><ul>{bl}</ul></div>'
            f'<div class="sm-changes"><p class="sm-label">Since your last visit</p><ul>{cl}</ul></div></section>')


def side_panel(current=None, moving=False):
    vs = ''
    for name, n, st, built in VIEWS:
        cur = ' aria-current="page"' if name == current else ''
        vs += f'<li><a href="{pg("sources", st)}"{cur}>{name}<span class="sm-count">{n}</span></a>{"" if built else options_menu(name)}</li>'
    target = ' class="sm-target"' if moving else ''
    cs = ''.join(f'<li{target}><a href="{pg("sources", "filtered")}">{Is("folder")}{name}<span class="sm-count">{n}</span></a>{options_menu(name)}</li>'
                 for name, n in COLLECTIONS)
    drops = ''
    if moving:
        drops = ('<section class="sm-panel sm-drops" aria-label="Drop to change"><p class="sm-label">Drop to change</p><ul>'
                 + ''.join(f'<li class="sm-target">{w}</li>' for w in ('Make public', 'Make private', 'Approve', 'Reject', 'Retire')) + '</ul></section>')
    return (f'<aside class="sm-side"><nav class="sm-panel" aria-label="Views"><h2 class="sm-label">Views</h2><ul>{vs}</ul></nav>'
            f'<section class="sm-panel" aria-label="Collections"><div class="sm-panel__head"><h2 class="sm-label">Collections</h2>'
            f'<button type="button" class="btn btn--ghost btn--icon" aria-label="New collection" data-mock-href="{dl("new-collection")}">{I("plus")}</button></div>'
            f'<ul>{cs}</ul></section>{drops}</aside>')


GROUP_CHOICES = ['No grouping', 'Review state', 'Type', 'Health', 'Visibility', 'Topic', 'Domain', 'Tag', 'Collection', 'Rating']
SORT_CHOICES = ['Order found', 'Found, newest first', 'Name, A–Z', 'Name, Z–A', 'Score, high first', 'Score, low first', 'Rating, high first',
                'Last run, newest first', 'Last run, oldest first', 'Failures in a row, most first', 'Events written, most first']


def chip(text, negatable=True):
    neg = f'<button type="button" aria-label="Turn {text} into is not">not</button>' if negatable else ''
    return f'<li class="sm-chip">{text}{neg}<button type="button" aria-label="Remove filter {text}">{Is("x")}</button></li>'


def sm_tools(chips=(), matching='148 of 148', group='No grouping', sort='Order found', dense=False, chosen=('', '', ''), notes=''):
    menus = filter_menus([('Type', TYPE_CHOICES, chosen[0]), ('Topic', TOPIC_CHOICES, chosen[1]), ('Category', CATEGORY_CHOICES, chosen[2])]).replace('{href}', pg('sources'))
    ul = f'<ul aria-label="Filters in use">{"".join(chip(c) for c in chips)}</ul>' if chips else ''
    clear = f'<button type="button" class="btn btn--sm btn--ghost" data-mock-href="{pg("sources")}">Clear all</button>' if chips else ''
    chips_html = (f'<div class="sm-chips">{ul}<button type="button" class="btn btn--sm btn--ghost" data-mock-href="{dl("add-filter")}">{Is("plus")}Add filter</button>'
                  f'{clear}<p class="sm-matching" aria-live="polite">{matching} sources match</p></div>')

    def opt(choices, chosen_one):
        return ''.join(f'<option{" selected" if c == chosen_one else ""}>{c}</option>' for c in choices)
    then = f'<label><span>Then by</span><select class="input">{opt(["Nothing"] + [c for c in GROUP_CHOICES[1:] if c != group], "Nothing")}</select></label>' if group != 'No grouping' else ''
    view = (f'<div class="sm-view"><label><span>Group</span><select class="input">{opt(GROUP_CHOICES, group)}</select></label>{then}'
            f'<label><span>Sort</span><select class="input">{opt(SORT_CHOICES, sort)}</select></label>'
            f'<div class="sm-fields"><button type="button" class="btn btn--sm btn--ghost" aria-expanded="false">Fields · {1 if dense else 3}</button></div>'
            f'<fieldset class="sm-density"><legend class="sr-only">Density</legend><label><input type="radio" name="density"{"" if dense else " checked"}>Comfortable</label>'
            f'<label><input type="radio" name="density"{" checked" if dense else ""}>Dense</label></fieldset>'
            f'<button type="button" class="btn btn--sm btn--ghost" data-mock-href="{dl("shortcuts")}">Shortcuts <kbd>?</kbd></button></div>')
    return f'<div class="sm-tools">{menus}{chips_html}{view}{notes}</div>'


def bulk_bar(n, every=False, matching=148, busy=False):
    more = '' if every else f' <button type="button" class="btn btn--link" data-mock-href="{pg("sources", "all-matching")}">Select all {matching} matching</button>'
    dis = ' disabled' if busy else ''

    def b(label, icon, href=None):
        data = f' data-mock-href="{href}"' if href and not busy else ''
        return f'<button type="button" class="btn btn--sm"{dis}{data}>{Is(icon)}{label}</button>'
    compare = '' if every or n > 4 else f'<a class="btn btn--sm" href="{pg("compare")}">Compare</a>'
    vis = dl('bulk-visibility') if every and not busy else None
    actions = (b('Approve', 'check', pg('sources', 'partly-failed')) + b('Reject', 'ban', dl('bulk-reject')) + b('Retire', 'archive') + menu_btn('Move to…') +
               b('Tag', 'tag') + menu_btn('Visibility', vis) + b('Favourite', 'star') + b('Flag', 'flag') + b('Run now', 'play') + compare + menu_btn('More') +
               f'<button type="button" class="btn btn--sm btn--ghost" data-mock-href="{pg("sources")}">{Is("x")}Clear selection</button>')
    note = f'<p class="sm-note" role="status">Working on {n} sources…</p>' if busy else ''
    return (f'<div class="sm-bulk" role="toolbar" aria-label="Act on the selected sources"><p aria-live="polite"><b>{n:,}</b> selected{", every source that matches" if every else ""}{more}</p>'
            f'<div class="sm-bulk__actions">{actions}</div>{note}</div>')


NEEDS_YOU = f'''<div class="sec"><section class="src-attention" aria-labelledby="attention"><h2 id="attention">Needs you</h2><ul>
      <li><span class="src-failed">{Is("alert")}</span><div><a href="{dl("source-drawer", "attention")}">Peel Public Health · prenatal classes</a><p>Returned no items</p><p class="src-count">3 runs in a row</p></div>
        <button type="button" class="src-action" data-mock-href="{nt("job-toast", "info")}">{Is("retry")}Retry<span class="sr-only"> Peel Public Health · prenatal classes</span></button></li>
      <li>{Is("shield")}<div><a href="{pg("sources", "review")}">21 sources awaiting review</a><p>They didn’t pass every automatic approval rule</p></div>
        <a class="src-action src-action--review" href="{pg("sources", "review")}">Review<span class="sr-only"> sources awaiting review</span></a></li></ul></section></div>'''


def manager(rows, *, tab='All', counts=COUNTS, tools=None, foot='', heads=True, selectable=True, all_picked=False, some_picked=False,
            dense=False, moving=False, needs=True, query='', view=None, after='', top=''):
    """The Sources screen: overview, the views and collections panel, and the list with its tools (L2-063 to L2-076)."""
    tabs = ''.join(f'<button type="button" aria-pressed="{"true" if lab == tab else "false"}"'
                   + (f' data-mock-href="{pg("sources", st)}"' if st else '') + f'>{lab} <span>{counts[key]:,}</span></button>'
                   for lab, key, st in SRC_TABS)
    mixed = ' aria-checked="mixed"' if some_picked and not all_picked else ''
    box = (f'<label><input type="checkbox"{" checked" if all_picked else ""}{mixed}>'
           f'<span class="src-all">Select all</span></label>') if selectable else '<span></span>'
    head_row = (f'<div class="src-heads">{box}<span>Source</span><span>Schedule</span><span>Last run </span>'
                '<span>Status</span><span>Upcoming</span><span>Health</span><span class="sr-only">Action</span></div>')
    table = f'<div class="src-table">{head_row}{rows}</div>' if heads else ''
    dense_cls = ' src-list--dense' if dense else ''
    lst = f'''<section class="src-list{dense_cls}" aria-label="All sources"><div class="src-line"><h2>All sources</h2></div>
          <div class="src-tabs" role="group" aria-label="Status">{tabs}</div>
          <div class="src-find"><form class="search" role="search">{I("search")}<input class="input" type="search" aria-label="Search sources by name or address" placeholder="Search by name or address" value="{query}"></form>
          {tools or sm_tools()}</div>
          {table}{foot}
        </section>'''
    mv = ''
    if moving:
        mv = ('<p class="sm-moving" role="status">Moving 2 sources. Drop on a collection to add them, or on a visibility or review state to change them. '
              'A view is a filter, so it doesn’t take sources. Esc cancels, or use Move to… from the keyboard.</p>')
    main = f'<div class="sm-main">{mv}{top}{NEEDS_YOU if needs else ""}{lst}</div>'
    return f'{overview()}<div class="sm-layout">{side_panel(view, moving)}{main}</div>{after}'


def sources_heading(sub=None):
    acts = (btn('Troubleshoot', pg('troubleshoot'), '', 'alert') + btn('Save view', dl('save-view'), '', 'plus') +
            btn('Export', dl('export-sources'), '', 'download') + btn('Start a campaign', pg('campaigns'), 'btn--accent', 'play'))
    sub = sub or f'{COUNTS["all"]:,} sources · {COUNTS["approved"]} approved · {COUNTS["review"]} awaiting review · {COUNTS["attention"]} need attention'
    return heading('Sources', sub, acts)


PAGE_ROWS = ['src_0001', 'src_0006', 'src_0004', 'src_0002', 'src_0003', 'src_0005', 'src_0007', 'src_0009', 'src_0010', 'src_0014']
HEADS_PICK = ('<div class="src-heads"><label><input type="checkbox"><span class="src-all">Select all</span></label><span>Source</span><span>Schedule</span>'
              '<span>Last run </span><span>Status</span><span>Upcoming</span><span>Health</span><span class="sr-only">Action</span></div>')


def sources_page(state):
    h = sources_heading()
    short_acts = btn('Troubleshoot', pg('troubleshoot'), '', 'alert') + btn('Start a campaign', pg('campaigns'), 'btn--accent', 'play')
    if state == 'loading':
        return heading('Sources', '&nbsp;', short_acts) + '<section class="src-list" aria-label="All sources"><div class="src-line"><h2>All sources</h2></div>' + skeleton_rows(4) + '</section>'
    if state == 'error':
        return heading('Sources', '&nbsp;', short_acts) + empty(
            'alert', 'Couldn’t load the sources.', 'Fonti is running, but the catalog didn’t answer. Your search and filters are kept: try again, and if it keeps failing, check the terminal where you ran fonti serve.',
            btn('Try again', pg('sources'), '', 'retry'), True)
    if state == 'empty':
        return (heading('Sources', 'No sources yet', btn('Start a campaign', pg('campaigns'), 'btn--accent', 'play')) +
                empty('sources', 'No sources yet', 'A campaign searches for feeds, APIs and pages for a profile, and adds each one it finds here.',
                      btn('Start a campaign', pg('campaigns'), 'btn--primary')))
    if state == 'no-results':
        return h + manager('<div class="src-none" role="status"><p><b>No sources match “prenatal yoga Ajax”.</b></p><p>Try fewer words, or search by address.</p>'
                           f'<button type="button" class="btn btn--link" data-mock-href="{pg("sources")}">Clear search</button></div>',
                           query='prenatal yoga Ajax', tools=sm_tools(matching='0 of 148'), needs=False)
    if state == 'searched':
        notes = f'<p class="sm-note">Recent searches are offered in the search box. <button type="button" class="btn btn--link" data-mock-href="{pg("sources")}">Clear recent searches</button></p>'
        rows = mrow('src_0014', hit='breastfeeding') + mrow('src_0011', hit='breastfeeding') + mrow('src_0004', matched='Matched in note')
        return h + manager(rows, query='breastfeeding', tools=sm_tools(matching='3 of 148', notes=notes), needs=False, foot=pager('Showing 1–3 of 3'))
    if state == 'filtered':
        rows = mrow('src_0001') + mrow('src_0010') + mrow('src_0004')
        counts = dict(all=11, approved=11, attention=1, review=0, rejected=0, retired=0)
        top = (f'<div class="sm-changed" role="status"><p>You changed what “Peel libraries by score” shows.</p>'
               f'<button type="button" class="btn btn--sm">Save</button><button type="button" class="btn btn--sm btn--ghost" data-mock-href="{dl("save-view")}">Save as new view</button></div>')
        return h + manager(rows, counts=counts, view='Peel libraries by score', needs=False, top=top,
                           tools=sm_tools(['Tag is #peel', 'Visibility is Public'], '11 of 148', sort='Score, high first'), foot=pager('Showing 1–3 of 11'))
    if state == 'collection':
        rows = mrow('src_0002') + mrow('src_0001') + mrow('src_0014')
        counts = dict(all=41, approved=41, attention=0, review=0, rejected=0, retired=0)
        notes = '<p class="sm-note">In your order. Drag a source onto another, or press Alt+↑ or Alt+↓ on a row, to move it.</p>'
        return h + manager(rows, counts=counts, needs=False, tools=sm_tools(['Collection is Ready for Oggio'], '41 of 148', notes=notes), foot=pager('Showing 1–3 of 41'))
    if state == 'no-match':
        counts = {k: 0 for k in COUNTS}
        return h + manager('<div class="src-none" role="status"><p><b>No sources match these filters.</b></p><p>Choose another type, topic or category, or clear the filters.</p>'
                           f'<button type="button" class="btn btn--link" data-mock-href="{pg("sources")}">Clear filters</button></div>', counts=counts, needs=False,
                           tools=sm_tools(matching='0 of 148', chosen=('CSV file', '', 'Baby shows and fairs')))
    if state == 'widen':
        counts = {k: 0 for k in COUNTS}
        remedies = [('Visibility is Private', 12), ('Tag is #peel', 11), ('Health is Failing', 9)]
        lis = ''.join(f'<li><span>{t} alone matches {n} sources</span><button type="button" class="btn btn--sm">Remove<span class="sr-only"> {t}</span></button></li>' for t, n in remedies)
        none = ('<div class="src-none sm-none" role="status"><h2>No sources match this view</h2><p>Each filter on its own matches some sources. Remove one to widen the view.</p>'
                f'<ul aria-label="Ways to widen this view">{lis}</ul><button type="button" class="btn btn--link" data-mock-href="{pg("sources")}">Clear filters</button></div>')
        return h + manager(none, counts=counts, needs=False, tools=sm_tools([r[0] for r in remedies], '0 of 148'))
    if state == 'review':
        rows = ''.join(mrow(i) for i in ('src_0005', 'src_0011', 'src_0013'))
        return h + manager(rows, tab='Awaiting review', view='Awaiting review', needs=False, foot=pager('Showing 1–3 of 21 · newest first'))
    if state == 'attention':
        rows = mrow('src_0004') + mrow('src_0009')
        return h + manager(rows, tab='Needs attention', view='Failing', needs=False, foot=pager('Showing 1–2 of 7 · batch runs skip these until you clear them'))
    if state == 'long':
        return h + manager(''.join(mrow(i) for i in PAGE_ROWS), needs=False, foot=pager('Showing 51–100 of 148', prev=True))
    if state == 'edge':
        long = ('src_0042', 'Mississauga Public Library Board · Courtneypark, Meadowvale, Malton and Port Credit branches · babies, toddlers and parents programme calendar',
                'mississaugalibrary.example/branches/courtneypark/programs/babies-and-toddlers/calendar?audience=parents&amp;age=0-36m&amp;view=list',
                'Web page', 'globe', 'good', 'Healthy', 'Approved by rule', 'Every 6 h', 'Next in 5 h 59 min', '1 min ago', '+1,204 · 3,117 changed', '12,480', '99%', None, None)
        m = (True, 100, True, 'Visibility not decided', ['mississauga', 'storytime', 'babies and toddlers under three', 'library'], ['Needs troubleshooting', 'Failing for 213 days'], None)
        rows = source_row(long, marks=m, picked=False) + mrow('src_0004') + mrow('src_0013')
        counts = dict(all=12480, approved=9876, attention=412, review=1999, rejected=187, retired=6)
        return (sources_heading('12,480 sources · 9,876 approved · 1,999 awaiting review · 412 need attention') +
                manager(rows, counts=counts, needs=False, tools=sm_tools(matching='12,480 of 12,480'), foot=pager('Showing 1–50 of 12,480')))
    if state == 'selected':
        rows = ''.join(mrow(i, picked=i in ('src_0005', 'src_0011')) for i in ('src_0005', 'src_0011', 'src_0013'))
        return h + manager(rows, tab='Awaiting review', view='Awaiting review', some_picked=True, needs=False,
                           foot=pager('Showing 1–3 of 21 · newest first'), after=bulk_bar(2, matching=21))
    if state == 'all-matching':
        rows = ''.join(mrow(i, picked=True) for i in PAGE_ROWS[:5])
        return h + manager(rows, all_picked=True, needs=False, foot=pager('Showing 1–50 of 148'), after=bulk_bar(148, every=True))
    if state == 'grouped':
        inner = (f'<section class="src-list" aria-label="Private"><div class="src-line"><h2>Private</h2></div><div class="src-table">{HEADS_PICK}{mrow("src_0013")}</div></section>')
        groups = [('Public', '97 sources · average score 71 · 6 need attention', False),
                  ('Private', '12 sources · average score 64', True),
                  ('Not decided', '39 sources · not scored · 1 needs attention', False)]
        lis = ''.join(f'<li><button type="button" class="sm-group" aria-expanded="{"true" if o else "false"}">{Is("chevron-left" if o else "chevron-right")}'
                      f'<span><b>{n}</b>, {s}</span></button>{inner if o else ""}</li>' for n, s, o in groups)
        groups_html = ('<div class="sm-groups"><div class="cluster"><button type="button" class="btn btn--sm btn--ghost">Expand all</button>'
                       f'<button type="button" class="btn btn--sm btn--ghost">Collapse all</button></div><ul class="sm-group-list">{lis}</ul></div>')
        return h + manager('', heads=False, needs=False, foot=groups_html, tools=sm_tools(group='Visibility'))
    if state == 'dragging':
        rows = ''.join(mrow(i, picked=i in ('src_0001', 'src_0010')) for i in ('src_0001', 'src_0010', 'src_0004'))
        return h + manager(rows, view='Peel libraries by score', some_picked=True, moving=True, needs=False,
                           tools=sm_tools(['Tag is #peel'], '11 of 148', sort='Score, high first'), foot=pager('Showing 1–3 of 11'), after=bulk_bar(2, matching=11))
    if state == 'partly-failed':
        rows = ''.join(mrow(i, picked=i in ('src_0005', 'src_0011')) for i in ('src_0005', 'src_0011', 'src_0013'))
        fail = ('<div class="sm-failure" role="alert"><p><b>Approved 2 of 3 sources.</b> These could not change, and the others did:</p>'
                '<ul><li>GTA Baby &amp; Kids Show: Its terms forbid automated access, so it can’t be approved.</li></ul>'
                '<button type="button" class="btn btn--sm btn--ghost">Dismiss</button></div>')
        return h + manager(rows, tab='Awaiting review', view='Awaiting review', needs=False, some_picked=True,
                           foot=pager('Showing 1–3 of 19 · newest first'), after=bulk_bar(2, matching=19) + fail)
    if state == 'busy':
        rows = ''.join(mrow(i, picked=True) for i in PAGE_ROWS[:5])
        return h + manager(rows, all_picked=True, needs=False, foot=pager('Showing 1–50 of 148'), after=bulk_bar(148, every=True, busy=True))
    if state == 'dense':
        rows = ''.join(mrow(i, focused=i == 'src_0004', fields=('score',)) for i in PAGE_ROWS)
        return h + manager(rows, dense=True, tools=sm_tools(dense=True), foot=pager('Showing 1–50 of 148'))
    return h + manager(''.join(mrow(i) for i in PAGE_ROWS), foot=pager('Showing 1–50 of 148'))


# ── Troubleshoot (L2-072) ──────────────────────────────────────────────────
def troubleshoot_page(state):
    back = (pg('sources'), 'Sources')
    if state == 'loading':
        return heading('Troubleshoot', '&nbsp;', back=back) + '<div class="box">' + skeleton_rows(3) + '</div>'
    if state == 'error':
        return heading('Troubleshoot', '&nbsp;', back=back) + empty('alert', 'Couldn’t load the sources to troubleshoot.', 'The catalog didn’t answer. Jobs carry on; try again in a moment.',
                                                                   btn('Try again', pg('troubleshoot'), '', 'retry'), True)
    if state == 'empty':
        return heading('Troubleshoot', 'Nothing flagged · nothing needs attention', back=back) + empty(
            'check-circle', 'Nothing to troubleshoot', 'No source is flagged for troubleshooting and none needs attention. Flag a source from its row or its drawer to work on it here.',
            btn('Go to sources', pg('sources'), 'btn--primary'))
    step = btn('Previous', None, 'btn--sm', 'chevron-left', ' disabled') + btn('Next', pg('troubleshoot'), 'btn--sm', 'chevron-right')
    runs = ''.join(f'<li><span data-result="bad">{Is("x")}</span><div><a href="{pg("run", "failed")}">{t}</a><p>Returned no items</p></div><span class="src-length">12 s</span></li>'
                   for t in ('Today, 9:58 a.m.', 'Yesterday, 9:57 a.m.', 'Dec 15, 9:58 a.m.'))
    runs += f'<li><span data-result="good">{Is("check")}</span><div><a href="{pg("run")}">Dec 14, 10:02 a.m.</a><p>14 written · 3 left out</p></div><span class="src-length">10 s</span></li>'
    changes = [('Page', '200 · 58 KB', '200 · 61 KB'), ('Selector .class-listing', '14 matches', '0 matches'),
               ('robots.txt', 'Allows /prenatal-classes', 'The same'), ('Adapter', 'generated/src_0004 1.0.0', 'The same')]
    changed = ('<div class="box" style="padding: 0; overflow-x: auto;"><table class="ev-table"><caption class="sr-only">What changed since the last good run</caption>'
               '<thead><tr><th scope="col">What</th><th scope="col">Dec 14, worked</th><th scope="col">Today</th></tr></thead><tbody>'
               + ''.join(f'<tr><td data-label="What"><b>{a}</b></td><td data-label="Dec 14, worked">{b}</td><td data-label="Today">{c}</td></tr>' for a, b, c in changes)
               + '</tbody></table></div>')
    tried = ('<form class="stack"><div class="field"><label class="field__label" for="tried">What you tried</label><textarea class="input textarea" id="tried" rows="2" aria-describedby="tried-help"></textarea>'
             '<p class="field__help" id="tried-help">Kept in the source’s troubleshooting log, newest first, even after the flag is cleared.</p></div>'
             '<div><button type="button" class="btn btn--sm">Add to the log</button></div></form>'
             '<ul class="sample-list"><li>Recorded a new fixture. The classes now load from a script.<small>You · today, 9:40 a.m.</small></li>'
             '<li>Flagged for troubleshooting.<small>You · yesterday, 4:12 p.m.</small></li></ul>')
    tools = (btn('Run now', nt('job-toast', 'info'), 'btn--primary', 'play') + btn('Generate adapter', dl('generate-adapter'), '', 'code') +
             btn('Snooze', None, '', 'clock') + btn('Mark fixed', nt('source-toast', 'success'), '', 'check') + btn('Retire', dl('retire-source'), 'btn--danger-quiet', 'archive'))
    return heading('Troubleshoot', '4 flagged · 7 need attention · failing longest first', back=back) + f'''
      <nav class="cluster cluster--between" aria-label="Sources to troubleshoot" style="margin-top: var(--space-4);"><p class="text-muted">1 of 9</p><div class="cluster">{step}</div></nav>
      <section class="sec" aria-labelledby="ts-name"><div class="cluster cluster--between"><h2 id="ts-name"><a href="{dl("source-drawer", "attention")}">Peel Public Health · prenatal classes</a></h2>{src_status("bad", "Needs attention")}</div>
        <p class="mono text-muted">peelhealth.example/prenatal-classes</p>
        <div class="src-marks"><span class="src-flag">Needs troubleshooting</span><span class="src-flag">Failing for 9 days</span><span class="src-vis" data-vis="Public">Public</span></div>
        <div class="adm-alert" role="alert" style="margin-top: var(--space-4);">{I("alert")}<div><b>Returned no items, 3 runs in a row.</b> The page loads, but the adapter finds no classes on it. Batch runs skip this source until it is fixed.</div></div>
        <div class="cluster" style="margin-top: var(--space-4);">{tools}</div></section>
      <div class="page-grid-2"><section class="sec"><h2>What changed since it last worked</h2>{changed}
        <h2 style="margin-top: var(--space-8);">Last good run</h2><dl class="facts"><div><dt>When</dt><dd><a href="{pg("run")}">Dec 14, 10:02 a.m.</a></dd></div><div><dt>Written</dt><dd>14 events</dd></div><div><dt>Left out</dt><dd>3</dd></div></dl></section>
      <section class="sec src-past" aria-labelledby="ts-runs"><h2 id="ts-runs">Last 10 runs</h2><ul>{runs}</ul><a class="src-text" href="{pg("jobs")}">All its runs</a></section></div>
      <section class="sec"><h2>Troubleshooting log</h2>{tried}</section>'''


# ── Compare and duplicates (L2-075) ────────────────────────────────────────
def compare_page(state):
    back = (pg('sources', 'selected'), 'Sources')

    def tabs(cur):
        return ('<div class="src-tabs" role="group" aria-label="Compare or find duplicates" style="margin-top: var(--space-4);">'
                f'<button type="button" aria-pressed="{"true" if cur == "side" else "false"}" data-mock-href="{pg("compare")}">Side by side</button>'
                f'<button type="button" aria-pressed="{"true" if cur == "dup" else "false"}" data-mock-href="{pg("compare", "duplicates")}">Possible duplicates <span>3</span></button></div>')
    if state == 'loading':
        return heading('Compare sources', '&nbsp;', back=back) + '<div class="box">' + skeleton_rows(4) + '</div>'
    if state == 'error':
        return heading('Compare sources', '&nbsp;', back=back) + empty('alert', 'Couldn’t load these sources.', 'The catalog didn’t answer. Your choice is kept in the address; try again.',
                                                                      btn('Try again', pg('compare'), '', 'retry'), True)
    if state == 'empty':
        return heading('Compare sources', 'Choose 2 to 4 sources in the list, then Compare', back=back) + tabs('side') + empty(
            'sources', 'Choose at least 2 sources', 'Select 2 to 4 sources in the list and choose Compare. Only 1 is chosen now: Mississauga Library · events.',
            btn('Choose sources', pg('sources'), 'btn--primary'))
    if state == 'duplicates':
        sets = [('tpl.example', [('src_0002', 'Toronto Public Library · programs', 95, True), ('src_0031', 'Toronto Public Library · baby time', 62, False)]),
                ('mississaugalibrary.example', [('src_0001', 'Mississauga Library · events', 92, True), ('src_0042', 'Mississauga Library · Courtneypark programmes', 58, False),
                                                ('src_0057', 'Mississauga Library · events (Atom)', None, False)]),
                ('peelhealth.example', [('src_0063', 'Peel Public Health · breastfeeding clinics', 77, True), ('src_0004', 'Peel Public Health · prenatal classes', 41, False)])]
        out = ''
        for dom, items in sets:
            lis = ''.join(f'<li><b>{n}</b><span><span class="mono">{i}</span> · {"Not scored" if s is None else f"Score {s}"}{" · best score" if best else ""}</span>'
                          f'<button type="button" class="btn btn--sm" data-mock-href="{nt("source-toast", "info")}">Keep this one<span class="sr-only">: {n}</span></button></li>' for i, n, s, best in items)
            out += f'<section class="box" aria-label="{dom}"><h2 class="mono">{dom}</h2><p class="text-muted">{len(items)} sources share this domain.</p><ul class="src-due">{lis}</ul></section>'
        return (heading('Compare sources', '3 sets of sources share a domain', back=back) + tabs('dup') +
                '<p class="text-muted" style="margin-block: var(--space-4);">Keep one source of a set, and Fonti rejects the others with the reason “Duplicate of” the one you kept.</p>'
                f'<div class="stack">{out}</div>')
    cols = [('Toronto Public Library · programs', 'tpl.example'), ('Mississauga Library · events', 'mississaugalibrary.example'), ('Brampton Library · events', 'bramptonlibrary.example')]

    def best(v):
        return f'{v} <span class="badge badge--success">Best</span>'
    rows = [('Score', [best('95'), '92', '84']),
            ('Reliability · 40%', [best('100'), best('100'), '97']),
            ('Yield · 25%', ['93', best('100'), '70']),
            ('Freshness · 20%', [best('100'), best('100'), '81']),
            ('Completeness · 15%', ['82', '28', best('86')]),
            ('Health', ['Working', 'Working', 'Working']),
            ('Events written, 30 days', [best('412'), '286', '74']),
            ('Last run', ['4 h ago', '2 h ago', '3 h ago']),
            ('Type', ['JSON API', 'RSS feed', 'Atom feed']),
            ('Topics', [PROFILE] * 3),
            ('Visibility', ['Public', 'Public', '<span class="src-vis" data-vis="Private">Private</span>']),
            ('Favourite', ['Yes', 'Yes', 'No']),
            ('Tags', ['#toronto', '#storytime #peel', '#peel'])]
    head = ''.join(f'<th scope="col">{n}<small class="mono">{a}</small></th>' for n, a in cols)
    body = ''.join(f'<tr><th scope="row">{r}</th>' + ''.join(f'<td data-label="{cols[i][0]}">{v}</td>' for i, v in enumerate(vals)) + '</tr>' for r, vals in rows)
    return (heading('Compare sources', '3 sources side by side', back=back) + tabs('side') +
            '<div class="box" style="padding: 0; overflow-x: auto; margin-top: var(--space-4);" tabindex="0" role="group" aria-label="Comparison"><table class="ev-table"><caption class="sr-only">Three sources side by side</caption>'
            f'<thead><tr><th scope="col">What</th>{head}</tr></thead><tbody>{body}</tbody></table></div>'
            '<p class="text-muted" style="margin-top: var(--space-3);">“Best” marks the best value of each row. The score is out of 100, over the last 30 days of runs.</p>')


# ── Source manager dialogs ─────────────────────────────────────────────────
def name_dialog(kind, state):
    view = kind == 'view'
    dismiss = pg('sources', 'filtered')
    err = 'There is already a view called Peel libraries by score.' if view else 'There is already a collection called Ready for Oggio.'
    value = ('Peel libraries by score' if view else 'Ready for Oggio') if state == 'invalid' else ('Peel, best first' if view else 'Open houses')
    inv = ' aria-invalid="true" aria-describedby="naming-name-help naming-name-err"' if state == 'invalid' else ' aria-describedby="naming-name-help"'
    errp = f'<p class="field__error" id="naming-name-err">{Is("alert")}{err}</p>' if state == 'invalid' else ''
    body = (f'<form id="naming" class="stack"><div class="field"><label class="field__label" for="naming-name">Name</label><input class="input" id="naming-name" name="naming-name" required value="{value}"{inv}>'
            f'<p class="field__help" id="naming-name-help">Use 1 to 60 characters.</p>{errp}</div>'
            + ('<p class="text-muted mono">/sources?tag=peel&amp;visibility=public&amp;sort=-score</p>' if view else '') + '</form>')
    label = 'Save view' if view else 'Create collection'
    foot = btn('Cancel', dismiss) + f'<button type="submit" form="naming" class="btn btn--primary">{label}</button>'
    return dialog('Save this view' if view else 'New collection', body, foot, dismiss, size=' dialog__panel--sm')


def add_filter_dialog(state):
    dismiss = pg('sources', 'filtered')
    fields = ['Visibility', 'Health', 'Review state', 'Favourite', 'Troubleshooting', 'Tag', 'Collection', 'Rating', 'Access']
    field = 'Collection' if state == 'empty' else 'Visibility'
    values = '<option value="" disabled>Nothing to choose yet</option>' if state == 'empty' else '<option>Public</option><option selected>Private</option><option>Not decided</option>'
    body = ('<label class="field"><span class="field__label">Field</span><select class="input" aria-label="Field">'
            + ''.join(f'<option{" selected" if f == field else ""}>{f}</option>' for f in fields) + '</select></label>'
            f'<label class="field"><span class="field__label">Value</span><select class="input" aria-label="Value">{values}</select></label>'
            '<p class="text-muted">Add the same field again to match any of its values. A chip can then be turned into “is not”.</p>')
    add = ('<button type="button" class="btn btn--primary" disabled>Add filter</button>' if state == 'empty'
           else btn('Add filter', pg('sources', 'filtered'), 'btn--primary'))
    return dialog('Add a filter', body, btn('Cancel', dismiss) + add, dismiss, size=' dialog__panel--sm')


def export_dialog(state):
    dismiss = pg('sources')
    checked = ' checked' if state == 'private' else ''
    body = ('<p>Exports the 148 sources this view shows as a JSON file, with no notes and no secrets.</p>'
            f'<label class="sm-check"><input type="checkbox"{checked}>Include private sources</label>'
            '<p class="text-muted">Private sources are for use on this computer only, so they are left out unless you include them.</p>')
    return dialog('Export sources', body, btn('Cancel', dismiss) + btn('Export', None, 'btn--primary'), dismiss, size=' dialog__panel--sm')


def shortcuts_dialog(state):
    dismiss = pg('sources', 'dense')
    keys = [('<kbd>/</kbd>', 'Search'), ('<kbd>j</kbd> <kbd>k</kbd>', 'Next and previous source'), ('<kbd>x</kbd>', 'Select the source'),
            ('<kbd>Enter</kbd>', 'Open the source'), ('<kbd>f</kbd>', 'Mark as favourite'), ('<kbd>t</kbd>', 'Flag for troubleshooting'),
            ('<kbd>Esc</kbd>', 'Clear the selection, or stop a drag'), ('<kbd>Alt</kbd> + <kbd>↑</kbd> <kbd>↓</kbd>', 'Move a view or collection'), ('<kbd>?</kbd>', 'These shortcuts')]
    body = '<dl class="sm-keys">' + ''.join(f'<dt>{k}</dt><dd>{d}</dd>' for k, d in keys) + '</dl><p class="text-muted">No shortcut works while you type in a field.</p>'
    return dialog('Keyboard shortcuts', body, btn('Close', dismiss), dismiss, size=' dialog__panel--sm')


def bulk_reject_dialog(state):
    dismiss = pg('sources', 'selected')
    reason = 'Both are outside the GTA.' if state == 'ready' else ''
    body = ('<p>This changes the 2 sources you chose. Rejected sources never run, and stay rejected if a campaign finds them again.</p>'
            f'<label class="field"><span class="field__label">Why reject them?</span><textarea class="input" rows="2">{reason}</textarea></label>')
    confirm = (btn('Reject 2 sources', pg('sources', 'review'), 'btn--danger') if reason
               else '<button type="button" class="btn btn--danger" disabled>Reject 2 sources</button>')
    return dialog('Reject 2 sources?', body, btn('Cancel', dismiss) + confirm, dismiss, size=' dialog__panel--sm', role='alertdialog')


def bulk_visibility_dialog(state):
    dismiss = pg('sources', 'all-matching')
    body = '<p>This is every source that matches the view, not only the rows on screen.</p>'
    foot = btn('Cancel', dismiss) + btn('Set 148 sources to private', pg('sources', 'busy'), 'btn--primary')
    return dialog('Set 148 sources to private?', body, foot, dismiss, size=' dialog__panel--sm', role='alertdialog')


SM_REQS = ['L2-008', 'L2-055', 'L2-009', 'L2-035', 'L2-058', 'L2-063', 'L2-064', 'L2-065', 'L2-066', 'L2-067', 'L2-068', 'L2-069', 'L2-070',
           'L2-071', 'L2-073', 'L2-074', 'L2-076']
CONFIRM_NA = {'busy': 'The dialog closes once confirmed; the bulk bar then says “Working on … sources…” (pages/sources/busy).'}


# ── Jobs list ──────────────────────────────────────────────────────────────
RUNS = [
    ('run_4822', 'src_0006', 'City of Mississauga · drop-in programs', 'quiet', 'Running', '10:40 a.m.', 'Started 2 min ago', '1 min 50 s', '—', '—', 'running'),
    ('run_4823', 'src_0003', 'EarlyON Peel · calendar', 'quiet', 'Running', '10:41 a.m.', 'Started 1 min ago', '52 s', '—', '—', 'running'),
    ('run_4821', 'src_0001', 'Mississauga Library · events', 'good', 'Succeeded', '10:41 a.m.', 'Today', '38 s', '12', '31', 'default'),
    ('run_4818', 'src_0004', 'Peel Public Health · prenatal classes', 'bad', 'Failed', '9:58 a.m.', 'Today', '12 s', '0', '—', 'failed'),
    ('run_4817', 'src_0002', 'Toronto Public Library · programs', 'good', 'Succeeded', '6:12 a.m.', 'Today', '1 min 4 s', '23', '105', 'default'),
    ('run_4816', 'src_0010', 'Brampton Library · events', 'good', 'Nothing new', '7:30 a.m.', 'Today', '2 s', '0', '0', 'nothing-new'),
    ('run_4815', 'src_0014', 'Toronto Public Health · breastfeeding drop-ins', 'good', 'Succeeded', '10:17 a.m.', 'Today', '9 s', '7', '2', 'default'),
    ('run_4814', 'src_0009', 'Credit Valley stroller walks', 'bad', 'Failed', '10:02 a.m.', 'Today', '4 s', '0', '—', 'failed'),
    ('run_4813', 'src_0007', "Little Steps kids' consignment sale", 'good', 'Succeeded', '9:44 a.m.', 'Today', '6 s', '1', '0', 'default'),
    ('run_4809', 'src_0012', 'York Region · childcare open houses', 'quiet', 'Cancelled', '8:15 a.m.', 'Today', '41 s', '0', '—', 'cancelled'),
]


def run_row(r):
    rid, sid, name, cls, word, at, day, dur, ev, left, st = r
    reason = ''
    if word == 'Failed':
        reason = '<p class="src-reason">' + ('Returned no items' if sid == 'src_0004' else 'Asked for a bot check') + '</p>'
    sym = SRC[sid][4] if sid in SRC else 'globe'
    if word == 'Running':
        go = f'<button type="button" class="src-go" data-mock-href="{dl("cancel-job")}">{Is("stop")}Cancel<span class="sr-only"> {name}</span></button>'
    elif word == 'Failed':
        go = f'<button type="button" class="src-go" data-mock-href="{nt("job-toast", "info")}">{Is("retry")}Retry<span class="sr-only"> {name}</span></button>'
    else:
        go = f'<a class="src-go" href="{pg("run", st)}">Open<span class="sr-only"> {name}</span></a>'
    status = src_status(cls, word) if word != 'Running' else '<span class="src-status src-status--quiet"><span class="sr-only">Status: </span>Running</span>'
    return f'''<article class="src-row{" src-row--reasoned" if reason else ""}">
          <span></span>
          <div class="src-name"><span class="src-symbol">{I(sym)}</span><div><a href="{pg("run", st)}">{name}</a><p class="mono">{rid} · {sid}</p></div></div>
          {status}
          <div class="src-facts"><p class="src-often">{at}<small>{day}</small></p>
          <p class="src-last"><span class="src-word">Took </span>{dur}<small></small></p>
          <p class="src-live"><b>{ev}</b><span class="src-word"> events written</span></p>
          <p class="src-health"><b>{left}</b><span class="src-word"> left out</span></p>{reason}</div>
          {go}</article>'''


JOB_TABS = [('All', 1640), ('Running', 2), ('Queued', 5), ('Succeeded', 1588), ('Failed', 37), ('Cancelled', 8)]


def jobs_list(rows, tab='All', counts=None, foot='', query='', topic=''):
    counts = counts or dict(JOB_TABS)
    tabs = ''.join(f'<button type="button" aria-pressed="{"true" if lab == tab else "false"}">{lab} <span>{counts[lab]:,}</span></button>' for lab, _ in JOB_TABS)
    heads = ('<div class="src-heads"><span></span><span>Source</span><span>Started</span><span>Took</span>'
             '<span>Result</span><span>Written</span><span>Left out</span><span><span class="sr-only">Action</span></span></div>')
    return f'''<section class="src-list" aria-labelledby="all-runs"><div class="src-line"><h2 id="all-runs">Runs, newest first</h2></div>
          <div class="src-tabs" role="group" aria-label="Result">{tabs}</div>
          <div class="src-find"><form class="search" role="search">{I("search")}<input class="input" type="search" aria-label="Search runs by source" placeholder="Search by source" value="{query}"></form>
          {filter_menus([('Topic', TOPIC_CHOICES, topic)]).replace('{href}', pg('jobs'))}</div>
          <div class="src-table">{heads}{rows}</div>{foot}
        </section>'''


def jobs_page(state):
    acts = btn('Run all due', dl('run-due'), 'btn--primary', 'play')
    sub = '2 running · 5 queued · 1,284 events written today'
    if state == 'loading':
        return heading('Jobs', '&nbsp;', acts) + '<section class="src-list" aria-label="Runs"><div class="src-line"><h2>Runs, newest first</h2></div>' + skeleton_rows(6) + '</section>'
    if state == 'error':
        return heading('Jobs', '&nbsp;', acts) + empty('alert', 'Couldn’t load the jobs.', 'The run history didn’t answer. Running jobs carry on; this only affects the list.', btn('Try again', pg('jobs'), '', 'retry'), True)
    if state == 'empty':
        return heading('Jobs', 'Nothing has run yet', btn('Go to sources', pg('sources'), 'btn--primary')) + empty(
            'jobs', 'No jobs yet', 'A job runs once a source is approved and its adapter passes its test. Approve a source, or start a campaign to find some.',
            btn('Go to sources', pg('sources'), 'btn--primary'))
    if state == 'no-results':
        return heading('Jobs', sub, acts) + jobs_list(
            '<div class="src-none"><p><b>No failed runs for “Ajax”.</b></p><p>Clear the search to see every failed run.</p>'
            f'<button type="button" class="btn btn--link" data-mock-href="{pg("jobs")}">Clear search</button></div>', 'Failed', query='Ajax')
    if state == 'running':
        queued = ''.join(f'''<article class="src-row"><span></span><div class="src-name"><span class="src-symbol">{I("clock")}</span><div><a href="{dl("source-drawer")}">{n}</a><p>Queued · waits for {w}</p></div></div>
          <span class="src-status src-status--quiet">Queued</span><div class="src-facts"><p class="src-often">—<small></small></p><p class="src-last">—<small></small></p><p class="src-live"><b>—</b></p><p class="src-health"><b>—</b></p></div>
          <button type="button" class="src-go" disabled>{Is("clock")}Queued<span class="sr-only"> {n}</span></button></article>'''
                         for n, w in [('Toronto Public Library · programs', 'tpl.example'), ('Brampton Library · events', 'a free slot'), ('Mississauga Library · events', 'mississaugalibrary.example')])
        rows = run_row(RUNS[0]) + run_row(RUNS[1]) + queued
        return heading('Jobs', '2 running · 5 queued', btn('Run all due', None, 'btn--primary', 'play', ' disabled aria-disabled="true"')) + jobs_list(rows, 'Running', foot='<p class="text-muted" style="margin-top: var(--space-3);">One job per site at a time. Up to 4 run at once.</p>')
    if state == 'filtered':
        rows = ''.join(run_row(r) for r in RUNS[:4])
        counts = dict(All=1212, Running=2, Queued=5, Succeeded=1181, Failed=23, Cancelled=6)
        return heading('Jobs', sub, acts) + jobs_list(rows, counts=counts, foot=pager('Showing 1–50 of 1,212'), topic=PROFILE)
    if state == 'long':
        rows = ''.join(run_row(r) for r in RUNS[2:]) + ''.join(run_row(r) for r in RUNS[2:5])
        return heading('Jobs', sub, acts) + jobs_list(rows, foot=pager('Showing 51–100 of 1,640', prev=True))
    return heading('Jobs', sub, acts) + jobs_list(''.join(run_row(r) for r in RUNS), foot=pager('Showing 1–50 of 1,640'))


# ── One run ────────────────────────────────────────────────────────────────
EVENTS = [
    ('Baby and me storytime', 'Thu Dec 18 · 10:30–11:00 a.m.', 'Courtneypark Library', 'Mississauga', 'Drop-ins and play', '0'),
    ('Mother Goose rhymes for babies', 'Fri Dec 19 · 10:00–10:45 a.m.', 'Central Library', 'Mississauga', 'Drop-ins and play', '0'),
    ('Prenatal and new parent drop-in', 'Mon Dec 22 · 1:00–3:00 p.m.', 'Malton Library', 'Mississauga', 'Postpartum and parent support', '0'),
    ('Toddler time', 'Sat Dec 20 · 10:30 a.m.', 'Meadowvale Library', 'Mississauga', 'Drop-ins and play', None),
    ('Baby sign language workshop', 'Tue Jan 6 · 6:30–8:00 p.m.', 'Port Credit Library', 'Mississauga', 'Prenatal classes and workshops', None),
]


def event_table(rows):
    body = ''
    for t, when, venue, area, cat, price in rows:
        end_missing = '10:30 a.m.' in when and '–' not in when
        price_cell = f'{price}' if price is not None else '<span class="missing">Not stated</span>'
        when_cell = when + ('<small>No end time stated</small>' if end_missing else '')
        body += (f'<tr><td data-label="Title"><b>{t}</b></td><td data-label="When">{when_cell}</td>'
                 f'<td data-label="Venue">{venue}<small>{area}</small></td><td data-label="Category">{cat}</td><td data-label="Price">{price_cell}</td></tr>')
    return ('<div class="box" style="padding: 0; overflow-x: auto;"><table class="ev-table"><caption class="sr-only">First events in the file</caption>'
            '<thead><tr><th scope="col">title</th><th scope="col">start · end</th><th scope="col">venue · area</th><th scope="col">category</th><th scope="col">price</th></tr></thead>'
            f'<tbody>{body}</tbody></table></div>')


LOG_OK = [
    ('10:41:12', None, 'Run run_4821 started for src_0001 with adapter rss-feed 1.2.0'),
    ('10:41:12', None, 'GET mississaugalibrary.example/robots.txt 200 (cached 3 h ago)'),
    ('10:41:13', None, 'GET mississaugalibrary.example/events.rss 200 412 KB 0.8 s'),
    ('10:41:14', None, 'Parsed 43 items · cursor 2026-12-16T22:05:00Z'),
    ('10:41:49', 'warn', '4 items have no start date and were left out (Undated)'),
    ('10:41:50', None, 'Wrote 12 events to output/gta-pregnancy-early-years/src_0001/20261217T154112Z.json'),
    ('10:41:50', None, 'Run run_4821 succeeded in 38 s'),
]


def log(lines):
    out = ''.join(f'<li{" data-level=\"" + lv + "\"" if lv else ""}><time>{t}</time>{msg}</li>' for t, lv, msg in lines)
    return f'<ol class="run-log" aria-label="Log lines">{out}</ol>'


def run_page(state):
    back = (pg('jobs'), 'Jobs')
    src = SRC['src_0001']
    facts = lambda extra: f'''<dl class="facts">
      <div><dt>Source</dt><dd><a href="{dl("source-drawer")}">{src[1]}</a></dd></div>
      <div><dt>Adapter</dt><dd>rss-feed 1.2.0 · built-in</dd></div>
      <div><dt>Profile</dt><dd><a href="{pg("profile")}">{PROFILE}</a></dd></div>
      {extra}</dl>'''
    if state == 'loading':
        return heading('Run run_4821', '&nbsp;', back=back) + '<div class="box">' + skeleton_rows(3) + '</div>'
    if state == 'error':
        return heading('Run run_4821', '&nbsp;', back=back) + empty('alert', 'Couldn’t load this run.', 'Its record is still in the catalog. Try again in a moment.', btn('Try again', pg('run'), '', 'retry'), True)
    if state == 'running':
        sub = 'City of Mississauga · drop-in programs · started 10:40 a.m., 1 min 50 s ago'
        acts = btn('Cancel', dl('cancel-job'), 'btn--danger-quiet', 'stop')
        body = f'''<div class="box"><div class="camp-progress"><p><span>Reading page 7 of about 12</span><b>214 items so far</b></p>
          <div class="progress progress--indeterminate" role="progressbar" aria-label="Run progress"><div class="progress__bar"></div></div>
          <p class="text-muted" aria-live="polite">Waiting 1 s before the next request to mississauga.example</p></div></div>
          <section class="sec"><h2>Log</h2>{log([("10:40:01", None, "Run run_4822 started for src_0006 with adapter json-api 1.0.3"), ("10:40:02", None, "GET mississauga.example/api/drop-ins?page=1 200 88 KB"), ("10:41:47", None, "GET mississauga.example/api/drop-ins?page=7 200 91 KB"), ("10:41:51", None, "Waiting 1 s · per-host limit")])}</section>'''
        return heading('Run run_4822', sub, acts, back) + '<p class="adm-flag" style="margin-top: var(--space-4);">' + Is('clock') + 'Running</p>' + body
    if state == 'failed':
        sub = 'Peel Public Health · prenatal classes · 9:58 a.m. · 12 s'
        acts = btn('Open source', dl('source-drawer', 'attention'), 'btn--ghost') + btn('Retry', nt('job-toast', 'info'), 'btn--primary', 'retry')
        return heading('Run run_4818', sub, acts, back) + f'''<div class="adm-alert" role="alert">{I("alert")}<div><b>Returned no items.</b> The page loaded, but the adapter found no classes on it. This is the third run in a row, so the source now needs attention and batch runs skip it. The page may have changed its layout: record a new fixture and test the adapter.</div></div>
          <section class="sec"><h2>Log</h2>{log([("9:58:20", None, "Run run_4818 started for src_0004 with adapter generated/src_0004 1.0.0"), ("9:58:21", None, "GET peelhealth.example/prenatal-classes 200 61 KB"), ("9:58:31", "warn", "Selector .class-listing matched 0 elements"), ("9:58:32", "error", "Returned no items · last 3 successful runs returned items"), ("9:58:32", "error", "Source src_0004 marked Needs attention")])}</section>'''
    if state == 'cancelled':
        sub = 'York Region · childcare open houses · 8:15 a.m. · stopped after 41 s'
        return heading('Run run_4809', sub, btn('Run again', nt('job-toast', 'info'), 'btn--primary', 'play'), back) + f'''<div class="box box--quiet"><p><b>Cancelled by you.</b> The job stopped after its current request. No file was written and the source’s cursor is unchanged, so the next run starts where the last good one ended.</p></div>
          <section class="sec"><h2>Log</h2>{log([("8:15:02", None, "Run run_4809 started"), ("8:15:40", None, "GET york.example/childcare/open-houses?page=3 200"), ("8:15:43", "warn", "Cancel requested · finishing the current request"), ("8:15:43", None, "Temporary file deleted · nothing written")])}</section>'''
    if state == 'nothing-new':
        sub = 'Brampton Library · events · 7:30 a.m. · 2 s'
        return heading('Run run_4816', sub, '', back) + f'''<div class="box box--quiet"><p><b>Nothing new.</b> The feed answered “not modified”, so no file was written. The run still counts as successful.</p></div>
          <section class="sec"><h2>Log</h2>{log([("7:30:00", None, "Run run_4816 started"), ("7:30:01", None, "GET bramptonlibrary.example/events.atom 304 Not Modified (If-None-Match)"), ("7:30:01", None, "Run run_4816 succeeded · 0 events")])}</section>'''
    extra_log = []
    if state == 'long':
        extra_log = [(f'10:41:{15 + i:02d}', None, f'Item {i + 1} of 43 · “{EVENTS[i % 5][0]}” · kept') for i in range(30)]
    lines = LOG_OK[:4] + extra_log + LOG_OK[4:]
    sub = f'{src[1]} · {TODAY}, 10:41 a.m. · 38 s'
    acts = btn('Download JSON', None, 'btn--ghost', 'download', ' download') + btn('Run again', nt('job-toast', 'info'), 'btn--primary', 'play')
    return heading('Run run_4821', sub, acts, back) + f'''<p class="src-status src-status--good" style="display: inline-flex; margin-top: var(--space-4);">Succeeded</p>
      <div class="stat-row"><div class="stat"><span class="stat__label">Events written</span><span class="stat__value">12</span><small>9 new · 3 changed</small></div>
        <div class="stat"><span class="stat__label">Items read</span><span class="stat__value">43</span><small>1 request</small></div>
        <div class="stat"><span class="stat__label">Left out</span><span class="stat__value">31</span><small>See why below</small></div>
        <div class="stat"><span class="stat__label">Fields not stated</span><span class="stat__value">5</span><small>Oggio imports these as drafts</small></div></div>
      <div class="page-grid-2"><section class="sec"><div class="sec-line"><h2>First 5 of 12 events</h2></div><p class="text-muted">In Oggio’s event format, ready for Import events.</p>{event_table(EVENTS)}
        <p class="mono text-muted" style="margin-top: var(--space-2);">~/.fonti/output/gta-pregnancy-early-years/src_0001/20261217T154112Z.json</p></section>
      <section class="sec"><h2>Why items were left out</h2><ul class="left-out"><li><span>Ended already</span><b>8</b></li><li><span>Undated</span><b>4</b></li><li><span>Out of scope (ages 4 and up)</span><b>19</b></li><li><span>Outside the area</span><b>0</b></li><li><span>Duplicate in this file</span><b>0</b></li></ul>
        <h2 style="margin-top: var(--space-8);">Details</h2>{facts('<div><dt>Run ID</dt><dd class="mono">run_4821</dd></div><div><dt>Requests</dt><dd>2 · robots.txt from cache</dd></div><div><dt>Cursor saved</dt><dd>Dec 16, 5:05 p.m. EST</dd></div>')}</section></div>
      <section class="sec"><h2>Log</h2>{log(lines)}</section>'''


# ── Dashboard ──────────────────────────────────────────────────────────────
def camp_card(state='running', h='h2', link=True):
    title = f'<a href="{pg("campaign")}">{PROFILE}</a>' if link else PROFILE
    pct = {'running': '34.8', 'waiting': '41.2', 'stopped': '22.0', 'complete': '100'}[state]
    steps = {'running': '412 of 1,184', 'waiting': '488 of 1,184', 'stopped': '261 of 1,184', 'complete': '1,184 of 1,184'}[state]
    word = {'running': ('good', 'Running'), 'waiting': ('quiet', 'Waiting for tomorrow’s budget'), 'stopped': ('quiet', 'Stopped'), 'complete': ('good', 'Plan complete')}[state]
    when = {'running': 'Started Mon Dec 15, 9:00 a.m. · ends Thu Dec 18, 9:00 a.m. · 22 h left',
            'waiting': 'Started Mon Dec 15, 9:00 a.m. · resumes at midnight · 22 h left',
            'stopped': 'Dec 10–11 · stopped by you after 31 h',
            'complete': 'Dec 1–4 · finished in 66 h of 72'}[state]
    return f'''<article class="camp"><div class="cluster cluster--between"><{h}>{title}</{h}>{src_status(*word)}</div><p>{when}</p>
      <div class="camp-progress"><p><span>Plan steps</span><b>{steps}</b></p><div class="progress" role="progressbar" aria-label="Plan steps done" aria-valuenow="{pct}" aria-valuemin="0" aria-valuemax="100"><div class="progress__bar" style="--value: {pct}%; width: {pct}%;"></div></div></div>
      <p>Now: <b>Prenatal classes and workshops · Brampton</b> · 233 candidates · 96 approved by rule · 21 awaiting review · 9,412 events written</p></article>'''


def dashboard_page(state):
    sub = f'{TODAY} · 1 campaign running · 2 jobs running · 5 queued'
    acts = btn('Run all due', dl('run-due'), 'btn--ghost', 'play') + btn('Start a campaign', dl('start-campaign'), 'btn--accent', 'plus')
    if state == 'loading':
        return heading('Dashboard', '&nbsp;', acts) + '<div class="stat-row" aria-hidden="true">' + '<div class="stat"><span class="skeleton skeleton--text"></span><span class="skeleton skeleton--title"></span></div>' * 4 + '</div>' + '<div class="box">' + skeleton_rows(3) + '</div>'
    if state == 'error':
        return heading('Dashboard', '&nbsp;', acts) + empty('alert', 'Couldn’t load the dashboard.', 'Fonti is running, but the catalog didn’t answer. Jobs and campaigns carry on in the background.', btn('Try again', pg('dashboard'), '', 'retry'), True)
    if state == 'empty':
        return heading('Dashboard', f'{TODAY} · nothing running', '') + empty(
            'compass', 'No sources yet.', f'Start a campaign for “{PROFILE}”. It searches the GTA for feeds, APIs and pages, approves the ones that pass every rule and starts collecting events.',
            btn('Start a campaign', dl('start-campaign'), 'btn--accent', 'plus') + btn('Check settings first', pg('settings'), 'btn--ghost'))
    stats = f'''<div class="stat-row">
      <div class="stat"><span class="stat__label">Sources</span><span class="stat__value">148</span><small>89 approved · 21 to review</small></div>
      <div class="stat" data-level="bad"><span class="stat__label">Need attention</span><span class="stat__value">7</span><small><a href="{pg("sources", "attention")}">See them</a></small></div>
      <div class="stat"><span class="stat__label">Jobs</span><span class="stat__value">2</span><small>running · 5 queued</small></div>
      <div class="stat"><span class="stat__label">Events written today</span><span class="stat__value">1,284</span><small>9,412 this campaign</small></div></div>'''
    camp = f'<section class="sec" aria-labelledby="camp-h"><div class="sec-line"><h2 id="camp-h">Campaign</h2><a href="{pg("campaigns")}">All campaigns</a></div><div class="camp-list">{camp_card(h="h3")}</div></section>'
    if state == 'partial':
        camp = f'<section class="sec" aria-labelledby="camp-h"><div class="sec-line"><h2 id="camp-h">Campaign</h2></div><div class="adm-alert" role="alert">{I("alert")}<div><b>Couldn’t load the campaign’s progress.</b> The campaign itself is still running. <button type="button" class="btn btn--link" data-mock-href="{pg("dashboard")}">Try again</button></div></div></section>'
    runs = ''.join(run_row(r) for r in RUNS[:7])
    needs = f'''<section class="src-attention" aria-labelledby="needs-h"><h2 id="needs-h">Needs you</h2><ul>
      <li><span class="src-failed">{Is("alert")}</span><div><a href="{pg("sources", "attention")}">7 sources need attention</a><p>Batch runs skip them until you clear them</p></div><a class="src-action" href="{pg("sources", "attention")}">Open<span class="sr-only"> sources that need attention</span></a></li>
      <li>{Is("shield")}<div><a href="{pg("sources", "review")}">21 sources awaiting review</a><p>Found by the campaign; not approved by rule</p></div><a class="src-action src-action--review" href="{pg("sources", "review")}">Review<span class="sr-only"> sources awaiting review</span></a></li></ul></section>'''
    return (heading('Dashboard', sub, acts) + stats +
            f'<div class="page-grid-2"><div>{camp}<section class="sec" aria-labelledby="runs-h"><div class="sec-line"><h2 id="runs-h">Last runs</h2><a href="{pg("jobs")}">All jobs</a></div><div class="src-table" style="margin-top: var(--space-3);">{runs}</div></section></div>'
            f'<div class="sec">{needs}</div></div>')


# ── Campaigns ──────────────────────────────────────────────────────────────
def campaigns_page(state):
    acts = btn('Start a campaign', dl('start-campaign'), 'btn--accent', 'plus')
    if state == 'loading':
        return heading('Campaigns', '&nbsp;', acts) + '<div class="camp-list">' + '<div class="camp" aria-hidden="true"><span class="skeleton skeleton--title"></span><span class="skeleton skeleton--text"></span><span class="skeleton skeleton--text"></span></div>' * 3 + '</div><p class="sr-only" role="status">Loading…</p>'
    if state == 'error':
        return heading('Campaigns', '&nbsp;', acts) + empty('alert', 'Couldn’t load the campaigns.', 'A running campaign carries on. Try again in a moment.', btn('Try again', pg('campaigns'), '', 'retry'), True)
    if state == 'empty':
        return heading('Campaigns', 'None yet', acts) + empty('compass', 'No campaigns yet', 'A campaign works through a profile’s categories and municipalities for up to 30 days, finding sources and collecting their events.', btn('Start a campaign', dl('start-campaign'), 'btn--primary', 'plus'))
    past = (camp_card('stopped', 'h3', False).replace(PROFILE, PROFILE + ' · campaign 2') +
            camp_card('complete', 'h3', False).replace(PROFILE, PROFILE + ' · campaign 1'))
    return (heading('Campaigns', '1 running · 3 in all', acts) +
            f'<section class="sec" aria-labelledby="now-h"><h2 id="now-h">Running</h2><div class="camp-list">{camp_card(h="h3")}</div></section>'
            f'<section class="sec" aria-labelledby="past-h"><h2 id="past-h">Earlier</h2><div class="camp-list camp-list--two">{past}</div></section>')


MUNIS = ['Mississauga', 'Toronto', 'Brampton', 'Caledon', 'Markham', 'Vaughan']
CATS = ['Prenatal classes and workshops', 'Health care', 'Postpartum and parent support', 'Drop-ins and play',
        'Stroller and fitness', 'Baby shows and fairs', 'Clothing, gear and stroller sales', 'Childcare']
COV = [
    [(4, 61, 'ok'), (9, 140, 'ok'), (1, 3, 'now'), (None,) * 3, (None,) * 3, (None,) * 3],
    [(3, 22, 'ok'), (6, 58, 'ok'), (2, 11, 'ok'), (None,) * 3, (None,) * 3, (None,) * 3],
    [(5, 38, 'ok'), (7, 72, 'ok'), (1, 4, 'low'), (None,) * 3, (None,) * 3, (None,) * 3],
    [(14, 1906, 'ok'), (19, 3204, 'ok'), (6, 611, 'ok'), (0, 0, 'low'), (None,) * 3, (None,) * 3],
    [(3, 47, 'ok'), (4, 66, 'ok'), (0, 0, 'low'), (None,) * 3, (None,) * 3, (None,) * 3],
    [(0, 0, 'low'), (1, 2, 'low'), (None,) * 3, (None,) * 3, (None,) * 3, (None,) * 3],
    [(2, 5, 'ok'), (5, 19, 'ok'), (1, 2, 'low'), (None,) * 3, (None,) * 3, (None,) * 3],
    [(3, 14, 'ok'), (4, 31, 'ok'), (None,) * 3, (None,) * 3, (None,) * 3, (None,) * 3],
]


def coverage(started=True):
    head = ''.join(f'<th scope="col">{m}</th>' for m in MUNIS) + '<th scope="col">19 more</th>'
    rows = ''
    for cat, cells in zip(CATS, COV):
        tds = ''
        for c in cells:
            if not started or c[0] is None:
                tds += '<td data-cov="none">—<span>Not yet</span></td>'
            else:
                label = 'Searching now' if c[2] == 'now' else ('sources' if c[0] != 1 else 'source')
                tds += f'<td data-cov="{c[2]}">{c[0]}<span>{label if c[2] == "now" else f"{c[1]:,} events"}</span></td>'
        rows += f'<tr><th scope="row">{cat}</th>{tds}<td data-cov="none">—<span>Not yet</span></td></tr>'
    legend = ('<p class="legend-row"><span><i style="background: var(--color-success-bg);"></i>Sources found</span>'
              '<span><i style="background: var(--color-danger-bg);"></i>Searched, little or nothing found</span>'
              '<span><i style="box-shadow: inset 0 0 0 2px var(--color-brand-accent);"></i>Searching now</span><span>— Not searched yet</span></p>')
    return f'<div class="coverage" tabindex="0" role="group" aria-label="Coverage by category and municipality"><table><caption class="sr-only">Sources and events found for each category in each municipality</caption><thead><tr><th scope="col">Category</th>{head}</tr></thead><tbody>{rows}</tbody></table></div>{legend}'


def campaign_page(state):
    back = (pg('campaigns'), 'Campaigns')
    title = PROFILE
    if state == 'loading':
        return heading(title, '&nbsp;', back=back) + '<div class="stat-row" aria-hidden="true">' + '<div class="stat"><span class="skeleton skeleton--text"></span><span class="skeleton skeleton--title"></span></div>' * 4 + '</div><div class="box">' + skeleton_rows(4) + '</div>'
    if state == 'error':
        return heading(title, '&nbsp;', back=back) + empty('alert', 'Couldn’t load this campaign.', 'It is still running in the background. Try again in a moment.', btn('Try again', pg('campaign'), '', 'retry'), True)
    stop = btn('Stop', dl('stop-campaign'), 'btn--ghost', 'stop')
    pause_word = {'default': ('good', 'Running'), 'waiting': ('quiet', 'Waiting for tomorrow’s budget'), 'stopped': ('quiet', 'Stopped'),
                  'complete': ('good', 'Plan complete'), 'starting': ('good', 'Running')}[state]
    subs = {'default': 'Campaign 3 · started Mon Dec 15, 9:00 a.m. · ends Thu Dec 18, 9:00 a.m. · 22 h left',
            'waiting': 'Campaign 3 · started Mon Dec 15, 9:00 a.m. · ends Thu Dec 18, 9:00 a.m. · 22 h left',
            'stopped': 'Campaign 3 · started Mon Dec 15, 9:00 a.m. · stopped by you Wed Dec 16, 4:12 p.m.',
            'complete': 'Campaign 3 · Dec 15–17 · plan finished after 49 h of 72',
            'starting': 'Campaign 3 · started 2 min ago · ends Sun Dec 20, 10:40 a.m.'}
    acts = {'default': stop, 'waiting': stop, 'stopped': btn('Resume', nt('campaign-toast', 'info'), 'btn--primary', 'play'),
            'complete': btn('Start another', dl('start-campaign'), 'btn--accent', 'plus'), 'starting': stop}[state]
    nums = {'default': ('412 of 1,184', '34.8', '233', '96 · 21', '89', '9,412'),
            'waiting': ('488 of 1,184', '41.2', '251', '103 · 24', '95', '10,066'),
            'stopped': ('261 of 1,184', '22.0', '148', '61 · 13', '58', '5,120'),
            'complete': ('1,184 of 1,184', '100', '402', '171 · 38', '160', '18,733'),
            'starting': ('3 of 1,184', '0.3', '2', '0 · 0', '0', '0')}[state]
    note = ''
    if state == 'waiting':
        note = f'<div class="adm-alert" role="status" style="background: var(--color-bg-subtle); color: var(--color-fg-default);">{I("clock")}<div><b>Waiting for tomorrow’s budget.</b> Today’s 20,000 requests are used. The campaign resumes at midnight. Sources keep their own schedules.</div></div>'
    if state == 'stopped':
        note = f'<div class="adm-alert" role="status" style="background: var(--color-bg-subtle); color: var(--color-fg-default);">{I("pause")}<div><b>Stopped at step 261.</b> Its state is saved. Resume carries on from here and repeats nothing.</div></div>'
    if state == 'complete':
        note = f'<div class="adm-alert" role="status" style="background: var(--color-success-bg); color: var(--color-success-fg);">{I("check-circle")}<div><b>Plan complete.</b> Every category was searched in all 25 municipalities. Approved sources keep running once a day.</div></div>'
    now = {'default': 'Prenatal classes and workshops in Brampton · query 2 of 4: “prenatal classes Brampton”',
           'waiting': 'Paused before Health care in Caledon', 'stopped': 'Stopped before Drop-ins and play in Brampton',
           'complete': 'Nothing — every step is done', 'starting': 'Prenatal classes and workshops in Mississauga · query 1 of 4'}[state]
    budget = {'default': ('13,208 of 20,000', '66'), 'waiting': ('20,000 of 20,000', '100'), 'stopped': ('0 of 20,000', '0'),
              'complete': ('2,114 of 20,000', '11'), 'starting': ('41 of 20,000', '0.2')}[state]
    return heading(title, subs[state], acts, back) + f'''<p style="margin-top: var(--space-4);">{src_status(*pause_word)}</p>{note}
      <div class="stat-row"><div class="stat"><span class="stat__label">Plan steps</span><span class="stat__value">{nums[0].split(" of ")[0]}</span><small>of 1,184 · {nums[1]}%</small></div>
        <div class="stat"><span class="stat__label">Candidates found</span><span class="stat__value">{nums[2]}</span><small>{nums[3].split(" · ")[0]} approved by rule · {nums[3].split(" · ")[1]} to review</small></div>
        <div class="stat"><span class="stat__label">Working adapters</span><span class="stat__value">{nums[4]}</span><small>tested against a fixture</small></div>
        <div class="stat"><span class="stat__label">Events written</span><span class="stat__value">{nums[5]}</span><small>in Oggio’s format</small></div></div>
      <div class="page-grid-2"><section class="sec" aria-labelledby="cov-h"><h2 id="cov-h">Coverage</h2><p>Sources and events found, by category and municipality. Mississauga and Toronto first.</p>{coverage(state != "starting")}</section>
      <section class="sec" aria-labelledby="now-h"><h2 id="now-h">Now</h2><div class="box"><p>{now}</p>
        <div class="camp-progress" style="margin-top: var(--space-4);"><p><span>Requests today</span><b>{budget[0]}</b></p><div class="progress" role="progressbar" aria-label="Requests used today" aria-valuenow="{budget[1]}" aria-valuemin="0" aria-valuemax="100"><div class="progress__bar" style="width: {budget[1]}%;"></div></div></div>
        <div class="camp-progress" style="margin-top: var(--space-3);"><p><span>Language model today</span><b>{"61%" if state == "default" else budget[1] + "%"}</b></p><div class="progress" role="progressbar" aria-label="Language model budget used today" aria-valuenow="61" aria-valuemin="0" aria-valuemax="100"><div class="progress__bar" style="width: 61%;"></div></div></div></div>
        <div class="box box--quiet"><p><b>{nums[3].split(" · ")[1]} awaiting review.</b> They didn’t pass every automatic approval rule.</p><a href="{pg("sources", "review")}">Review them</a></div></section></div>'''


# ── Profiles ───────────────────────────────────────────────────────────────
def profiles_page(state):
    if state == 'loading':
        return heading('Profiles', '&nbsp;') + '<div class="camp-list"><div class="camp" aria-hidden="true"><span class="skeleton skeleton--title"></span><span class="skeleton skeleton--text"></span></div></div><p class="sr-only" role="status">Loading…</p>'
    if state == 'error':
        return heading('Profiles', '&nbsp;') + empty('alert', 'Couldn’t read the profiles.', 'Fonti reads them from the profiles folder. Check that the folder exists and try again.', btn('Try again', pg('profiles'), '', 'retry'), True)
    if state == 'empty':
        return heading('Profiles', 'None yet') + empty('profiles', 'No profiles yet', 'A profile is a JSON file in the profiles folder that sets what a topic covers, where, and for whom. Add one, then come back.',
                                                     '<p class="mono">~/.fonti/profiles/&lt;profile-id&gt;.json</p>')
    return heading('Profiles', '1 profile · read from ~/.fonti/profiles') + f'''<div class="camp-list">
      <article class="camp"><div class="cluster cluster--between"><h2><a href="{pg("profile")}">{PROFILE}</a></h2>{src_status("good", "Campaign running")}</div>
        <p>Events and activities for people who are pregnant and new parents, through the child’s third birthday, across the GTA.</p>
        <dl class="facts facts--3"><div><dt>ID</dt><dd>{PROFILE_ID}</dd></div><div><dt>Sources</dt><dd>148 · 89 approved</dd></div><div><dt>Automatic approval</dt><dd>On</dd></div>
          <div><dt>Area</dt><dd>25 municipalities</dd></div><div><dt>Categories</dt><dd>8</dd></div><div><dt>Last campaign</dt><dd>Running · 22 h left</dd></div></dl></article></div>'''


def profile_page(state):
    back = (pg('profiles'), 'Profiles')
    sub = f'{PROFILE_ID} · profiles/{PROFILE_ID}.json'
    if state == 'loading':
        return heading(PROFILE, '&nbsp;', back=back) + '<div class="box">' + skeleton_rows(4) + '</div>'
    if state == 'error':
        return heading(PROFILE, '&nbsp;', back=back) + empty('alert', 'Couldn’t read this profile.', 'The file couldn’t be opened. Check that it is still in the profiles folder.', btn('Try again', pg('profile'), '', 'retry'), True)
    if state == 'invalid':
        return heading(PROFILE, sub, '', back) + f'''<div class="alert alert--danger form-summary" role="alert" tabindex="-1" style="margin-top: var(--space-6);">{I("alert")}<div class="alert__body"><p class="alert__title">This profile has 2 problems, so nothing can run for it</p>
          <ul><li><code>$.categories[3].name</code> is missing. Every category needs a name.</li><li><code>$.campaign.maxRequestsPerDay</code> is 150,000. The most is 100,000.</li></ul>
          <p>Fix the file and save it. Fonti reads it again within a few seconds.</p></div></div>'''
    sw_state = ' checked'
    status = ''
    if state == 'submitting':
        status = '<span class="inline-status" role="status"><span class="spinner" aria-hidden="true"></span>Saving…</span>'
    if state == 'success':
        status = f'<span class="saved-note" role="status">{Is("check")}Saved. New candidates now wait for your review.</span>'
        sw_state = ''
    disabled = ' disabled' if state == 'submitting' else ''
    cats = ''.join(f'<li><b>{c}</b><small>{d}</small></li>' for c, d in [
        (CATS[0], 'Prenatal classes, birth preparation, infant care and feeding workshops'),
        (CATS[1], 'Scheduled clinics only: breastfeeding, immunization, prenatal and postnatal drop-ins'),
        (CATS[2], 'Postpartum groups, new parent circles, peer support'),
        (CATS[3], 'EarlyON, library and recreation centre drop-ins; each session is one event'),
        (CATS[4], 'Stroller walks, postnatal fitness, parent and baby yoga'),
        (CATS[5], 'Baby, maternity and family shows'),
        (CATS[6], 'Consignment and resale sales of children’s clothing, gear and strollers'),
        (CATS[7], 'Open houses, information sessions, registration openings, new centres')])
    return heading(PROFILE, sub, '', back) + f'''<div class="page-grid-2"><div>
      <section class="sec"><h2>Scope</h2><div class="box"><dl class="facts">
        <div><dt>Audience</dt><dd>People who are pregnant and new parents; mothers first, partners welcome</dd></div>
        <div><dt>Life stages</dt><dd>Pregnancy, birth and newborn, first year, toddlers to the third birthday</dd></div>
        <div><dt>Time zone</dt><dd>America/Toronto</dd></div><div><dt>Excludes</dt><dd>Ages 4 and up, professional training, adults without a baby</dd></div></dl></div></section>
      <section class="sec"><h2>Categories, in order</h2><p>An event takes the first category it fits.</p><ol class="cat-list">{cats}</ol></section>
      <section class="sec"><h2>Area</h2><p>25 municipalities, searched in this order.</p><ul class="chips-inline">{"".join(f"<li>{m}</li>" for m in ["Mississauga", "Toronto", "Brampton", "Caledon", "Markham", "Vaughan", "Oakville", "Richmond Hill", "Burlington", "Oshawa", "Whitby", "Milton", "Ajax", "Clarington", "Pickering", "Newmarket", "Halton Hills", "Aurora", "Whitchurch-Stouffville", "Georgina", "East Gwillimbury", "King", "Scugog", "Uxbridge", "Brock"])}</ul></section></div>
      <div><section class="sec"><h2>Automatic approval</h2><div class="box"><form class="stack">
        <label class="switch"><input type="checkbox" role="switch"{sw_state}{disabled} aria-describedby="auto-help"><span>Approve sources that pass every rule</span></label>
        <p class="field__help" id="auto-help">Open access, robots.txt allows it, terms allow it or say nothing, and its sample has a future event in the area and in scope. Anything in doubt waits for you.</p>{status}</form></div></section>
      <section class="sec"><h2>Campaign defaults</h2><div class="box"><dl class="facts"><div><dt>Duration</dt><dd>72 h</dd></div><div><dt>Requests a day</dt><dd>20,000</dd></div><div><dt>Language model a day</dt><dd>2,000,000 tokens</dd></div><div><dt>Source schedule</dt><dd>Once a day</dd></div></dl></div></section>
      <section class="sec"><h2>Seed queries</h2><ul class="chips-inline"><li>prenatal classes {{municipality}}</li><li>hospital birth centre prenatal classes {{municipality}}</li><li>breastfeeding clinic {{municipality}}</li><li>midwifery community health centre prenatal postnatal drop-in {{municipality}}</li><li>postpartum new parent support group {{municipality}}</li><li>EarlyON drop-in calendar {{municipality}}</li><li>public library baby storytime {{municipality}}</li><li>recreation centre parent and tot drop-in {{municipality}}</li><li>stroller fitness postnatal class {{municipality}}</li><li>baby and maternity show {{municipality}}</li><li>kids consignment sale {{municipality}}</li><li>licensed child care open house registration {{municipality}}</li></ul></section></div></div>'''


# ── Settings ───────────────────────────────────────────────────────────────
def settings_page(state):
    sub = 'Saved in ~/.fonti/config.json on this computer'
    if state == 'loading':
        return heading('Settings', '&nbsp;') + '<div class="form-col" aria-hidden="true">' + '<div class="box"><span class="skeleton skeleton--title"></span><span class="skeleton skeleton--text"></span><span class="skeleton skeleton--text"></span></div>' * 3 + '</div><p class="sr-only" role="status">Loading…</p>'
    if state == 'error':
        return heading('Settings', '&nbsp;') + empty('alert', 'Couldn’t read the settings.', 'Fonti couldn’t open ~/.fonti/config.json. Check that the file isn’t open elsewhere and try again.', btn('Try again', pg('settings'), '', 'retry'), True)
    contact = 'https://quinntynebrown.com'
    delay = '1'
    err_contact = err_delay = ''
    inv_c = inv_d = ''
    summary = ''
    first = ''
    if state == 'first-run':
        contact = ''
        first = f'<div class="alert alert--warning" role="status" style="margin-top: var(--space-6);">{I("triangle")}<div class="alert__body"><p class="alert__title">Add a contact before Fonti makes any request</p><p>Sites see it in Fonti’s user agent, so they can reach you if something goes wrong.</p></div></div>'
    if state == 'invalid':
        contact = 'quinn'
        delay = '0.5'
        inv_c = ' aria-invalid="true" aria-describedby="contact-help contact-err"'
        inv_d = ' aria-invalid="true" aria-describedby="delay-help delay-err"'
        err_contact = f'<p class="field__error" id="contact-err">{Is("alert")}Enter an email address or a web address, like you@example.com or https://example.com.</p>'
        err_delay = f'<p class="field__error" id="delay-err">{Is("alert")}Enter at least 1 second.</p>'
        summary = f'<div class="alert alert--danger form-summary" role="alert" tabindex="-1">{I("alert")}<div class="alert__body"><p class="alert__title">2 things to fix</p><ul><li><a href="#contact">Contact</a></li><li><a href="#delay">Time between requests to one site</a></li></ul></div></div>'
    ro = ' readonly' if state == 'submitting' else ''
    if not inv_c:
        inv_c = ' aria-describedby="contact-help"'
    if not inv_d:
        inv_d = ' aria-describedby="delay-help"'
    save = '<button type="submit" class="btn btn--primary">Save settings</button>'
    if state == 'submitting':
        save = '<button type="submit" class="btn btn--primary" aria-busy="true" disabled><span class="spinner" aria-hidden="true"></span>Saving…</button>'
    if state == 'success':
        save += f'<span class="saved-note" role="status">{Is("check")}Saved at 10:44 a.m. New requests use these settings.</span>'
    return heading('Settings', sub) + first + f'''<form class="form-col" novalidate>{summary}
      <fieldset><legend>How Fonti identifies itself</legend>
        <div class="field"><label class="field__label" for="contact">Contact (required)</label><input class="input" id="contact" type="text" value="{contact}"{inv_c}{ro} autocomplete="url">
          <p class="field__help" id="contact-help">An email or web address. Every request says <code>Fonti/0.1 (+{contact or "your contact"})</code>.</p>{err_contact}</div></fieldset>
      <fieldset><legend>Requests</legend>
        <div class="field"><label class="field__label" for="delay">Time between requests to one site, in seconds</label><input class="input" id="delay" type="number" min="1" step="0.5" value="{delay}"{inv_d}{ro}>
          <p class="field__help" id="delay-help">At least 1. A site’s robots.txt or stated limit can make it slower, never faster.</p>{err_delay}</div>
        <div class="field"><label class="field__label" for="max-day">Requests a day for each campaign</label><input class="input" id="max-day" type="number" min="1" max="100000" value="20000" aria-describedby="max-help"{ro}>
          <p class="field__help" id="max-help">Up to 100,000. A campaign waits for the next day when it runs out.</p></div></fieldset>
      <fieldset><legend>Language model</legend>
        <div class="field"><label class="field__label" for="model">Model</label><select class="select" id="model" aria-describedby="model-help"{" disabled" if ro else ""}><option>Anthropic · claude-sonnet-5-5</option><option>Anthropic · claude-haiku-5-5</option></select>
          <p class="field__help" id="model-help">The Claude Code agent on this computer answers with it, signed in with your own Claude account. Fonti needs no API key.</p></div>
        <div class="field"><label class="field__label" for="tokens">Tokens a day</label><input class="input" id="tokens" type="number" value="2000000"{ro}></div></fieldset>
      <fieldset><legend>This computer</legend><dl class="facts"><div><dt>Data folder</dt><dd><span class="mono">~/.fonti</span> (set <span class="mono">FONTI_HOME</span> to change it)</dd></div><div><dt>Web interface</dt><dd><span class="mono">127.0.0.1:4590</span> · this computer only</dd></div></dl></fieldset>
      <div class="form-actions">{save}</div></form>''' + agent_section(state)


# ── The agent (L2-097) ──────────────────────────────────────────────────────
AGENT_JOBS = [
    ('agent_0014', 'Search', 'running', 'Queued 10:52 a.m.', '—', 'prenatal classes Toronto'),
    ('agent_0013', 'Ask', 'queued', 'Queued 10:52 a.m.', '—', 'Waiting for the agent'),
    ('agent_0012', 'Ask', 'succeeded', 'Queued 10:51 a.m.', '18 s', '{"events":true,"reason":"Lists dated drop-in classes"}'),
    ('agent_0011', 'Search', 'failed', 'Queued 10:44 a.m.', '5 min', 'Claude Code took longer than 300 seconds.'),
    ('agent_0010', 'Search', 'succeeded', 'Queued 10:41 a.m.', '41 s', '{"hits":[{"url":"https://www.toronto.ca/…","title":"Prenatal classes"}…'),
]
AGENT_PILL = {'running': ('src-status--good', 'Running'), 'queued': ('src-status--quiet', 'Queued'), 'succeeded': ('src-status--good', 'Succeeded'), 'failed': ('src-status--bad', 'Failed')}


def agent_job_rows(rows, remote):
    out = ''
    for jid, kind, status, queued, took, summary in rows:
        cls, label = AGENT_PILL[status]
        dot = '<span class="spinner spinner--sm" aria-hidden="true"></span>' if status == 'running' else ''
        out += (f'<tr><td data-label="ID" class="mono">{jid}</td><td data-label="Kind">{kind}</td>'
                f'<td data-label="Status"><span class="src-status {cls}">{dot}{label}</span></td><td data-label="Ran on">{"—" if status == "queued" else "Tutti" if remote and status != "failed" else "Here"}</td><td data-label="Queued">{queued}</td><td data-label="Took">{took}</td>'
                f'<td data-label="Summary"{" class=\"text-danger\"" if status == "failed" else ""}>{summary}</td></tr>')
    return out


def agent_section(state):
    if state in ('loading', 'error'):
        return ''
    facts = {
        'online': ('src-status--good', 'Online', 'Last seen 4 seconds ago', 'Claude Code 2.1.353 at <span class="mono">~/.local/bin/claude</span>', 'agent_0014', None),
        'offline': ('src-status--quiet', 'Offline', 'Last seen 3 minutes ago', 'Claude Code 2.1.353 at <span class="mono">~/.local/bin/claude</span>', 'None',
                    ('warning', 'The Claude Code agent is not running. Install it with node scripts/install.mjs.', 'Campaigns pause at their next checkpoint until it is back.')),
        'missing': ('src-status--bad', 'Claude Code not found', 'Last seen 2 seconds ago', 'Not found in FONTI_CLAUDE_BIN, ~/.local/bin, /opt/homebrew/bin, /usr/local/bin or PATH', 'None',
                    ('warning', 'Install Claude Code and sign in once with claude.', 'Until then each job fails. fonti agent finds it without a restart of Fonti.')),
    }
    key = {'agent-offline': 'offline', 'agent-missing': 'missing'}.get(state, 'online')
    cls, label, seen, claude, current, alert = facts[key]
    note = ''
    if alert:
        note = f'<div class="alert alert--{alert[0]}" role="status">{I("triangle")}<div class="alert__body"><p class="alert__title">{alert[1]}</p><p>{alert[2]}</p></div></div>'
    queued, running = (('1', '1') if key == 'online' else ('3', '0'))
    remote = state.startswith('tutti-')
    fallback = state == 'tutti-offline'
    feedback = {'tutti-saved': 'Saved. New jobs run on Tutti.', 'tutti-error': 'Enter an HTTPS address without a path or credentials.'}.get(state, '')
    extra = ''
    if remote:
        reach = {'tutti-offline': 'Offline', 'tutti-refusing': 'Refusing Fonti', 'tutti-missing': 'Refusing Fonti'}.get(state, 'Online')
        extra = f"""<label class="field">Tutti address<input class="input" type="url" value="{'http' if state == 'tutti-error' else 'https'}://tutti.local"></label>
          <p role="status">Tutti · <span class="src-status {'src-status--good' if reach == 'Online' else 'src-status--bad'}">{reach}</span></p>
          <p class="text-muted">{'Set' if state == 'tutti-missing' else 'Fonti reads'} <code>TUTTI_TOKEN</code> in the environment that runs Fonti.</p>
          <fieldset class="form-col"><legend>When Tutti is unavailable</legend>
          <label><input type="radio" name="policy"{'' if fallback else ' checked'}> Wait for Tutti</label>
          <label><input type="radio" name="policy"{' checked' if fallback else ''}> Run here instead</label></fieldset>"""
    if state == 'agent-empty':
        jobs = empty('clock', 'No agent jobs yet', 'A campaign or discovery queues them. Each one shows here as it is queued, runs and ends.')
    else:
        rows = AGENT_JOBS if key == 'online' else [r for r in AGENT_JOBS if r[2] != 'running']
        jobs = ('<div class="box" style="padding: 0; overflow-x: auto;"><table class="ev-table" style="min-width: 42rem;"><caption class="sr-only">Recent agent jobs, newest first</caption>'
                '<thead><tr><th scope="col">ID</th><th scope="col">Kind</th><th scope="col">Status</th><th scope="col">Ran on</th><th scope="col">Queued</th><th scope="col">Took</th><th scope="col">Summary</th></tr></thead>'
                f'<tbody>{agent_job_rows(rows, remote)}</tbody></table></div>' + pager('Showing 1–5 of 5'))
    return f'''<section class="form-col" aria-labelledby="agent-title" id="agent" style="margin-top: var(--space-8);">
      <div style="display: flex; align-items: center; gap: var(--space-3);"><h2 id="agent-title">Agent</h2><span class="src-status {cls}">{label}</span></div>
      <form class="form-col">
        <fieldset class="form-col"><legend>Run agent jobs</legend>
        <label><input type="radio" name="queue"{'' if remote else ' checked'}> Here</label>
        <label><input type="radio" name="queue"{' checked' if remote else ''}> Tutti</label></fieldset>
        {extra}<div class="form-actions"><button class="btn btn--primary">{'Saving…' if state == 'tutti-saving' else 'Save agent settings'}</button></div>
        <p role="status">{feedback}</p></form>
      <h3>Local agent</h3>{note}
      <dl class="facts" style="display: grid; grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr)); gap: var(--space-4);"><div><dt>Last seen</dt><dd>{seen}</dd></div>
        <div><dt>Claude Code</dt><dd>{claude}</dd></div><div><dt>Queued</dt><dd>{queued}</dd></div><div><dt>Running</dt><dd>{running}</dd></div><div><dt>Running now</dt><dd class="mono">{current}</dd></div></dl>
      <h3>Recent jobs</h3>{jobs}</section>'''


# ── Pages outside the shell and error pages ────────────────────────────────
def entry(title, text, extra='', code='127.0.0.1:4590'):
    return f'''<main id="main" class="adm-entry">
  <section><header>{logo()}</header>
    <div class="adm-entry__form"><h1>{title}</h1><p>{text}</p>{extra}</div>
    <footer><span class="mono">{code}</span> · this computer only</footer>
  </section>
  <aside class="entry-aside"><p>Fonti runs on this computer.</p><p>Start it with <code>fonti serve</code>. It prints a one-time link that signs this browser in.</p></aside>
</main>'''


def sign_in_page(state):
    if state == 'default':
        return entry('Signing you in…', 'Exchanging the one-time link from your terminal for a session in this browser.',
                     '<p class="inline-status" role="status"><span class="spinner" aria-hidden="true"></span>This takes a second.</p>')
    if state == 'used':
        return entry('This link was already used', 'Each link from <code>fonti serve</code> signs in one browser, once. To sign in again, stop Fonti with Ctrl+C and run <code>fonti serve</code> to get a new link.',
                     f'<a class="btn btn--block" href="{pg("dashboard")}">Go to Fonti</a><small>If this browser is already signed in, that works.</small>')
    if state == 'missing':
        return entry('Open Fonti from your terminal', 'This browser isn’t signed in. Use the link that <code>fonti serve</code> printed when it started; it opens Fonti and signs you in.',
                     '<pre class="src-code">Fonti is running at http://127.0.0.1:4590\nOpen this link to sign in: http://127.0.0.1:4590/sign-in?token=…</pre>')
    return entry('Couldn’t sign you in', 'Fonti didn’t answer. Check that it is still running in your terminal, then try the link again.',
                 f'<button type="button" class="btn btn--block" data-mock-href="{pg("sign-in")}">{Is("retry")}Try again</button>')


def forbidden_page(state):
    return entry('Fonti only answers on this computer', 'This address isn’t one Fonti accepts. Open it as <code>http://127.0.0.1:4590</code> or <code>http://localhost:4590</code>.',
                 '<small>Fonti refuses other host names so that no web page can reach it through your browser.</small>')


def not_found_page(state):
    return heading('Page not found', 'Nothing lives at /sources/src_9999') + empty('search', 'This page doesn’t exist', 'The source may have been removed from the catalog, or the address has a typo.', btn('Go to sources', pg('sources'), 'btn--primary'))


def server_error_page(state):
    return heading('Something went wrong', 'Error reference F-500-7c2e') + empty('alert', 'Fonti hit an error showing this page', 'Your sources, jobs and campaigns are safe; this only affected the page. Details are in today’s log at ~/.fonti/logs/fonti-2026-12-17.log.',
                                                                                   btn('Reload', pg('dashboard'), 'btn--primary', 'retry') + btn('Go to the dashboard', pg('dashboard'), 'btn--ghost'), True)


# ── Pages registry ─────────────────────────────────────────────────────────
# ── Tags (L2-077, L2-078) ──────────────────────────────────────────────────
TAG_COLOURS = ['Spring', 'Sky', 'Amber', 'Plum', 'Clay', 'Slate']
# name, colour, meaning, made on (None for a tag from before Fonti kept the time)
TAGS = [
    ('Prenatal', 'plum', 'Classes and care before birth.', 'May 2'), ('Toronto', 'sky', 'Within the City of Toronto.', 'May 2'),
    ('EarlyON', 'spring', 'Ontario EarlyON child and family centres.', 'May 4'), ('Newborn', 'amber', 'For babies up to 3 months.', 'May 6'),
    ('Postpartum', 'clay', 'Support for parents after birth.', 'May 6'), ('Free', 'spring', 'No fee to attend.', 'May 9'),
    ('Drop-in', 'slate', 'No registration needed.', 'May 9'), ('Drop-ins', 'slate', '', 'Jun 1'), ('Online', 'sky', 'Held by video call.', 'May 12'),
    ('Library', 'amber', 'Run by a public library.', 'May 14'), ('Peel', 'clay', 'Mississauga, Brampton and Caledon.', 'May 15'),
    ('Breastfeeding', 'plum', '', 'May 20'), ('For fathers', 'slate', 'Groups aimed at dads.', 'Jun 10'), ('Twins', 'amber', '', 'Jun 12'),
]
# What holds each tag in the design's example: 7 sources, 4 job runs and 3 campaigns.
TAGGED = [
    ('s', 'Prenatal Toronto Free'), ('s', 'Prenatal Toronto Online'), ('s', 'EarlyON Toronto Drop-in Free Newborn'), ('s', 'Prenatal Peel Free'),
    ('s', 'Library Peel Drop-ins Newborn'), ('s', 'Breastfeeding Online Postpartum'), ('s', 'Library Toronto Drop-in Free'),
    ('j', 'Prenatal Toronto'), ('j', 'Prenatal Toronto Online'), ('j', 'EarlyON Toronto'), ('j', 'Prenatal Peel'),
    ('c', 'Prenatal Toronto Free'), ('c', 'Postpartum Breastfeeding Newborn Online'), ('c', 'Peel Drop-ins Drop-in'),
]
TAG_REQS = ['L2-078', 'L2-082', 'L2-077', 'L2-058', 'L2-059']
TAG_ORDER = {t[0]: i for i, t in enumerate(TAGS)}


def tag_use(name):
    return tuple(sum(1 for k, held in TAGGED if k == kind and name in held.split(' ')) for kind in 'sjc')


def pill(name, colour, sm=False):
    return f'<span class="tag-pill{" tag-pill--sm" if sm else ""}" data-colour="{colour}">{name}</span>'


def tag_row(name, colour, meaning, made, use=None):
    use = tag_use(name) if use is None else use
    mean = f'<p>{meaning}</p>' if meaning else '<p data-none>No description</p>'
    counts = ''.join(f'<span role="cell" class="tag-count"{" data-zero" if n == 0 else ""}><span>{lab} </span><b>{n}</b></span>'
                     for lab, n in zip(('Sources', 'Jobs', 'Campaigns'), use))
    by = f'You · {made}' if made else 'You'
    return (f'<div role="row" class="tag-row"><div role="cell" class="tag-row__tag"><a class="tag-find" href="{pg("tags")}" aria-label="Find records tagged {name}" title="Find records tagged {name}">{pill(name, colour)}</a>{mean}</div>{counts}'
            f'<span role="cell" class="tag-row__by">{by}</span><span role="cell" class="tag-row__acts">'
            f'<button type="button" class="btn btn--ghost btn--icon" aria-label="Rename or edit {name}" title="Rename or edit" data-mock-href="{dl("edit-tag")}">{I("pencil")}</button>'
            f'<button type="button" class="btn btn--ghost btn--icon" aria-label="Merge {name} into another tag" title="Merge into another tag" data-mock-href="{dl("merge-tag")}">{I("merge")}</button>'
            f'<button type="button" class="btn btn--ghost btn--icon" data-danger aria-label="Delete {name}" title="Delete" data-mock-href="{dl("delete-tag", "default" if sum(use) else "unused")}">{I("trash")}</button></span></div>')


def tags_heading(n=len(TAGS), tab='find'):
    sub = f'<span class="tag-lock">{I("lock")}Only you · {n} tag{"" if n == 1 else "s"} across sources, jobs and campaigns</span>' if n is not None else '<span class="tag-lock">' + I("lock") + 'Only you</span>'
    tabs = ''.join(f'<button type="button" class="tab" role="tab" id="tab-{k}" aria-controls="panel-{k}" aria-selected="{"true" if k == tab else "false"}"'
                   f'{"" if k == tab else " tabindex=\"-1\""} data-mock-href="{pg(scr)}">{lab}</button>'
                   for k, lab, scr in (('find', 'Find by tag', 'tags'), ('manage', 'Manage tags', 'tags-manage')))
    return (heading('Tags', sub, btn('New tag', dl('new-tag'), 'btn--primary', 'plus')) +
            f'<div class="tabs tag-tabs" role="tablist" aria-label="Tags">{tabs}</div>')


def tag_panel(tab, inner):
    return f'<div id="panel-{tab}" role="tabpanel" aria-labelledby="tab-{tab}" tabindex="0">{inner}</div>'


# ── Find by tag (L2-079) ────────────────────────────────────────────────────
# The design's 14 records, told with Fonti's cast: kind, title, status, tone, context, tags, private.
RECORDS = [
    ('source', 'Toronto Public Health · prenatal classes', 'Healthy', '', 'torontopublichealth.example/prenatal', 'Prenatal Toronto Free', False),
    ('source', 'Mount Sinai · prenatal classes', 'Healthy', '', 'sinaihealth.example/patient-education', 'Prenatal Toronto Online', True),
    ('source', 'EarlyON Toronto · programs', 'Healthy', '', 'toronto.example/data/earlyon', 'EarlyON Toronto Drop-in Free Newborn', False),
    ('source', 'Peel Public Health · prenatal classes', 'Needs attention', 'bad', 'peelregion.example/health', 'Prenatal Peel Free', False),
    ('source', 'Brampton Library · storytimes', 'Needs attention', 'bad', 'bramptonlibrary.example/events', 'Library Peel Drop-ins Newborn', False),
    ('source', 'La Leche League Canada · online meetings', 'Healthy', '', 'lllc.example/meetings', 'Breastfeeding Online Postpartum', False),
    ('source', 'Toronto Public Library · events', 'Healthy', '', 'torontopubliclibrary.example/rss', 'Library Toronto Drop-in Free', False),
    ('job', 'Toronto Public Health · prenatal classes', 'Succeeded', '', 'Started 2 h ago · 14 events', 'Prenatal Toronto', False),
    ('job', 'Mount Sinai · prenatal classes', 'Failed', 'bad', 'Started 20 min ago · HTTP 403 Forbidden', 'Prenatal Toronto Online', False),
    ('job', 'EarlyON Toronto · programs', 'Succeeded', '', 'Started 1 h ago · 506 events', 'EarlyON Toronto', False),
    ('job', 'Peel Public Health · prenatal classes', 'Succeeded', '', 'Started 3 h ago · 12 events', 'Prenatal Peel', False),
    ('campaign', PROFILE, 'Running', '', 'Campaign 3 · 233 sources found · started Dec 15', 'Prenatal Toronto Free', False),
    ('campaign', PROFILE, 'Finished', '', 'Campaign 2 · 17 sources found · started Nov 24', 'Postpartum Breastfeeding Newborn Online', False),
    ('campaign', PROFILE, 'Stopped', 'warn', 'Campaign 1 · 9 sources found · started Nov 3', 'Peel Drop-ins Drop-in', False),
]
KINDS = (('source', 'Source', 'Sources', 'sources', 'sources'), ('job', 'Job', 'Jobs', 'jobs', 'run'), ('campaign', 'Campaign', 'Campaigns', 'campaigns', 'campaign'))
TAG_COLOUR = {t[0]: t[1] for t in TAGS}
FIND_REQS = ['L2-079', 'L2-080', 'L2-081', 'L2-077', 'L2-074', 'L2-058', 'L2-059', 'L2-060']


def rec_tags(r):
    return r[5] if isinstance(r[5], list) else r[5].split(' ') if r[5] else []


def tag_names(names, word):
    q = [f'‘{n}’' for n in names]
    return q[0] if len(q) == 1 else f'{", ".join(q[:-1])} {word} {q[-1]}'


def found_records(has, out, any_, text=''):
    """Left-out tags always win; with no tag needed, everything matches (L2-079)."""
    rows = []
    for r in RECORDS:
        held = rec_tags(r)
        if any(t in held for t in out):
            continue
        if has and not (any(t in held for t in has) if any_ else all(t in held for t in has)):
            continue
        if text and text.lower() not in r[1].lower() and not any(text.lower() in t.lower() for t in held):
            continue
        rows.append(r)
    return rows


def chosen_pill(name, out=False):
    label = f'Stop leaving out {name}' if out else f'Remove {name}'
    return (f'<span class="tag-chosen" data-colour="{TAG_COLOUR[name]}"{" data-out" if out else ""}>{"<b>NOT</b>" if out else ""}<span>{name}</span>'
            f'<button type="button" aria-label="{label}" title="{label}">{I("x")}</button></span>')


def tag_query(has, out, any_):
    parts = []
    if len(has) == 1:
        parts.append(f'tags has "{has[0]}"')
    elif has:
        parts.append(f'tags has {"any" if any_ else "all"} ({", ".join(chr(34) + n + chr(34) for n in has)})')
    parts += [f'not tags has "{n}"' for n in out]
    return ' and '.join(parts) or 'No tags chosen — showing everything'


def tag_menu(has, out, text):
    """Up to eight tags that are not chosen: names that start with the text first, then the most used."""
    left = [t for t in TAGS if t[0] not in has and t[0] not in out and text.lower() in t[0].lower()]
    left.sort(key=lambda t: (0 if text and t[0].lower().startswith(text.lower()) else 1, -sum(tag_use(t[0]))))
    rows = ''.join(
        f'<div role="row" class="tag-option" id="tag-opt-{i}" aria-selected="{"true" if i == 0 else "false"}" aria-label="{t[0]}, on {sum(tag_use(t[0]))} records">'
        f'<span role="gridcell"><button type="button" tabindex="-1" aria-label="Must have {t[0]}" title="Must have {t[0]}">{pill(t[0], t[1], True)}</button></span>'
        f'<span role="gridcell" class="tag-option__n">{sum(tag_use(t[0]))}</span>'
        f'<span role="gridcell"><button type="button" class="tag-option__act" tabindex="-1" aria-label="Must have {t[0]}" title="Must have">{I("plus")}</button></span>'
        f'<span role="gridcell"><button type="button" class="tag-option__act" data-out tabindex="-1" aria-label="Leave out {t[0]}" title="Leave out">{I("minus")}</button></span></div>'
        for i, t in enumerate(left[:8]))
    return (f'<div class="tag-picker__menu" id="tag-menu" role="grid" aria-label="Matching tags">{rows}'
            '<p class="tag-picker__hint">Enter to require the highlighted tag · Shift+Enter to leave it out</p></div>')


def tag_finder(has=(), out=(), any_=False, text='', menu=False):
    word = 'OR' if any_ else 'AND'
    chosen = ''.join((f'<span class="tag-picker__word" aria-hidden="true">{word}</span>' if i else '') + chosen_pill(n) for i, n in enumerate(has))
    chosen += ''.join(chosen_pill(n, True) for n in out)
    radios = ''.join(f'<label><input type="radio" name="tag-match" value="{v}"{" checked" if (v == "any") == any_ else ""}>{lab}</label>'
                     for v, lab in (('all', 'All of them · AND'), ('any', 'Any of them · OR')))
    place = 'Add a tag' if has or out else 'Type a tag, e.g. Prenatal'
    box = (f'<div class="tag-picker__box"{" data-state=\"focus\"" if menu else ""}>{chosen}<input type="text" role="combobox" aria-label="Add a tag to the search" aria-haspopup="grid" '
           f'aria-expanded="{"true" if menu else "false"}" aria-controls="tag-menu"{" aria-activedescendant=\"tag-opt-0\"" if menu else ""} autocomplete="off" placeholder="{place}" value="{text}"></div>')
    popular = sorted((t for t in TAGS if t[0] not in has and t[0] not in out and sum(tag_use(t[0]))), key=lambda t: -sum(tag_use(t[0])))[:6]
    pop = ('<div class="tag-popular"><span>Popular</span>' + ''.join(
        f'<button type="button" aria-label="Add {t[0]}, used on {sum(tag_use(t[0]))} records">{pill(t[0], t[1], True)}</button>' for t in popular) + '</div>') if popular else ''
    return (f'<section class="tag-finder" aria-labelledby="tag-finder-title"><div class="tag-finder__head"><h2 id="tag-finder-title">Tagged with</h2>'
            f'<fieldset class="tag-match"><legend class="sr-only">Match</legend>{radios}</fieldset></div>'
            f'<div class="tag-picker">{box}{tag_menu(has, out, text) if menu else ""}</div>{pop}'
            f'<div class="tag-query"><p>{tag_query(has, out, any_)}</p>'
            f'<button type="button" class="tag-query__btn" data-mock-href="{pg("tags", "query-generated" if out else "query")}">{I("code")}Edit as query</button></div></section>')


# ── Edit as query (L2-081) ──────────────────────────────────────────────────
QUERY_HINT = ('AND · OR · NOT · ( ) — tags has "Free" · tags has all ("A", "B") · tags has any (…) · '
              'kind = source | job | campaign · title ~ "word" · status = failed')
esc = lambda s: s.replace('&', '&amp;').replace('<', '&lt;')
QUERY_EXAMPLE = 'tags has all ("Prenatal", "Toronto") and (kind = source or status = failed)'


def query_editor(text='', error=None, back='default'):
    """The editor that stands in for the tag picker. `error` is what is wrong and the character it is at, counted from 1."""
    alert = (f'<p class="tag-query__error" id="tag-query-error" role="alert">{I("alert")}<b>{error[0]}</b> <span>at character {error[1]}</span></p>') if error else ''
    described = 'tag-query-error tag-query-hint' if error else 'tag-query-hint'
    return (f'<section class="tag-finder" aria-labelledby="tag-finder-title"><div class="tag-finder__head"><h2 id="tag-finder-title"><label for="tag-query-text">Query</label></h2>'
            f'<button type="button" class="tag-query__btn" data-mock-href="{pg("tags", back)}">{I("chevron-left")}Back to tags</button></div>'
            f'<textarea class="textarea tag-query__text" id="tag-query-text" rows="3" spellcheck="false" autocomplete="off" autocapitalize="off" aria-describedby="{described}"'
            f'{" aria-invalid=\"true\"" if error else ""}>{esc(text)}</textarea>{alert}<p class="tag-query__hint" id="tag-query-hint">{esc(QUERY_HINT)}</p></section>')


def query_summary(n, text='', off=()):
    line = f'{n:,} record{" matches" if n == 1 else "s match"} the query'
    if text:
        line += f', matching “{text}”'
    if off:
        line += ' · ' + ' and '.join(k[2].lower() for k in KINDS if k[0] not in off) + ' only'
    return line


def query_results(text, keep=lambda r: True, error=None, off=(), search='', back='default'):
    """Find by tag with the query editor open. Fonti reads the query; the mock is told which records it keeps."""
    head = query_editor(text, error, back)
    if error:
        return head + rec_tools((0, 0, 0), off, search) + rec_empty('Fix the query to see results', 'The results come back as soon as the expression is valid.')
    rows = [r for r in RECORDS if keep(r) and (not search or search.lower() in r[1].lower() or any(search.lower() in t.lower() for t in rec_tags(r)))]
    shown = [r for r in rows if r[0] not in off]
    head += rec_tools([sum(1 for r in rows if r[0] == k[0]) for k in KINDS], off, search)
    if not shown:
        return head + rec_empty('No records match', 'Try a wider query, another record type or a shorter search.')
    return (head + f'<p class="rec-summary" role="status">{query_summary(len(shown), search, off)}</p>'
            f'<ul class="rec-list" aria-label="Records">{"".join(rec_row(r, (), search) for r in shown)}</ul>')


def query_page(state):
    """Edit as query (L2-081): the design's scenarios query and query-error, then the states the design does not draw."""
    both = lambda r: all(t in rec_tags(r) for t in ('Prenatal', 'Toronto'))
    example = lambda r: both(r) and (r[0] == 'source' or r[2] == 'Failed')
    generated = 'tags has all ("Prenatal", "Toronto") and not tags has "Online"'
    if state in ('query-loading', 'query-offline'):
        rest = ('<div class="rec-list">' + skeleton_rows(5) + '</div>' if state == 'query-loading' else
                '<div class="rec-panel">' + empty('wifi-off', 'Couldn’t reach Fonti.', 'Fonti isn’t answering. Start it again with <span class="mono">fonti serve</span>, then try again. Your search is kept.',
                                                  btn('Try again', pg('tags', 'query'), '', 'retry'), True) + '</div>')
        return query_editor(QUERY_EXAMPLE) + rec_tools(('–', '–', '–')) + rest
    scenarios = {
        'query': dict(text=QUERY_EXAMPLE, keep=example),
        'query-generated': dict(text=generated, keep=lambda r: both(r) and 'Online' not in rec_tags(r), back='filtered'),
        'query-all': dict(text='', back='no-tags'),
        'query-searched': dict(text=QUERY_EXAMPLE, keep=example, off=('source',)),
        'query-no-results': dict(text='tags has "Twins" or title ~ "doula"', keep=lambda r: False),
        'query-error': dict(text='tags has all ("Prenatal", "Toronot") and not', error=('No tag called “Toronot”', 27)),
        'query-field': dict(text='tags has "Prenatal" and colour = plum', error=('Unknown field “colour”. Use tags, kind, title or status', 25)),
        'query-unclosed': dict(text='kind = job and title ~ "prenatal classes', error=('This quote is never closed', 24)),
    }
    return query_results(**scenarios[state])


def rec_tools(counts, off=(), text=''):
    kinds = ''.join(f'<button type="button" class="rec-kind" aria-pressed="{"false" if k in off else "true"}">{Is(icon)}{plural} <b>{n}</b></button>'
                    for (k, _, plural, icon, _), n in zip(KINDS, counts))
    clear = f'<button type="button" aria-label="Clear search">{I("x")}</button>' if text else ''
    return (f'<div class="rec-tools"><div class="rec-kinds" role="group" aria-label="Record types">{kinds}</div>'
            f'<div class="search" role="search">{I("search")}<input class="input" type="search" aria-label="Search titles and tags" placeholder="Search titles and tags" value="{text}">{clear}</div></div>')


def rec_row(r, has=(), text='', editor=''):
    kind, title, status, tone, context, _, private = r
    _, label, _, icon, page = next(k for k in KINDS if k[0] == kind)
    held = rec_tags(r)
    hit = lambda t: t in has or bool(text) and text.lower() in t.lower()
    pills = ''.join(f'<li><span class="tag-pill tag-pill--sm" data-colour="{TAG_COLOUR[t]}"{" data-match" if hit(t) else ""}>{t}</span></li>'
                    for t in sorted(held, key=lambda t: not hit(t))) or '<li data-none>No tags</li>'
    href = dl('source-drawer') if kind == 'source' else pg(page)
    link = f'<a class="rec-row__title" href="{href}">{title}</a>' if kind != 'source' else f'<a class="rec-row__title" href="#" data-mock-href="{href}">{title}</a>'
    vis = ' <span aria-hidden="true">·</span> <span class="src-vis" data-vis="Private">Private</span>' if private else ''
    return (f'<li class="rec-row"><div class="rec-row__main"><span class="rec-row__mark" aria-hidden="true">{I(icon)}</span><div class="rec-row__body">'
            f'<p class="rec-row__meta">{label} <span aria-hidden="true">·</span> <span{f" data-tone=\"{tone}\"" if tone else ""}>{status}</span>{vis}</p>'
            f'{link}<p class="rec-row__context">{context}</p><ul class="rec-row__tags" aria-label="Tags">{pills}</ul></div></div><div class="rec-row__acts">{edit_tags(title, editor)}</div></li>')


# ── Edit tags beside a record (L2-080) ──────────────────────────────────────
MORE_TAGS = ['Weekend', 'Evening', 'French', 'Mandarin', 'Registration', 'Stroller-friendly']
EDIT_HINT = '<p class="tag-editor__hint">↑ ↓ choose · Enter or comma adds · Esc closes</p>'


def edit_tags(title, editor=''):
    """The action beside a row, with its editor under it when it is open."""
    return (f'<div class="rec-edit"><button type="button" class="rec-edit__trigger" aria-haspopup="dialog" aria-expanded="{"true" if editor else "false"}" '
            f'aria-label="Edit tags for {title}">{I("pencil")}Edit tags</button>{editor}</div>')


def tag_editor(title, held, text='', note='', alert='', saving=False, leaving=False, full=False):
    """The editor of one record's tags: what it holds, a box that finds or makes a tag, and up to six tags it does not hold, the most used first."""
    pills = ''.join(f'<li><span class="tag-chosen" data-colour="{TAG_COLOUR.get(t, "slate")}"><span>{t}</span>'
                    f'<button type="button" aria-label="Remove {t} from {title}" title="Remove {t}">{I("x")}</button></span></li>' for t in held) or '<li data-none>No tags yet</li>'
    q = text.strip().lower()
    left = sorted((t for t in TAGS if t[0] not in held and q in t[0].lower()), key=lambda t: (-sum(tag_use(t[0])), t[0].lower()))[:6]
    create = bool(q) and not note and not any(t[0].lower() == q for t in TAGS)
    opts = [f'<li role="option" class="tag-option" id="tag-edit-opt-{i}" aria-selected="{"true" if i == 0 else "false"}">'
            f'{pill(t[0], t[1], True)}<span class="tag-option__n"><span class="sr-only">, on </span>{sum(tag_use(t[0]))}<span class="sr-only"> record{"" if sum(tag_use(t[0])) == 1 else "s"}</span></span></li>'
            for i, t in enumerate(left)]
    if create:
        opts.append(f'<li role="option" class="tag-option" data-create id="tag-edit-opt-{len(opts)}" aria-selected="{"true" if not opts else "false"}">{I("plus")}<span>Create tag <b>“{text.strip()}”</b></span></li>')
    if full or saving and not opts:
        opts = []
    listbox = f'<ul class="tag-editor__options" id="tag-edit-options" role="listbox" aria-label="Tags to add">{"".join(opts)}</ul>' if opts else ''
    combo = (f'aria-expanded="{"true" if opts else "false"}"' + (' aria-controls="tag-edit-options" aria-activedescendant="tag-edit-opt-0"' if opts else ''))
    box = (f'<input class="tag-editor__box" type="text" role="combobox" aria-label="Find or create a tag" aria-autocomplete="list" {combo} autocomplete="off" '
           f'placeholder="Find or create a tag" value="{text}"{" aria-describedby=\"tag-edit-note\"" if note else ""}>')
    said = f'<p class="tag-editor__note" id="tag-edit-note">{note}</p>' if note else ''
    if full:
        said = '<p class="tag-editor__note" id="tag-edit-note">A record can have at most 20 tags. Remove one to add another.</p>'
    status = '<p class="tag-editor__status" role="status"><span class="spinner" aria-hidden="true"></span>Saving…</p>' if saving else ''
    gone = '<p class="tag-editor__leaving" role="status">No longer matches this search. It leaves the list when you close this.</p>' if leaving else ''
    return (f'<div class="tag-editor" role="dialog" aria-label="Edit tags for {title}"{" aria-busy=\"true\"" if saving else ""}><p class="tag-editor__title">{title}</p>'
            f'<ul class="tag-editor__held" aria-label="Tags on this record">{pills}</ul>{gone}{box}{said}{listbox}{alert}{status}{EDIT_HINT}</div>')


def edit_alert(title, text):
    return (f'<div class="alert alert--danger tag-editor__alert" role="alert">{I("alert")}<div class="alert__body"><p class="alert__title">{title}</p><p>{text}</p>'
            f'<div class="alert__actions"><button type="button">Try again</button></div></div></div>')


def editing_page(state):
    """Edit tags beside a result (L2-080): the design's edit-tags-popover scenario, then the states the design does not draw."""
    both = ('Prenatal', 'Toronto')
    rows = found_records(both, (), False)
    first = rows[0]
    title, held = first[1], rec_tags(first)
    note = ''
    kw, tools, summary = {}, (2, 2, 1), rec_summary(5, both, (), False)
    if state == 'editing-create':
        kw = dict(text='New')
        note = '<p class="mock-note">“New” is no tag’s name, so Create tag is offered after the tags that contain it. The new tag is Slate, has no description and is on this record at once (L2-077).</p>'
    elif state == 'editing-invalid':
        kw = dict(text='prenatal', note='“Prenatal” is already on this record.')
        note = ('<p class="mock-note">The same place says “Keep it to 60 characters or fewer.” for a name over 60 characters and “Use letters, digits, spaces or hyphens.” for any other character. '
                'Nothing is offered while it does.</p>')
    elif state == 'editing-busy':
        kw = dict(saving=True)
        note = '<p class="mock-note">One change is sent at a time. A choice made while it is being saved is not sent.</p>'
    elif state == 'editing-failed':
        kw = dict(alert=edit_alert('Couldn’t add “Online”.', 'A record can have at most 20 tags.'))
        note = '<p class="mock-note">Fonti refused the change and said why. The tags and every number are as Fonti last confirmed them. Try again sends the same change.</p>'
    elif state == 'editing-offline':
        kw = dict(alert=edit_alert('Couldn’t remove “Free”.', 'Fonti isn’t answering. Start it again with <span class="mono">fonti serve</span>, then try again.'))
    elif state == 'editing-full':
        held = [t[0] for t in TAGS] + MORE_TAGS
        TAG_COLOUR.update({t: 'slate' for t in MORE_TAGS})
        first = first[:5] + (held,) + first[6:]
        kw = dict(full=True)
        note = '<p class="mock-note">A record holds at most 20 tags (L2-077). Backspace and the remove buttons still work.</p>'
    elif state == 'editing-leaving':
        held = ['Prenatal', 'Free']
        first = first[:5] + (held,) + first[6:]
        kw, tools, summary = dict(leaving=True), (1, 2, 1), rec_summary(4, both, (), False)
        note = '<p class="mock-note">Toronto was removed, so the record no longer has both tags. The numbers and the line above count without it; the row stays until the editor closes.</p>'
    if state == 'editing-none':
        run = ('job', 'run_4809', 'Cancelled', '', 'Started Dec 15 · 0 events', [], False)
        body = (tag_finder(out=('Online',)) + rec_tools((0, 1, 0)) + '<p class="rec-summary" role="status">1 record, leaving out ‘Online’</p>'
                f'<div style="min-height: 28rem;"><ul class="rec-list" aria-label="Records">{rec_row(run, editor=tag_editor(run[1], []))}</ul></div>'
                '<p class="mock-note">A job run with no tags. The editor is the same for a source, a job run and a campaign; tagging a run never runs it again.</p>')
        return tags_heading() + tag_panel('find', body)
    if state == 'left':
        rest = rows[1:]
        said = ('<p class="rec-notice" role="status">“' + title + '” no longer matches this search, so it left the list. Your search is unchanged.</p>')
        body = (tag_finder(both) + rec_tools((1, 2, 1)) + f'<p class="rec-summary" role="status">{rec_summary(4, both, (), False)}</p>' + said +
                f'<ul class="rec-list" aria-label="Records">{"".join(rec_row(r, both) for r in rest)}</ul>')
        return tags_heading() + tag_panel('find', body)
    lis = rec_row(first, both, editor=tag_editor(title, held, **kw)) + ''.join(rec_row(r, both) for r in rows[1:])
    body = tag_finder(both) + rec_tools(tools) + f'<p class="rec-summary" role="status">{summary}</p><ul class="rec-list" aria-label="Records">{lis}</ul>' + note
    return tags_heading() + tag_panel('find', body)


def rec_summary(n, has, out, any_, text='', off=()):
    rec = f'{n:,} record{"" if n == 1 else "s"}'
    if not has:
        line = rec + ('' if out else ', no tags chosen')
    elif len(has) == 1:
        line = f'{rec} tagged with ‘{has[0]}’'
    else:
        line = f'{rec} tagged with {"any" if any_ else "all"} of {tag_names(has, "or" if any_ else "and")}'
    if out:
        line += f', leaving out {tag_names(out, "and")}'
    if text:
        line += f', matching “{text}”'
    if off:
        line += ' · ' + ' and '.join(k[2].lower() for k in KINDS if k[0] not in off) + ' only'
    return line


def rec_empty(title, text, action=''):
    return f'<div class="empty rec-panel"><span class="empty__icon">{I("tag")}</span><h2 class="empty__title">{title}</h2><p class="text-muted">{text}</p>{action}</div>'


def find_results(has=(), out=(), any_=False, text='', off=(), **finder):
    rows = found_records(has, out, any_, text)
    counts = [sum(1 for r in rows if r[0] == k[0]) for k in KINDS]
    shown = [r for r in rows if r[0] not in off]
    head = tag_finder(has, out, any_, **finder) + rec_tools(counts, off, text)
    if not shown:
        if not rows and not any_ and len(has) > 1 and not text:
            return head + rec_empty('Nothing has all of those tags', f'No record carries {tag_names(has, "and")} together.', btn('Match any of them instead', pg('tags', 'any')))
        return head + rec_empty('No records match', 'Try fewer tags, another record type or a shorter search.')
    return (head + f'<p class="rec-summary" role="status">{rec_summary(len(shown), has, out, any_, text, off)}</p>'
            f'<ul class="rec-list" aria-label="Records">{"".join(rec_row(r, has, text) for r in shown)}</ul>')


def tags_page(state):
    """Find by tag (L2-079): the design's scenarios, then the states the design does not draw."""
    both = ('Prenatal', 'Toronto')
    if state == 'left' or state.startswith('editing'):
        return editing_page(state)
    if state.startswith('query'):
        return tags_heading() + tag_panel('find', query_page(state))
    if state == 'loading':
        body = tag_finder(both) + rec_tools(('–', '–', '–')) + '<div class="rec-list">' + skeleton_rows(5) + '</div>'
        return tags_heading(None) + tag_panel('find', body)
    if state == 'empty':
        body = (tag_finder() + rec_tools((0, 0, 0)) +
                rec_empty('Nothing to find yet', 'Sources, job runs and campaigns show here as soon as the catalog has some. Discover or import sources to begin.', btn('Go to sources', pg('sources'))))
        return tags_heading(0) + tag_panel('find', body)
    if state in ('error', 'offline'):
        title, text = (('Couldn’t reach Fonti.', 'Fonti isn’t answering. Start it again with <span class="mono">fonti serve</span>, then try again. Your search is kept.') if state == 'offline'
                       else ('Couldn’t search the catalog.', 'Your tags and records are safe. Try again in a moment.'))
        body = tag_finder(both) + rec_tools(('–', '–', '–')) + '<div class="rec-panel">' + empty('wifi-off' if state == 'offline' else 'alert', title, text, btn('Try again', pg('tags'), '', 'retry'), True) + '</div>'
        return tags_heading() + tag_panel('find', body)
    if state == 'long':
        rows = [('source', f'Ontario EarlyON centre {n} · programs', 'Healthy', '', f'earlyon{n}.example/programs', 'EarlyON Free', False) for n in range(151, 154)]
        body = (tag_finder() + rec_tools(('10,000', '100,000', '14')) + '<p class="rec-summary" role="status">110,014 records, no tags chosen</p>'
                f'<ul class="rec-list" aria-label="Records">{"".join(rec_row(r) for r in rows)}</ul>' + pager('Showing 51–100 of 110,014', prev=True) +
                '<p class="mock-note">With 10,000 sources and 100,000 runs the catalog is filtered before it is paged: 50 rows a page, and the three numbers count the whole result (L2-060). Rows 54 to 100 are left out of this mock.</p>')
        return tags_heading() + tag_panel('find', body)
    if state == 'edge':
        long_name = 'Prenatal classes at hospitals and birth centres in Peel 2027'
        TAG_COLOUR[long_name] = 'plum'
        rows = [('source', 'Trillium Health Partners · prenatal, labour and newborn care classes at Credit Valley Hospital and Mississauga Hospital', 'Awaiting review', '',
                 'trilliumhealthpartners.example/patients-and-visitors/classes/prenatal-and-newborn?site=credit-valley&amp;language=en', [long_name, 'Peel'], True),
                ('job', 'run_4809', 'Cancelled', '', 'Started Dec 15 · 0 events', [], False)]
        note = ('<p class="mock-note">A title wraps and an address is cut with an ellipsis. A 60-character tag is cut inside its pill. A run whose source is gone shows its run ID, '
                'and a record with no tags says “No tags”. A private source keeps its label (L2-074).</p>')
        lis = ''.join(rec_row(r) for r in rows)
        body = (tag_finder(out=('Online',)) + rec_tools((1, 1, 0)) + f'<p class="rec-summary" role="status">2 records, leaving out ‘Online’</p><ul class="rec-list" aria-label="Records">{lis}</ul>' + note)
        return tags_heading() + tag_panel('find', body)
    scenarios = {
        'default': dict(has=both), 'filtered': dict(has=both, out=('Online',)), 'any': dict(has=both, out=('Online',), any_=True), 'no-tags': dict(),
        'no-match': dict(has=('Prenatal', 'Library')), 'no-results': dict(has=both, text='storytime'), 'searched': dict(has=('Toronto',), text='prenatal', off=('campaign',)),
        'picking': dict(has=('Prenatal',), menu=True),
    }
    body = find_results(**scenarios[state])
    if state == 'picking':
        body = body.replace('placeholder="Add a tag" value=""', 'placeholder="Add a tag" value="o"').replace(tag_menu(('Prenatal',), (), ''), tag_menu(('Prenatal',), (), 'o'))
    return tags_heading() + tag_panel('find', body)


def tag_tools(query='', sort='Most used', unused=2):
    clear = f'<button type="button" aria-label="Clear" data-mock-href="{pg("tags-manage")}">{I("x")}</button>' if query else ''
    opts = ''.join(f'<option{" selected" if o == sort else ""}>{o}</option>' for o in ('Most used', 'A–Z', 'Newest'))
    return (f'<div class="tag-tools"><div class="search" role="search">{I("search")}<input class="input" type="search" aria-label="Find a tag" placeholder="Find a tag" value="{query}">{clear}</div>'
            f'<label><span>Sort</span><select class="select">{opts}</select></label><p class="tag-unused" aria-live="polite">{unused} unused</p></div>')


TAG_HEADS = ('<div role="row" class="tag-heads"><span role="columnheader">Tag</span><span role="columnheader">Sources</span><span role="columnheader">Jobs</span>'
             '<span role="columnheader">Campaigns</span><span role="columnheader">Made by</span><span role="columnheader"><span class="sr-only">Actions</span></span></div>')


def tag_table(rows):
    return f'<div class="tag-table" role="table" aria-label="Tags">{TAG_HEADS}{rows}</div>'


def most_used(tags):
    return sorted(tags, key=lambda t: (-sum(tag_use(t[0])), t[0].lower()))


def tags_manage_page(state):
    if state == 'loading':
        return tags_heading(None, 'manage') + tag_panel('manage', tag_tools(unused=0).replace('0 unused', '&nbsp;') + '<div class="tag-table">' + skeleton_rows(6) + '</div>')
    if state == 'error':
        return tags_heading(None, 'manage') + tag_panel('manage', empty('alert', 'Couldn’t load the tags.', 'Your tags are safe in the catalog. Try again in a moment.', btn('Try again', pg('tags-manage'), '', 'retry'), True))
    if state == 'empty':
        return tags_heading(0, 'manage') + tag_panel('manage', empty('tag', 'No tags yet', 'A tag marks sources, jobs and campaigns that belong together, such as Prenatal or Toronto. Make one here, or type a new one where you tag a source.', btn('New tag', dl('new-tag'), 'btn--primary', 'plus')))
    if state == 'no-results':
        return tags_heading(tab='manage') + tag_panel('manage', tag_tools('swimming') + tag_table('') + '<p class="tag-none" role="status">No tag name or description contains “swimming”.</p>')
    if state == 'searched':
        rows = [t for t in most_used(TAGS) if 'birth' in (t[0] + ' ' + t[2]).lower()]
        return tags_heading(tab='manage') + tag_panel('manage', tag_tools('birth') + tag_table(''.join(tag_row(*t) for t in rows)))
    if state == 'edge':
        rows = (tag_row('Prenatal classes at hospitals and birth centres in Peel 2027', 'plum', 'A name of 60 characters, the longest a tag can have. It is cut with an ellipsis in a narrow row, never wrapped, and the row keeps its numbers and its action in place.', 'Dec 17', (12, 1048, 3)) +
                tag_row('weekend', 'slate', '', None, (4, 0, 0)) + tag_row('peel', 'slate', '', None, (11, 0, 0)) + tag_row('Twins', 'amber', '', 'Jun 12', (0, 0, 0)))
        note = '<p class="mock-note">Tags kept before Fonti had shared tags are in lower case, are Slate, and have no date: they show “You” alone (L2-077). Rename one to give it capitals.</p>'
        return tags_heading(4, 'manage') + tag_panel('manage', tag_tools(sort='A–Z', unused=1) + tag_table(rows) + note)
    return tags_heading(tab='manage') + tag_panel('manage', tag_tools() + tag_table(''.join(tag_row(*t) for t in most_used(TAGS))))


def tag_dialog(kind, state):
    """New tag and Rename or edit share one dialog (L2-078)."""
    edit = kind == 'edit'
    dismiss = pg('tags-manage')
    name, colour, meaning = ('Prenatal', 'plum', 'Classes and care before birth.') if edit else ('Weekend', 'spring', '')
    if state == 'default' and not edit:
        name = ''
    if state == 'unused':
        name, colour, meaning = 'Twins', 'amber', ''
    err = ''
    if state == 'invalid':
        name, err = ('Prenatal classes at hospitals and birth centres in Peel for 2027', 'Keep it to 60 characters or fewer.') if edit else ('earlyon', '“EarlyON” already exists.')
    ro = ' disabled' if state == 'busy' else ''
    inv = ' aria-invalid="true" aria-describedby="tag-name-help tag-name-err"' if err else ' aria-describedby="tag-name-help"'
    errp = f'<p class="field__error" id="tag-name-err" role="alert">{Is("alert")}{err}</p>' if err else ''
    over = ' data-over' if len(name) > 60 else ''
    swatches = ''.join(f'<label class="tag-swatch" data-colour="{c.lower()}" title="{c}"><input type="radio" name="tag-colour" value="{c.lower()}" aria-label="{c}"{" checked" if c.lower() == colour else ""}{ro}>{I("check")}</label>'
                       for c in TAG_COLOURS)
    used = sum(tag_use(name)) if state != 'invalid' else sum(tag_use('Prenatal'))
    desc = None
    if edit:
        desc = f'Changes show on {used} records.' if used else 'Nothing is tagged with it yet.'
    body = (f'<form id="tag-form" class="stack"><div class="field"><label class="field__label" for="tag-name">Name</label>'
            f'<input class="input" id="tag-name" name="tag-name" autocomplete="off" value="{name}"{inv}{ro}>'
            f'<div class="tag-name-foot"><p class="field__help" id="tag-name-help">Up to 60 characters. Matching ignores capitals.</p><p class="field__counter"{over} aria-hidden="true">{len(name)}/60</p></div>{errp}</div>'
            f'<fieldset class="tag-swatches"><legend>Colour <span>· {colour.capitalize()}</span></legend>{swatches}</fieldset>'
            f'<div class="field"><label class="field__label" for="tag-meaning">What it means <span class="optional">· optional</span></label>'
            f'<textarea class="textarea" id="tag-meaning" rows="2" aria-describedby="tag-meaning-help"{ro}>{meaning}</textarea><p class="field__help" id="tag-meaning-help">Up to 200 characters.</p></div>'
            f'<div class="tag-preview"><span>Preview</span>{pill(name or "Tag name", colour)}</div></form>')
    label = 'Save' if edit else 'Create tag'
    done = nt('tag-toast', 'saved' if edit else 'success')
    foot = btn('Cancel', dismiss) + (f'<button type="submit" form="tag-form" class="btn btn--primary" disabled>{label}</button>' if err or (not name)
                                     else btn(label, done, 'btn--primary'))
    al = ''
    if state == 'busy':
        foot = btn('Cancel', None, '', None, ' disabled') + busy_btn('Saving…')
    if state == 'failed':
        al = fail_alert('<b>Couldn’t save the tag.</b> Fonti didn’t answer. Nothing changed; try again.')
    title = f'Edit ‘{"Twins" if state == "unused" else "Prenatal"}’' if edit else 'New tag'
    return dialog(title, body, foot, dismiss, desc, size=' dialog__panel--sm', alert=al)


def records(n):
    return f'{n} record{"" if n == 1 else "s"}'


def merge_effect(name, into):
    """What a merge will do, in the design's words: each record that holds the merged tag is counted once (L2-082)."""
    held = [h.split(' ') for _, h in TAGGED if name in h.split(' ')]
    both = sum(1 for h in held if into in h)
    stays = f'<b>{into}</b> stays; <b>{name}</b> is removed.'
    if not held:
        return f'Nothing is tagged with {name}, so no records change. {stays}'
    shared = f' {both} already {"has" if both == 1 else "have"} both, so {"it keeps" if both == 1 else "they keep"} one.' if both else ''
    return f'{records(len(held))} will change to <b>{into}</b>.{shared} {stays}'


def merge_dialog(state):
    """Merge tags (L2-082): the tag, an arrow, the tag that stays, and what will change, before the owner confirms."""
    dismiss = pg('tags-manage')
    name, into = ('Twins', 'Breastfeeding') if state == 'unused' else ('Drop-ins', 'Drop-in')
    others = sorted((t[0] for t in TAGS if t[0] != name), key=str.lower) if state != 'none' else []
    ro = ' disabled' if state in ('busy', 'none') else ''
    opts = ''.join(f'<option{" selected" if o == into else ""}>{o}</option>' for o in others)
    arrow = I('arrow-right', 'icon', 'into')
    dest = pill(into, TAG_COLOUR[into]) if others else '<span class="tag-merge__none">No other tag</span>'
    if state == 'loading':
        effect = 'Counting the records…'
    elif state == 'error':
        effect = ''
    elif state == 'none':
        effect = 'There is no other tag to merge into.'
    else:
        effect = merge_effect(name, into)
    al = ''
    if state == 'error':
        al = fail_alert('<b>Couldn’t count the records.</b> Fonti didn’t answer. Nothing changed.')
    if state == 'failed':
        al = fail_alert('<b>Couldn’t merge the tags.</b> Fonti didn’t answer. Nothing changed; try again.')
    body = (f'<div class="tag-merge">{pill(name, TAG_COLOUR[name])}{arrow}{dest}</div>'
            f'<div class="field"><label class="field__label" for="merge-into">Merge into</label>'
            f'<select class="select" id="merge-into" aria-describedby="merge-effect"{ro}>{opts}</select></div>'
            f'<p class="tag-effect" id="merge-effect" aria-live="polite">{effect}</p>')
    off = '<button type="button" class="btn btn--primary" disabled>Merge</button>'
    foot = btn('Cancel', dismiss) + (btn('Try again', dl('merge-tag'), 'btn--primary') if state == 'error' else off if state in ('loading', 'none')
                                     else btn('Merge', nt('tag-toast', 'merged'), 'btn--primary'))
    if state == 'busy':
        foot = btn('Cancel', None, '', None, ' disabled') + busy_btn('Merging…')
    return dialog('Merge tags', body, foot, dismiss, size=' dialog__panel--sm', alert=al)


def delete_tag_dialog(state):
    """Delete a tag (L2-082): what loses it, and what becomes of a saved view that filters by it, before the owner confirms."""
    dismiss = pg('tags-manage')
    name = {'unused': 'Twins', 'views': 'Peel'}.get(state, 'Prenatal')
    s, j, c = tag_use(name)
    loses = (f'{s} source{"" if s == 1 else "s"}, {j} job{"" if j == 1 else "s"} and {c} campaign{"" if c == 1 else "s"} will lose this tag.'
             if s + j + c else 'Nothing is tagged with it.')
    views = ''
    if state == 'views':
        views = ('<div class="tag-views"><p>2 saved views filter by this tag. Each keeps its filter:</p><ul>'
                 '<li><b>Public in Peel</b> needs it, so it will find no sources.</li>'
                 '<li><b>Outside Peel</b> leaves it out, so it will stop leaving sources out.</li></ul></div>')
    if state == 'loading':
        views = '<p class="tag-views" role="status">Checking your saved views…</p>'
    al = ''
    if state == 'error':
        al = fail_alert('<b>Couldn’t check your saved views.</b> Fonti didn’t answer. Nothing changed.')
    if state == 'failed':
        al = fail_alert('<b>Couldn’t delete the tag.</b> Fonti didn’t answer. Nothing changed; try again.')
    body = (f'<div class="tag-doomed">{pill(name, TAG_COLOUR[name])}</div>'
            f'<p class="tag-effect" id="delete-effect">{loses} Every record stays — only the tag goes.</p>{views}')
    done = nt('tag-toast', 'deleted')
    go = (btn('Try again', dl('delete-tag'), 'btn--primary') if state == 'error' else '<button type="button" class="btn btn--danger" disabled>Delete tag</button>' if state == 'loading'
          else btn('Delete tag', done, 'btn--danger'))
    foot = btn('Keep it', dismiss, '', None, ' autofocus') + go
    if state == 'busy':
        foot = btn('Keep it', None, '', None, ' disabled') + '<button type="button" class="btn btn--danger" aria-busy="true" disabled><span class="spinner" aria-hidden="true"></span>Deleting…</button>'
    return dialog(f'Delete ‘{name}’?', body, foot, dismiss, size=' dialog__panel--sm', alert=al)


PAGES = {
    'dashboard': ('Dashboard', '/', ['L2-053', 'L2-045', 'L2-057', 'L2-058', 'L2-059'], dashboard_page,
                  ['default', 'loading', 'empty', 'error', 'partial'], {}),
    'sources': ('Sources', '/sources', SM_REQS, sources_page,
                ['default', 'loading', 'empty', 'error', 'no-results', 'searched', 'filtered', 'collection', 'no-match', 'widen', 'review', 'attention', 'long', 'edge',
                 'selected', 'all-matching', 'busy', 'partly-failed', 'grouped', 'dragging', 'dense'], {}),
    'troubleshoot': ('Troubleshoot', '/sources/troubleshoot', ['L2-072', 'L2-035', 'L2-054', 'L2-055'], troubleshoot_page, ['default', 'loading', 'empty', 'error'], {}),
    'compare': ('Compare sources', '/sources/compare', ['L2-075', 'L2-064', 'L2-074', 'L2-010'], compare_page, ['default', 'loading', 'empty', 'error', 'duplicates'], {}),
    'jobs': ('Jobs', '/jobs', ['L2-054', 'L2-016', 'L2-036', 'L2-058'], jobs_page,
             ['default', 'loading', 'empty', 'error', 'no-results', 'filtered', 'running', 'long'], {}),
    'run': ('Run', '/jobs/run_4821', ['L2-054', 'L2-020', 'L2-036', 'L2-049', 'L2-050', 'L2-034', 'L2-035'], run_page,
            ['default', 'loading', 'error', 'running', 'failed', 'cancelled', 'nothing-new', 'long'],
            {'empty': 'A run always has a record; a run that wrote nothing is the nothing-new state.'}),
    'campaigns': ('Campaigns', '/campaigns', ['L2-044', 'L2-045', 'L2-056'], campaigns_page, ['default', 'loading', 'empty', 'error'], {}),
    'campaign': ('Campaign', '/campaigns/cmp_0003', ['L2-044', 'L2-045', 'L2-046', 'L2-047', 'L2-056'], campaign_page,
                 ['default', 'loading', 'error', 'starting', 'waiting', 'stopped', 'complete'],
                 {'empty': 'A campaign has a plan from its first second; just started is the starting state.'}),
    'tags': ('Find by tag', '/tags', FIND_REQS, tags_page,
             ['default', 'loading', 'empty', 'error', 'offline', 'no-results', 'searched', 'filtered', 'no-match', 'any', 'no-tags', 'picking', 'long', 'edge',
              'editing', 'editing-create', 'editing-invalid', 'editing-busy', 'editing-failed', 'editing-offline', 'editing-full', 'editing-leaving', 'editing-none', 'left',
              'query', 'query-generated', 'query-all', 'query-searched', 'query-no-results', 'query-error', 'query-field', 'query-unclosed', 'query-loading', 'query-offline'], {}),
    'tags-manage': ('Manage tags', '/tags?tab=manage', TAG_REQS, tags_manage_page, ['default', 'loading', 'empty', 'error', 'no-results', 'searched', 'edge'], {}),
    'profiles': ('Profiles', '/profiles', ['L2-038'], profiles_page, ['default', 'loading', 'empty', 'error'], {}),
    'profile': ('Profile', f'/profiles/{PROFILE_ID}', ['L2-038', 'L2-039', 'L2-040', 'L2-041', 'L2-042', 'L2-043', 'L2-048'], profile_page,
                ['default', 'loading', 'error', 'invalid', 'submitting', 'success'], {'empty': 'A profile file always has its fields; a broken one is the invalid state.'}),
    'settings': ('Settings', '/settings', ['L2-024', 'L2-046', 'L2-027', 'L2-031', 'L2-051', 'L2-097', 'L2-098', 'L2-101'], settings_page,
                 ['default', 'loading', 'error', 'first-run', 'invalid', 'submitting', 'success', 'agent-offline', 'agent-missing', 'agent-empty', 'tutti-online', 'tutti-offline', 'tutti-refusing', 'tutti-missing', 'tutti-saving', 'tutti-saved', 'tutti-error'], {'empty': 'Settings always have values; before a contact is set is the first-run state. The Agent section has agent-empty.'}),
    'sign-in': ('Sign in', '/sign-in', ['L2-051', 'L2-052'], sign_in_page, ['default', 'used', 'missing', 'error'],
                {'loading': 'The default state is the exchange in progress.', 'empty': 'There is no collection on this page.'}),
    'forbidden': ('Wrong address', '(any host other than 127.0.0.1, localhost or [::1])', ['L2-052'], forbidden_page, ['default'],
                  {'loading': 'Served at once by the server.', 'empty': 'No collection.', 'error': 'This page is itself the error.'}),
    'not-found': ('Page not found', '/*', ['L2-057'], not_found_page, ['default'],
                  {'loading': 'Served at once by the server.', 'empty': 'No collection.', 'error': 'This page is itself the error.'}),
    'server-error': ('Something went wrong', '(any route)', ['L2-036'], server_error_page, ['default'],
                     {'loading': 'Served at once by the server.', 'empty': 'No collection.', 'error': 'This page is itself the error.'}),
}
OUTSIDE = {'sign-in', 'forbidden'}


def page_body(screen, state, inert=False, live=True):
    title, route, reqs, fn, states, na = PAGES[screen]
    main = fn(state)
    if screen in OUTSIDE:
        body = main
    else:
        body = shell(SECTION_OF.get(screen), main, live)
    if inert:
        body = '<!-- The page underneath stays visible for context but is inert while the overlay is open. -->\n<div inert aria-hidden="true">' + body + '</div>'
    return body


# ── Dialogs ────────────────────────────────────────────────────────────────
def dialog(title, body, footer, dismiss, desc=None, drawer=False, size='', status_html='', alert='', head_extra='', role='dialog'):
    cls = 'dialog dialog--drawer' if drawer else 'dialog'
    d = f' aria-describedby="dlg-desc"' if desc else ''
    desc_p = f'<p class="dialog__desc" id="dlg-desc">{desc}</p>' if desc else ''
    return f'''<div class="backdrop"></div>
<div class="{cls}" role="{role}" aria-modal="true" aria-labelledby="dlg-title"{d} data-dismiss-on-escape data-dismiss-href="{dismiss}">
  <div class="dialog__panel{size}">
    <div class="dialog__header">
      <h2 class="dialog__title" id="dlg-title">{title}{status_html}</h2>
      <button class="btn btn--ghost btn--icon" type="button" aria-label="Close" data-mock-href="{dismiss}">{I("x")}</button>
    {head_extra}</div>
    <div class="dialog__body">{alert}{desc_p}{body}</div>
    <div class="dialog__footer">{footer}</div>
  </div>
</div>'''


def fail_alert(text):
    return f'<div class="adm-alert" role="alert" style="margin-bottom: var(--space-4);">{I("alert")}<div>{text}</div></div>'


def busy_btn(label):
    return f'<button type="button" class="btn btn--primary" aria-busy="true" disabled><span class="spinner" aria-hidden="true"></span>{label}</button>'


def source_drawer(state):
    dismiss = pg('sources')
    base = {
        'default': ('src_0001', 'good', 'Healthy'), 'loading': ('src_0001', None, None), 'proposed': ('src_0005', 'quiet', 'Awaiting review'),
        'attention': ('src_0004', 'bad', 'Needs attention'), 'no-adapter': ('src_0011', 'quiet', 'No adapter yet'),
        'rejected': ('src_0008', 'quiet', 'Rejected'), 'retired': ('src_0012', 'quiet', 'Retired'), 'busy': ('src_0001', 'good', 'Healthy'),
        'failed': ('src_0001', 'good', 'Healthy')}[state]
    s = SRC[base[0]]
    stat = f'<span class="src-status src-status--{base[1]}">{base[2]}</span>' if base[1] else ''
    if state == 'loading':
        return dialog('Loading source…', '<p class="sr-only" role="status">Loading…</p><div aria-hidden="true"><div class="skeleton skeleton--text"></div><div class="skeleton skeleton--text"></div><div class="skeleton skeleton--text"></div></div>', btn('Close', dismiss), dismiss, drawer=True)
    link = f'<div class="src-one"><a href="#">https://{s[2]}{Is("external")}<span class="sr-only"> (opens in a new tab)</span></a></div>'
    about = lambda rows: '<dl class="src-about">' + ''.join(f'<div><dt>{a}</dt><dd>{b}</dd></div>' for a, b in rows) + '</dl>'
    runs = f'''<section class="src-past" aria-labelledby="recent"><h3 id="recent">Recent runs</h3><ul>
      <li><span data-result="good">{Is("check")}</span><div><a href="{pg("run")}">Today, 10:41 a.m.</a><p>12 written · 31 left out</p></div><span class="src-length">38 s</span></li>
      <li><span data-result="good">{Is("check")}</span><div><a href="{pg("run")}">Yesterday, 10:39 a.m.</a><p>7 written · 29 left out</p></div><span class="src-length">35 s</span></li>
      <li><span data-result="good">{Is("check")}</span><div><a href="{pg("run", "nothing-new")}">Dec 15, 10:40 a.m.</a><p>Nothing new</p></div><span class="src-length">2 s</span></li></ul>
      <a class="src-text" href="{pg("jobs")}">All its runs</a></section>'''
    if state in ('default', 'busy', 'failed'):
        body = about([('Type', 'RSS feed'), ('Adapter', 'rss-feed 1.2.0 · built-in'), ('Approved', 'By rule · Dec 15, 11:02 a.m.'), ('Terms', 'Say nothing about automated access'),
                      ('robots.txt', 'Allows /events.rss'), ('Schedule', 'Daily · next in 21 h'), ('Upcoming events', '46'), ('Health, 30 days', '100% of runs worked'),
                      ('Topics', PROFILE), ('Category mostly', 'Drop-ins and play')]) + runs
        footer = (btn('Retire', dl('retire-source'), 'btn--ghost', 'archive') + btn('Schedule', dl('schedule-source'), 'btn--ghost', 'calendar') +
                  (busy_btn('Queuing…') if state == 'busy' else btn('Run now', nt('job-toast', 'info'), 'btn--primary', 'play')))
        al = fail_alert('<b>Couldn’t queue the run.</b> Fonti’s worker didn’t answer. Try again in a moment.') if state == 'failed' else ''
        return dialog(s[1], body, footer, dismiss, drawer=True, status_html=stat, alert=al, head_extra=link)
    if state == 'proposed':
        body = (about([('Type', 'Web page'), ('Access', 'Open'), ('Found by', 'Campaign 3 · Prenatal classes and workshops · Mississauga'), ('robots.txt', 'Allows /classes'),
                       ('Sampled', 'Today, 9:12 a.m.'), ('Why it waits', 'The agent couldn’t tell what the terms say')]) +
                '<section class="src-past"><h3>What the terms say</h3><p class="quote">“Content on this site may not be reproduced without permission.”</p><p class="text-muted">This is about reproducing content. It says nothing clear about reading it automatically, so the agent left the call to you.</p></section>'
                '<section class="src-past"><h3>Sample, 3 of 5 items</h3><ul class="sample-list"><li>Prenatal class series (4 weeks)<small>Starts Tue Jan 13, 7:00 p.m. · Mississauga Hospital</small></li><li>Breastfeeding basics<small>Sat Jan 17, 10:00 a.m. · Credit Valley Hospital</small></li><li>Labour and birth preparation<small>Wed Jan 21, 6:30 p.m. · Online</small></li></ul></section>')
        footer = btn('Reject', dl('reject-source'), 'btn--ghost', 'ban') + btn('Approve', dl('approve-source'), 'btn--primary', 'check')
        return dialog(s[1], body, footer, dismiss, drawer=True, status_html=stat, head_extra=link)
    if state == 'attention':
        al = fail_alert('<b>Returned no items, 3 runs in a row.</b> The page loads, but the adapter finds no classes. Batch runs skip this source until you clear it. Record a new fixture and test the adapter; if it still finds nothing, generate a new one.')
        body = al + about([('Type', 'Web page'), ('Adapter', 'Generated · src_0004 1.0.0'), ('Last good run', 'Dec 14, 10:02 a.m. · 14 events'), ('Fixture', 'Recorded Dec 15')]) + f'''<section class="src-past"><h3>Recent runs</h3><ul>
          <li><span data-result="bad">{Is("x")}</span><div><a href="{pg("run", "failed")}">Today, 9:58 a.m.</a><p>Returned no items</p></div><span class="src-length">12 s</span></li>
          <li><span data-result="bad">{Is("x")}</span><div><a href="{pg("run", "failed")}">Yesterday, 9:57 a.m.</a><p>Returned no items</p></div><span class="src-length">11 s</span></li>
          <li><span data-result="bad">{Is("x")}</span><div><a href="{pg("run", "failed")}">Dec 15, 9:58 a.m.</a><p>Returned no items</p></div><span class="src-length">12 s</span></li></ul></section>'''
        footer = btn('Record fixture', nt('source-toast', 'info'), 'btn--ghost', 'refresh') + btn('Generate a new adapter', dl('generate-adapter'), 'btn--ghost', 'code') + btn('Clear and retry', nt('job-toast', 'info'), 'btn--primary', 'retry')
        return dialog(s[1], body, footer, dismiss, drawer=True, status_html=stat, head_extra=link)
    if state == 'no-adapter':
        body = (f'<div class="adm-alert" style="background: var(--color-bg-subtle); color: var(--color-fg-default); margin-bottom: var(--space-4);">{I("code")}<div><b>Approved, but no adapter fits.</b> It’s a web page with no feed. Generate an adapter: the agent records a fixture, writes the adapter and a test, and registers it only if the test passes.</div></div>' +
                about([('Type', 'Web page'), ('Approved', 'By you · today, 10:20 a.m.'), ('Terms', 'Allow automated access'), ('Fixture', 'None yet'), ('Adapter test', 'Not run')]))
        footer = btn('Record fixture', nt('source-toast', 'info'), 'btn--ghost', 'refresh') + btn('Test adapter', None, 'btn--ghost', 'check', ' disabled') + btn('Generate adapter', dl('generate-adapter'), 'btn--primary', 'code')
        return dialog(s[1], body, footer, dismiss, drawer=True, status_html=stat, head_extra=link)
    if state == 'rejected':
        body = about([('Rejected', 'By you · Dec 15, 2:31 p.m.'), ('Reason', 'Terms forbid automated access'), ('Terms say', '“You may not use robots, scrapers or other automated means to access this site.”'), ('Found by', 'Campaign 3 · Baby shows and fairs · Toronto')])
        footer = btn('Close', dismiss, 'btn--primary')
        return dialog(s[1], body, footer, dismiss, drawer=True, status_html=stat, head_extra=link)
    body = (f'<p class="text-muted">Retired Nov 30 by you. It can’t run again; its 41 runs stay in the history.</p>' +
            about([('Type', 'Web page'), ('Approved', 'By rule · Nov 3'), ('Retired', 'Nov 30, 4:05 p.m.'), ('Last run', 'Cancelled · Dec 17, 8:15 a.m.'), ('Events written', '212 in all')]))
    return dialog(s[1], body, btn('Close', dismiss, 'btn--primary'), dismiss, drawer=True, status_html=stat, head_extra=link)


def verdict_radios(invalid=False, checked=None, disabled=False):
    opts = [('allows', 'Allow automated access', 'They say so, or they permit it for personal use'),
            ('silent', 'Say nothing about it', 'No rule either way'),
            ('forbids', 'Forbid automated access', 'The source can’t be approved')]
    inv = ' aria-invalid="true" aria-describedby="verdict-err"' if invalid else ''
    dis = ' disabled' if disabled else ''
    out = ''.join(f'<label class="choice"><input type="radio" name="verdict" value="{v}"{" checked" if v == checked else ""}{inv}{dis}><span class="choice__text">{a}<small>{b}</small></span></label>' for v, a, b in opts)
    err = f'<p class="field__error" id="verdict-err">{Is("alert")}Choose what the terms say before approving.</p>' if invalid else ''
    return f'<fieldset class="form-group"><legend class="field__label">The terms of use (required)</legend><a href="#">Read the terms at trilliumhealth.example/terms{Is("external")}<span class="sr-only"> (opens in a new tab)</span></a>{out}{err}</fieldset>'


def approve_dialog(state):
    dismiss = dl('source-drawer', 'proposed')
    desc = 'Trillium Health · prenatal classes runs once a day after its adapter passes a test. Record what its terms say first.'
    if state == 'default':
        return dialog('Approve this source?', verdict_radios(), btn('Cancel', dismiss) + btn('Approve', nt('source-toast', 'success'), 'btn--primary'), dismiss, desc)
    if state == 'invalid':
        return dialog('Approve this source?', verdict_radios(True), btn('Cancel', dismiss) + btn('Approve', nt('source-toast', 'success'), 'btn--primary'), dismiss, desc)
    if state == 'busy':
        return dialog('Approve this source?', verdict_radios(checked='silent', disabled=True), btn('Cancel', None, '', None, ' disabled') + busy_btn('Approving…'), dismiss, desc)
    if state == 'failed':
        return dialog('Approve this source?', verdict_radios(checked='silent'), btn('Cancel', dismiss) + btn('Try again', nt('source-toast', 'success'), 'btn--primary'), dismiss, desc,
                      alert=fail_alert('<b>Couldn’t approve it.</b> The catalog didn’t answer. Your choice is kept; try again.'))
    return dialog('This source can’t be approved', verdict_radios(checked='forbids'), btn('Back', dismiss) + btn('Reject instead', dl('reject-source'), 'btn--primary'), dismiss, desc,
                  alert=fail_alert('<b>Its terms forbid automated access</b>, so Fonti won’t run it, even for local use. Reject it to keep it out of later campaigns.'))


def reason_field(value='', invalid=False, ro=False):
    inv = ' aria-invalid="true" aria-describedby="reason-help reason-err"' if invalid else ' aria-describedby="reason-help"'
    err = f'<p class="field__error" id="reason-err">{Is("alert")}Write a reason. It stops later campaigns from proposing this source again.</p>' if invalid else ''
    return f'''<div class="field"><label class="field__label" for="reason">Reason (required)</label><textarea class="input textarea" id="reason" rows="3"{inv}{" readonly" if ro else ""}>{value}</textarea>
      <p class="field__help" id="reason-help">For example: terms forbid it, outside the GTA, not for parents of babies.</p>{err}</div>'''


def reject_dialog(state):
    dismiss = dl('source-drawer', 'proposed')
    desc = 'Trillium Health · prenatal classes won’t run, and later campaigns won’t propose it again.'
    foot = btn('Cancel', dismiss) + btn('Reject', nt('source-toast', 'info'), 'btn--danger')
    if state == 'default':
        return dialog('Reject this source?', reason_field(), foot, dismiss, desc)
    if state == 'invalid':
        return dialog('Reject this source?', reason_field(invalid=True), foot, dismiss, desc)
    if state == 'busy':
        return dialog('Reject this source?', reason_field('Terms don’t allow copying their class listings.', ro=True), btn('Cancel', None, '', None, ' disabled') + '<button type="button" class="btn btn--danger" aria-busy="true" disabled><span class="spinner" aria-hidden="true"></span>Rejecting…</button>', dismiss, desc)
    return dialog('Reject this source?', reason_field('Terms don’t allow copying their class listings.'), btn('Cancel', dismiss) + btn('Try again', nt('source-toast', 'info'), 'btn--danger'), dismiss, desc,
                  alert=fail_alert('<b>Couldn’t reject it.</b> The catalog didn’t answer. Your reason is kept; try again.'))


def retire_dialog(state):
    dismiss = dl('source-drawer')
    desc = 'Mississauga Library · events stops running for good. Its 63 runs and the 46 upcoming events already written stay. You can’t undo this; a later campaign can propose it again.'
    if state == 'default':
        return dialog('Retire Mississauga Library · events?', '', btn('Keep it', dismiss) + btn('Retire', nt('source-toast', 'info'), 'btn--danger'), dismiss, desc)
    if state == 'busy':
        return dialog('Retire Mississauga Library · events?', '', btn('Keep it', None, '', None, ' disabled') + '<button type="button" class="btn btn--danger" aria-busy="true" disabled><span class="spinner" aria-hidden="true"></span>Retiring…</button>', dismiss, desc)
    return dialog('Retire Mississauga Library · events?', '', btn('Keep it', dismiss) + btn('Try again', nt('source-toast', 'info'), 'btn--danger'), dismiss, desc,
                  alert=fail_alert('<b>Couldn’t retire it.</b> A run is starting for this source. Try again once it ends.'))


def gen_dialog(state):
    dismiss = dl('source-drawer', 'no-adapter')
    title = 'Generate an adapter for Halton Region · breastfeeding clinics?'
    steps = [('Record a fixture from one live request', 'done'), ('Write the adapter', 'done'), ('Write its test from the fixture', 'now'), ('Check what the adapter may do', 'wait'), ('Run the test', 'wait')]
    if state == 'default':
        body = '<ul class="steps-live">' + ''.join(f'<li data-step="wait">{Is("chevron-right")}{t}</li>' for t, _ in steps) + '</ul><p class="text-muted" style="margin-top: var(--space-3);">About a minute. It makes 1 request to halton.example. You can read the code under adapters/src_0011/ before it runs.</p>'
        return dialog(title, body, btn('Cancel', dismiss) + btn('Generate', dl('generate-adapter', 'busy'), 'btn--primary', 'code'), dismiss)
    if state == 'busy':
        icon = {'done': 'check', 'now': 'clock', 'wait': 'chevron-right'}
        body = '<ul class="steps-live" aria-live="polite">' + ''.join(f'<li data-step="{s}">{Is(icon[s])}{t}</li>' for t, s in steps) + '</ul>'
        return dialog(title.replace('?', ''), body, btn('Close', dismiss, '', None) + busy_btn('Generating…'), dismiss, 'You can close this; generation carries on and the source shows the result.')
    if state == 'failed':
        st = [('Record a fixture from one live request', 'done'), ('Write the adapter', 'done'), ('Write its test from the fixture', 'done'), ('Check what the adapter may do', 'done'), ('Run the test', 'failed')]
        icon = {'done': 'check', 'failed': 'x'}
        body = fail_alert('<b>The test failed, so the adapter wasn’t registered.</b> It found 9 clinics but expected 11: two dates use “Every 2nd Tuesday”, which it didn’t read.') + '<ul class="steps-live">' + ''.join(f'<li data-step="{s}">{Is(icon[s])}{t}</li>' for t, s in st) + '</ul>'
        return dialog('Adapter not registered', body, btn('Close', dismiss) + btn('Try again', dl('generate-adapter', 'busy'), 'btn--primary', 'retry'), dismiss)
    st = [(t, 'done') for t, _ in steps]
    body = '<ul class="steps-live">' + ''.join(f'<li data-step="done">{Is("check")}{t}</li>' for t, _ in st) + '</ul><p style="margin-top: var(--space-3);"><b>11 of 11 expected events found.</b> The adapter is at <code>adapters/src_0011/</code>.</p>'
    return dialog('Adapter registered', body, btn('Close', dismiss) + btn('Run now', nt('job-toast', 'info'), 'btn--primary', 'play'), dismiss)


def schedule_dialog(state):
    dismiss = dl('source-drawer')
    val, inv, ro = '1', '', ''
    unit = '<option selected>days</option><option>hours</option><option>minutes</option>'
    err = ''
    if state == 'invalid':
        val = '5'
        unit = '<option>days</option><option>hours</option><option selected>minutes</option>'
        inv = ' aria-invalid="true" aria-describedby="every-help every-err"'
        err = f'<p class="field__error" id="every-err">{Is("alert")}Choose 15 minutes or more, to stay polite to the site.</p>'
    else:
        inv = ' aria-describedby="every-help"'
    if state == 'busy':
        ro = ' readonly'
    body = f'''<div class="field"><label class="field__label" for="every">Run every</label><div class="cluster"><input class="input" id="every" type="number" min="1" value="{val}" style="max-width: 6rem;"{inv}{ro}>
      <label><span class="sr-only">Unit</span><select class="select" aria-label="Unit"{" disabled" if ro else ""}>{unit}</select></label></div>
      <p class="field__help" id="every-help">At least 15 minutes. The next run is counted from the last successful one.</p>{err}</div>'''
    foot = btn('Cancel', dismiss) + btn('Save schedule', nt('source-toast', 'success'), 'btn--primary')
    al = ''
    if state == 'busy':
        foot = btn('Cancel', None, '', None, ' disabled') + busy_btn('Saving…')
    if state == 'failed':
        foot = btn('Cancel', dismiss) + btn('Try again', nt('source-toast', 'success'), 'btn--primary')
        al = fail_alert('<b>Couldn’t save the schedule.</b> The catalog didn’t answer. Try again.')
    return dialog('Schedule Mississauga Library · events', body, foot, dismiss, alert=al)


def run_due_dialog(state):
    dismiss = pg('jobs')
    lst = '<ul class="src-due"><li><b>Toronto Public Library · programs</b><span><span class="mono">tpl.example</span> · due 1 h ago</span></li><li><b>Brampton Library · events</b><span><span class="mono">bramptonlibrary.example</span> · due 20 min ago</span></li><li><b>EarlyON York · calendar</b><span><span class="mono">earlyonyork.example</span> · due now</span></li></ul><p class="text-muted" style="margin-top: var(--space-3);">3 more are due. 7 sources that need attention are skipped.</p>'
    if state == 'default':
        return dialog('Run 6 due sources now?', '<p>They join the queue. Up to 4 run at once, one per site.</p>' + lst, btn('Cancel', dismiss) + btn('Run 6 now', nt('job-toast', 'info'), 'btn--primary', 'play'), dismiss)
    if state == 'busy':
        return dialog('Run 6 due sources now?', '<p>They join the queue. Up to 4 run at once, one per site.</p>' + lst, btn('Cancel', None, '', None, ' disabled') + busy_btn('Queuing…'), dismiss)
    return dialog('Run 6 due sources now?', lst, btn('Cancel', dismiss) + btn('Try again', nt('job-toast', 'info'), 'btn--primary'), dismiss,
                  alert=fail_alert('<b>Couldn’t queue them.</b> Fonti’s worker didn’t answer. Nothing was queued.'))


def cancel_dialog(state):
    dismiss = pg('run', 'running')
    desc = 'City of Mississauga · drop-in programs stops after its current request. No file is written and its cursor stays where the last good run left it.'
    if state == 'default':
        return dialog('Cancel this run?', '', btn('Keep running', dismiss) + btn('Cancel run', pg('run', 'cancelled'), 'btn--danger', 'stop'), dismiss, desc)
    if state == 'busy':
        return dialog('Cancel this run?', '<p class="inline-status" role="status"><span class="spinner" aria-hidden="true"></span>Finishing the current request…</p>', btn('Keep running', None, '', None, ' disabled') + '<button type="button" class="btn btn--danger" aria-busy="true" disabled><span class="spinner" aria-hidden="true"></span>Cancelling…</button>', dismiss, desc)
    return dialog('Cancel this run?', '', btn('Keep running', dismiss) + btn('Try again', pg('run', 'cancelled'), 'btn--danger'), dismiss, desc,
                  alert=fail_alert('<b>Couldn’t cancel it.</b> The run had already finished. Open it to see the result.'))


def start_dialog(state):
    dismiss = pg('campaigns')
    inv_d, err, ro = ' aria-describedby="for-help"', '', ''
    val = '72'
    if state == 'invalid':
        val = '800'
        inv_d = ' aria-invalid="true" aria-describedby="for-help for-err"'
        err = f'<p class="field__error" id="for-err">{Is("alert")}Choose from 1 hour to 30 days (720 hours).</p>'
    if state == 'busy':
        ro = ' disabled'
    body = f'''<div class="stack"><div class="field"><label class="field__label" for="profile">Profile</label><select class="select" id="profile"{ro}><option>{PROFILE}</option></select></div>
      <div class="field"><label class="field__label" for="for">Run for, in hours</label><input class="input" id="for" type="number" min="1" max="720" value="{val}"{inv_d}{" readonly" if ro else ""} style="max-width: 8rem;">
        <p class="field__help" id="for-help">1 to 720 hours. It stops sooner if its plan is done. Up to 20,000 requests a day.</p>{err}</div>
      <p class="box box--quiet">Plan: 8 categories × 25 municipalities × 4–6 queries = 1,184 steps, Mississauga and Toronto first. Sources that pass every rule are approved and start running; the rest wait for you.</p></div>'''
    foot = btn('Cancel', dismiss) + btn('Start campaign', pg('campaign', 'starting'), 'btn--accent', 'play')
    al = ''
    if state == 'busy':
        foot = btn('Cancel', None, '', None, ' disabled') + busy_btn('Starting…')
    if state == 'failed':
        foot = btn('Cancel', dismiss) + btn('Open the running campaign', pg('campaign'), 'btn--primary')
        al = fail_alert('<b>A campaign for this profile is already running.</b> Stop it first, or let it finish.')
    return dialog('Start a campaign', body, foot, dismiss, alert=al)


def stop_dialog(state):
    dismiss = pg('campaign')
    desc = 'It stops at its next checkpoint, within 30 seconds, with step 412 saved. Resume carries on from there. Approved sources keep running on their schedules.'
    if state == 'default':
        return dialog('Stop this campaign?', '', btn('Keep running', dismiss) + btn('Stop campaign', pg('campaign', 'stopped'), 'btn--danger', 'stop'), dismiss, desc)
    if state == 'busy':
        return dialog('Stop this campaign?', '<p class="inline-status" role="status"><span class="spinner" aria-hidden="true"></span>Waiting for the checkpoint…</p>', btn('Keep running', None, '', None, ' disabled') + '<button type="button" class="btn btn--danger" aria-busy="true" disabled><span class="spinner" aria-hidden="true"></span>Stopping…</button>', dismiss, desc)
    return dialog('Stop this campaign?', '', btn('Keep running', dismiss) + btn('Try again', pg('campaign', 'stopped'), 'btn--danger'), dismiss, desc,
                  alert=fail_alert('<b>Couldn’t stop it.</b> Fonti’s worker didn’t answer. The campaign is still running; try again.'))


DIALOGS = {
    'source-drawer': ('One source', 'sources', 'default', ['L2-055', 'L2-002', 'L2-035', 'L2-014', 'L2-013'], source_drawer,
                      ['default', 'loading', 'proposed', 'attention', 'no-adapter', 'rejected', 'retired', 'busy', 'failed'],
                      {'invalid': 'The drawer has no inputs; its actions open their own dialogs.'}),
    'approve-source': ('Approve source', 'sources', 'review', ['L2-009', 'L2-010', 'L2-025'], approve_dialog, ['default', 'invalid', 'busy', 'failed', 'forbids'], {}),
    'reject-source': ('Reject source', 'sources', 'review', ['L2-009'], reject_dialog, ['default', 'invalid', 'busy', 'failed'], {}),
    'retire-source': ('Retire source', 'sources', 'default', ['L2-009'], retire_dialog, ['default', 'busy', 'failed'], {'invalid': 'A confirmation with no inputs.'}),
    'generate-adapter': ('Generate adapter', 'sources', 'default', ['L2-013', 'L2-014', 'L2-030'], gen_dialog, ['default', 'busy', 'failed', 'success'], {'invalid': 'No inputs.'}),
    'schedule-source': ('Schedule source', 'sources', 'default', ['L2-018'], schedule_dialog, ['default', 'invalid', 'busy', 'failed'], {}),
    'run-due': ('Run all due', 'jobs', 'default', ['L2-016', 'L2-054'], run_due_dialog, ['default', 'busy', 'failed'], {'invalid': 'A confirmation with no inputs.'}),
    'cancel-job': ('Cancel run', 'run', 'running', ['L2-054', 'L2-034'], cancel_dialog, ['default', 'busy', 'failed'], {'invalid': 'A confirmation with no inputs.'}),
    'start-campaign': ('Start a campaign', 'campaigns', 'default', ['L2-044', 'L2-056'], start_dialog, ['default', 'invalid', 'busy', 'failed'], {}),
    'add-filter': ('Add a filter', 'sources', 'filtered', ['L2-066'], add_filter_dialog, ['default', 'empty'],
                   {'busy': 'Adding a filter only changes the address; nothing waits.', 'invalid': 'Add filter stays disabled until there is a value to choose (the empty state).'}),
    'save-view': ('Save this view', 'sources', 'filtered', ['L2-069'], lambda st: name_dialog('view', st), ['default', 'invalid'],
                  {'busy': 'Saving a view is immediate; the dialog closes and the view is listed.'}),
    'new-collection': ('New collection', 'sources', 'default', ['L2-068'], lambda st: name_dialog('collection', st), ['default', 'invalid'],
                       {'busy': 'Creating a collection is immediate; the dialog closes and the collection is listed.'}),
    'export-sources': ('Export sources', 'sources', 'default', ['L2-074', 'L2-070'], export_dialog, ['default', 'private'],
                       {'busy': 'The file downloads at once and the dialog closes.', 'invalid': 'No inputs that can be wrong.'}),
    'shortcuts': ('Keyboard shortcuts', 'sources', 'dense', ['L2-076'], shortcuts_dialog, ['default'],
                  {'busy': 'A list to read; nothing to do.', 'invalid': 'No inputs.'}),
    'bulk-reject': ('Reject the selected sources', 'sources', 'selected', ['L2-070', 'L2-009'], bulk_reject_dialog, ['default', 'ready'],
                    dict(CONFIRM_NA, invalid='Reject stays disabled until a reason is written (the default state).')),
    'bulk-visibility': ('Set the visibility of every match', 'sources', 'all-matching', ['L2-070', 'L2-074'], bulk_visibility_dialog, ['default'],
                        dict(CONFIRM_NA, invalid='A confirmation with no inputs.')),
    'new-tag': ('New tag', 'tags-manage', 'default', ['L2-078', 'L2-063'], lambda st: tag_dialog('new', st), ['default', 'invalid', 'busy', 'failed'], {}),
    'edit-tag': ('Rename or edit a tag', 'tags-manage', 'default', ['L2-078', 'L2-063'], lambda st: tag_dialog('edit', st), ['default', 'invalid', 'busy', 'failed', 'unused'], {}),
    'merge-tag': ('Merge tags', 'tags-manage', 'default', ['L2-082', 'L2-077'], merge_dialog, ['default', 'unused', 'loading', 'error', 'none', 'busy', 'failed'],
                  {'invalid': 'Merge into only offers tags that can be chosen; with none to offer, Merge stays disabled (the none state).'}),
    'delete-tag': ('Delete a tag', 'tags-manage', 'default', ['L2-082', 'L2-077', 'L2-069'], delete_tag_dialog, ['default', 'unused', 'views', 'loading', 'error', 'busy', 'failed'],
                   {'invalid': 'A confirmation with no inputs.'}),
    'stop-campaign': ('Stop campaign', 'campaign', 'default', ['L2-044'], stop_dialog, ['default', 'busy', 'failed'], {'invalid': 'A confirmation with no inputs.'}),
}


# ── Notifications ──────────────────────────────────────────────────────────
def toast(kind, text, action=None, icon='check-circle', alert=False):
    act = f'<button class="toast__action" type="button" data-mock-href="{action[1]}">{action[0]}</button>' if action else ''
    role = ' role="alert"' if alert else ''
    return f'<div class="toast toast--{kind}"{role}>{I(icon)}<div class="toast__body"><p class="toast__text">{text}</p></div>{act}<button class="close" type="button" aria-label="Dismiss">{Is("x")}</button></div>'


def region(toasts):
    return f'<div class="toast-region" role="status" aria-live="polite">{toasts}</div>'


def banner(kind, title, text, action=None, persistent=False):
    icon = {'warning': 'wifi-off', 'success': 'check-circle', 'info': 'pause', 'danger': 'alert'}[kind]
    act = f'<div class="alert__actions">{action}</div>' if action else ''
    close = '' if persistent else f'<button class="close" type="button" aria-label="Dismiss">{Is("x")}</button>'
    role = 'alert' if kind == 'danger' else 'status'
    return f'<div class="alert alert--{kind} banner" role="{role}" style="position: fixed; inset: 0 0 auto; z-index: var(--z-toast); border-radius: 0;">{I(icon)}<div class="alert__body"><p class="alert__title">{title}</p><p>{text}</p>{act}</div>{close}</div>'


NOTES = {
    'job-toast': ('Job feedback', 'jobs', 'default', ['L2-054', 'L2-057', 'L2-016'], {
        'info': lambda: region(toast('info', 'Queued Mississauga Library · events. It starts when a slot is free.', ('View', pg('jobs', 'running')), 'clock')),
        'success': lambda: region(toast('success', 'Mississauga Library · events finished: 12 events written.', ('Open run', pg('run')))),
        'warning': lambda: region(toast('warning', 'Brampton Library · events had nothing new. No file was written.', ('Open run', pg('run', 'nothing-new')), 'triangle')),
        'danger': lambda: region(toast('danger', 'Peel Public Health · prenatal classes failed: returned no items. It now needs attention.', ('Open run', pg('run', 'failed')), 'alert', True)),
        'stacked': lambda: region(toast('success', 'Toronto Public Health · breastfeeding drop-ins finished: 7 events written.', ('Open run', pg('run'))) +
                                  toast('warning', 'Brampton Library · events had nothing new.', None, 'triangle') +
                                  toast('danger', 'Credit Valley stroller walks failed: the site asked for a bot check.', ('Open run', pg('run', 'failed')), 'alert', True)),
    }, {}),
    'source-toast': ('Source feedback', 'sources', 'review', ['L2-009', 'L2-035', 'L2-018'], {
        'info': lambda: region(toast('info', 'Rejected Trillium Health · prenatal classes. Later campaigns won’t propose it.', None, 'ban')),
        'success': lambda: region(toast('success', 'Approved Trillium Health · prenatal classes. It runs once its adapter passes a test.', ('Undo', pg('sources', 'review')))),
        'warning': lambda: region(toast('warning', 'Credit Valley stroller walks needs attention: the site asked for a bot check. Batch runs skip it.', ('Open', dl('source-drawer', 'attention')), 'triangle')),
        'danger': lambda: region(toast('danger', 'Couldn’t approve Trillium Health · prenatal classes. Nothing changed.', ('Try again', dl('approve-source', 'failed')), 'alert', True)),
    }, {}),
    'campaign-toast': ('Campaign feedback', 'campaign', 'default', ['L2-044', 'L2-045', 'L2-046'], {
        'info': lambda: region(toast('info', 'Campaign 3 resumed at step 261. Nothing is repeated.', None, 'play')),
        'success': lambda: region(toast('success', 'Campaign 3 finished its plan: 402 candidates, 18,733 events written.', ('Open', pg('campaign', 'complete')))),
        'warning': lambda: region(toast('warning', 'Campaign 3 used today’s 20,000 requests. It waits until midnight.', ('Open', pg('campaign', 'waiting')), 'clock')),
        'danger': lambda: region(toast('danger', 'Campaign 3 stopped: the language model didn’t answer. Its state is saved; resume when it’s back.', ('Resume', nt('campaign-toast', 'info')), 'alert', True)),
    }, {}),
    'tag-toast': ('Tag feedback', 'tags-manage', 'default', ['L2-078', 'L2-082'], {
        'success': lambda: region(toast('success', 'Created “Weekend”.')),
        'saved': lambda: region(toast('success', 'Saved “Prenatal”.')),
        'merged': lambda: region(toast('success', 'Merged “Drop-ins” into “Drop-in”.')),
        'deleted': lambda: region(toast('success', 'Deleted “Twins”. Every record was kept.')),
        'deleted-searched': lambda: region(toast('success', 'Deleted “Prenatal”. Every record was kept. It left your search in Find by tag.')),
    }, {'info': 'Creating, saving, merging and deleting a tag either work or fail; nothing is queued.', 'warning': 'A name that breaks a rule is said beside the field, in the dialog.',
        'danger': 'A change that fails keeps its dialog open and says so there (dialogs/new-tag/failed, dialogs/merge-tag/failed, dialogs/delete-tag/failed).'}),
    'connection-banner': ('Connection', 'dashboard', 'default', ['L2-057', 'L2-051'], {
        'info': lambda: banner('info', 'Fonti is stopping', 'Running jobs finish their current request and the campaign pauses at its next checkpoint.'),
        'success': lambda: banner('success', 'Reconnected', 'Everything on this page is up to date.'),
        'warning': lambda: banner('warning', 'Lost connection to Fonti. Retrying…', 'Jobs and campaigns carry on if Fonti is still running. This page updates when it reconnects.', f'<button type="button" data-mock-href="{nt("connection-banner", "success")}">Retry now</button>', True),
        'danger': lambda: banner('danger', 'Fonti has stopped', 'Run fonti serve in your terminal to start it again. A running campaign resumes from its last checkpoint.', None, True),
    }, {'stacked': 'A banner, not a toast; only one shows at a time.'}),
    'agent-banner': ('Agent jobs', 'campaign', 'default', ['L2-097', 'L2-091', 'L2-101'], {
        **{name: (lambda title=title, tone=tone: banner(tone, title, 'agent_0014', f'<a href="{pg("settings")}#agent">See jobs</a>', True))
           for name, title, tone in [('tutti-waiting', 'Waiting for Tutti', 'info'), ('tutti-running', 'Running · Tutti', 'info'),
                                     ('tutti-fallback', 'Running · Here', 'info'), ('tutti-failed', 'Failed · Tutti', 'danger'),
                                     ('tutti-succeeded', 'Succeeded · Tutti', 'success')]},

        'info': lambda: banner('info', 'Claude Code is working on 2 jobs', 'Running agent_0014 · Here', f'<a href="{pg("settings")}#agent">See jobs</a>', True),
        'danger': lambda: banner('danger', 'agent_0011 failed', 'Claude Code took longer than 300 seconds. The campaign pauses at its checkpoint and takes it up again.', f'<a href="{pg("settings", "agent-offline")}#agent">See jobs</a>'),
        'warning': lambda: banner('warning', 'The Claude Code agent is not running', 'Install it with node scripts/install.mjs. Campaigns pause at their next checkpoint until it is back.', f'<a href="{pg("settings", "agent-offline")}#agent">See the agent</a>', True),
    }, {'success': 'See tutti-succeeded for the live result.', 'stacked': 'One banner at a time: offline, then a failure, then running.'}),
}


# ── Write everything ───────────────────────────────────────────────────────
def write(path, html):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(html, encoding='utf-8')


def main():
    manifest = {'project': 'Fonti',
                'required_states': {'page': ['default', 'loading', 'empty', 'error'], 'dialog': ['default', 'busy', 'invalid'],
                                    'notification': ['info', 'success', 'warning', 'danger']},
                'screens': []}
    for sid, (title, route, reqs, fn, states, na) in PAGES.items():
        for st in states:
            desc = f'Fonti · {title} · {st}'
            write(ROOT / 'pages' / sid / f'{st}.html', document('page', sid, st, title, reqs, desc, page_body(sid, st), states))
        manifest['screens'].append({'id': sid, 'kind': 'page', 'title': title, 'route': route, 'requirements': reqs, 'states': states, 'not_applicable': na})
    for did, (title, under, under_state, reqs, fn, states, na) in DIALOGS.items():
        for st in states:
            body = page_body(under, under_state, inert=True) + '\n' + fn(st)
            write(ROOT / 'dialogs' / did / f'{st}.html', document('dialog', did, st, title, reqs, f'Fonti · {title} · {st}', body, states))
        manifest['screens'].append({'id': did, 'kind': 'dialog', 'title': title, 'opens_from': under, 'requirements': reqs, 'states': states, 'not_applicable': na})
    for nid, (title, under, under_state, reqs, variants, na) in NOTES.items():
        states = list(variants)
        for st in states:
            live = not (nid == 'connection-banner' and st in ('warning', 'danger'))
            body = page_body(under, under_state, live=live) + '\n' + variants[st]()
            write(ROOT / 'notifications' / nid / f'{st}.html', document('notification', nid, st, title, reqs, f'Fonti · {title} · {st}', body, states))
        manifest['screens'].append({'id': nid, 'kind': 'notification', 'title': title, 'opens_from': under, 'requirements': reqs, 'states': states, 'not_applicable': na})
    (ROOT / 'manifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
    n = sum(len(s['states']) for s in manifest['screens'])
    print(len(manifest['screens']), 'screens,', n, 'files')


if __name__ == '__main__':
    main()
