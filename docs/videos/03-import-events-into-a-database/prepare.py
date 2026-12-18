# Writes two files in Oggio's format from Toronto Public Library's open events feed, for the film to import.
# Only what the feed states is copied: nothing is invented, as Fonti's own mapping requires (L2-020).
# Usage: python prepare.py <output folder> <first day> (such as 2026-12-18)
import json
import sys
import urllib.request
from datetime import date, timedelta
from pathlib import Path

FEED = ('https://ckan0.cf.opendata.inter.prod-toronto.ca/dataset/fb343332-03cd-40b9-a1c8-c03a4a85ca1e'
        '/resource/aa5e1425-77f4-4cb4-a8ea-eb5ce7d4f34c/download/tpl-events-feed.json')
OFFSET = '-05:00'  # Toronto in winter; the feed gives local times.


def event(item):
    result = {
        # A recurring event keeps one EventID for every date, so its start is part of the ID.
        'externalId': f"tpl-{item['EventID']}-{item['StartTime'][:16].replace(':', '')}",
        'title': item['Title'].strip(),
        'start': item['StartTime'] + OFFSET,
        'end': item['EndTime'] + OFFSET,
        'venue': f"{item['LocationName'].strip()} Library",
        'area': 'Toronto',
        'organiser': 'Toronto Public Library',
        'ageMin': 0,
        'ageMax': 5,
        'url': f"https://tpl.bibliocommons.com/events/{item['EventID']}",
    }
    if (item.get('FeaturedImageUrl') or '').startswith('https://'):
        result['image'] = item['FeaturedImageUrl']
    return result


def main(folder, first):
    request = urllib.request.Request(FEED, headers={'User-Agent': 'fonti-film'})
    feed = json.load(urllib.request.urlopen(request))
    # Only events for preschool children alone, so that the ages 0 to 5 are the feed's own.
    # The feed also lists some programs under a closed branch's name, beside the branch running them.
    early = [i for i in feed if (i.get('Audiences') or '').strip() == 'Preschool Children (0-5)'
             and i.get('Status') in ('ACTIVE', 'UPCOMING') and ' - Closed' not in i['LocationName']]
    out = Path(folder)
    out.mkdir(parents=True, exist_ok=True)
    day = date.fromisoformat(first)
    for n in range(2):  # Two runs a day apart; their second and first days overlap.
        days = {(day + timedelta(n + k)).isoformat() for k in range(2)}
        events = sorted((event(i) for i in early if i['StartDateLocal'] in days), key=lambda e: (e['start'], e['venue']))
        name = (day + timedelta(n)).strftime('%Y%m%dT120000Z.json')
        (out / name).write_text(json.dumps({'events': events}, indent=2, ensure_ascii=False), encoding='utf-8')
        print(name, len(events))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
