import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const commands = {
  install: ['fonti --version', 'Get-ScheduledTask Fonti | Format-Table TaskName, State'],
  discover: ['fonti discover --help'],
  import: ['fonti sources import sources.json --topic oggio', 'fonti topics'],
  rules: ['fonti profile gta-pregnancy-early-years --auto-approve off', 'fonti profiles'],
  types: ['fonti sources --type rss', 'fonti sources --type html | Select-Object -First 5'],
  mapping: ['fonti source --help'],
  generate: ['fonti adapter generate --help'],
  record: ['fonti adapter record --help'],
  test: ['fonti adapter test --help'],
  run: ['fonti run --help'],
  topics: ['fonti topics'],
  batch: ['fonti run --topic oggio', 'fonti run --due'],
  schedule: ['fonti schedule --help'],
  schema: ['Get-Content oggio-events.schema.json -TotalCount 12'],
  identity: ['Get-Content oggio-events.schema.json | Select-Object -Skip 20 -First 10'],
  failed: ['fonti runs --failed', 'fonti runs --help'],
  status: ['fonti campaign status', 'fonti campaign status --help'],
  history: ['fonti runs --source src_0001', 'fonti source src_0001'],
  logs: ['Get-ChildItem "$env:FONTI_HOME/logs" | Select-Object Name, Length, LastWriteTime'],
  filter: ['fonti sources --topic oggio --state Proposed | Select-Object -First 6'],
  marks: ['fonti source src_0001 --favourite on --tag Review --note "Check the next season"'],
  private: ['fonti source src_0001 --visibility private', 'fonti source src_0001'],
};
const pages = {
  agent: 'settings', settings: 'settings', recent: 'settings', profile: 'profiles/gta-pregnancy-early-years',
  sources: 'sources', drawer: 'sources/src_0001', marked: 'sources/src_0001', reject: 'sources/src_0001',
  campaigns: 'campaigns', start: 'campaigns', jobs: 'jobs', home: '', duplicates: 'sources/compare?tab=duplicates',
  trouble: 'sources/troubleshoot', tags: 'tags', manage: 'tags?tab=manage',
};

export function journeyClips(...names) {
  const cwd = process.env.FILM_HOME;
  if (!cwd || cwd !== process.env.FONTI_HOME) throw Error('Use a separate recording catalog for FILM_HOME and FONTI_HOME.');
  return names.map(name => {
    if (commands[name]) return {
      name, kind: 'terminal', title: 'PowerShell', cwd,
      async run({run, hold}) {
        for (const command of commands[name]) { await run(command); await hold(4); }
      },
    };
    return {
      name, kind: 'browser',
      async run({page, hold, open}) {
        const link = new URL(readFileSync(join(cwd, 'link'), 'utf8').trim());
        if (link.hostname !== '127.0.0.1') throw Error('Expected a local recording server');
        await page.goto(link.href);
        await page.waitForURL(link.origin + '/');
        await open(link.origin + '/' + pages[name]);
        await page.locator('h1').first().waitFor();
        await page.getByText(/^Loading/).first().waitFor({ state: 'hidden' });
        if (name === 'agent' || name === 'recent') {
          await page.getByLabel('Tutti address').waitFor();
          await page.getByText('Online', {exact:true}).first().waitFor();
          await page.getByText(name === 'agent' ? 'Run agent jobs' : 'Recent jobs',{exact:true}).evaluate(el=>el.scrollIntoView({block:'center',behavior:'instant'}));
        }
        if (name === 'start' || name === 'reject') {
          await page.getByRole('button',{name:name==='start'?'Start a campaign':'Reject',exact:true}).first().click();
          await page.getByRole('dialog').last().waitFor();
        }
        await page.evaluate(() => document.fonts.ready);
        await hold(8);
      },
    };
  });
}
