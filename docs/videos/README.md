# Fonti videos

The [journey index](../journeys.md) tracks implementation separately. Films 08–34 are short guides recorded with a separate Fonti catalog. They show live screens and command output, including command help and empty states where no job has run. Film 10 covers the Tutti alternative to local Claude Code discovery. Films 10, 23 and 34 show queue configuration without submitting a campaign.

| Journey | Video | Length |
|---|---|---:|
| Set up the workspace | [01-set-up-the-workspace.mp4](01-set-up-the-workspace/01-set-up-the-workspace.mp4) | 2:17 |
| Set up the first profile | [02-set-up-the-first-profile.mp4](02-set-up-the-first-profile/02-set-up-the-first-profile.mp4) | 2:04 |
| Import events into a database | [03-import-events-into-a-database.mp4](03-import-events-into-a-database/03-import-events-into-a-database.mp4) | 2:09 |
| Configure Fonti | [04-configure-fonti.mp4](04-configure-fonti/04-configure-fonti.mp4) | 2:12 |
| Open the local web interface | [05-open-the-local-web-interface.mp4](05-open-the-local-web-interface/05-open-the-local-web-interface.mp4) | 1:51 |
| Load a topic profile | [06-load-a-topic-profile.mp4](06-load-a-topic-profile/06-load-a-topic-profile.mp4) | 2:04 |
| Use the command line | [07-use-the-command-line.mp4](07-use-the-command-line/07-use-the-command-line.mp4) | 2:01 |
| Install Fonti | [08-install-fonti.mp4](08-install-fonti/08-install-fonti.mp4) | 0:31 |
| Discover sources | [09-discover-sources.mp4](09-discover-sources/09-discover-sources.mp4) | 0:31 |
| Discovery with Tutti | [10-discovery-with-tutti.mp4](10-discovery-with-tutti/10-discovery-with-tutti.mp4) | 0:31 |
| Import a source list | [11-import-a-source-list.mp4](11-import-a-source-list/11-import-a-source-list.mp4) | 0:31 |
| Review a source | [12-review-a-source.mp4](12-review-a-source/12-review-a-source.mp4) | 0:31 |
| Approval rules | [13-approval-rules.mp4](13-approval-rules/13-approval-rules.mp4) | 0:31 |
| Built-in adapters | [14-built-in-adapters.mp4](14-built-in-adapters/14-built-in-adapters.mp4) | 0:31 |
| Generate an adapter | [15-generate-an-adapter.mp4](15-generate-an-adapter/15-generate-an-adapter.mp4) | 0:31 |
| Test a fixture | [16-test-a-fixture.mp4](16-test-a-fixture/16-test-a-fixture.mp4) | 0:34 |
| Fetch politely | [17-fetch-politely.mp4](17-fetch-politely/17-fetch-politely.mp4) | 0:34 |
| Run a job | [18-run-a-job.mp4](18-run-a-job/18-run-a-job.mp4) | 0:36 |
| Run a batch | [19-run-a-batch.mp4](19-run-a-batch/19-run-a-batch.mp4) | 0:28 |
| Schedule a source | [20-schedule-a-source.mp4](20-schedule-a-source/20-schedule-a-source.mp4) | 0:31 |
| Oggio event files | [21-oggio-event-files.mp4](21-oggio-event-files/21-oggio-event-files.mp4) | 0:31 |
| Fix a failure | [22-fix-a-failure.mp4](22-fix-a-failure/22-fix-a-failure.mp4) | 0:31 |
| Run a campaign | [23-run-a-campaign.mp4](23-run-a-campaign/23-run-a-campaign.mp4) | 0:34 |
| Follow a campaign | [24-follow-a-campaign.mp4](24-follow-a-campaign/24-follow-a-campaign.mp4) | 0:31 |
| Read the dashboard | [25-read-the-dashboard.mp4](25-read-the-dashboard/25-read-the-dashboard.mp4) | 0:34 |
| Follow job runs | [26-follow-job-runs.mp4](26-follow-job-runs/26-follow-job-runs.mp4) | 0:36 |
| Logs and history | [27-logs-and-history.mp4](27-logs-and-history/27-logs-and-history.mp4) | 0:28 |
| Explore the catalog | [28-explore-the-catalog.mp4](28-explore-the-catalog/28-explore-the-catalog.mp4) | 0:31 |
| Organise sources | [29-organise-sources.mp4](29-organise-sources/29-organise-sources.mp4) | 0:28 |
| Judge source quality | [30-judge-source-quality.mp4](30-judge-source-quality/30-judge-source-quality.mp4) | 0:34 |
| Troubleshoot sources | [31-troubleshoot-sources.mp4](31-troubleshoot-sources/31-troubleshoot-sources.mp4) | 0:31 |
| Source visibility | [32-source-visibility.mp4](32-source-visibility/32-source-visibility.mp4) | 0:31 |
| Work with tags | [33-work-with-tags.mp4](33-work-with-tags/33-work-with-tags.mp4) | 0:31 |
| Here or Tutti | [34-here-or-tutti.mp4](34-here-or-tutti/34-here-or-tutti.mp4) | 0:34 |

## The standard

- **Real screens.** Browser clips click through the real site or app. Terminal clips run the real commands. If a command is shortened, the film says by how much. Never show a mock, invented output or a command that does not work yet as if it did.
- **Voice.** Kokoro-82M from Hugging Face, voice `af_heart`.
- **Music.** Instrumental hip hop from Pixabay, turned down under the voice. Scenes are whole bars, so each cut lands on the beat.
- **Picture.** 1920×1080 at 30 fps, drawn with three.js on WebGPU in the colours and type of the [design system](../design-system/README.md). Scenes change with a swipe. No captions.

## Make a video

A folder `NN-journey/` holds two files you write: `film.json` (scenes, headlines and narration) and `clips.mjs` (the screens to record). Copy them from an existing video. Recordings and audio go to `.cache/`, which is not committed.

You need Node 22, Python 3, PowerShell 7, ffmpeg and a GPU.

```sh
cd docs/videos/_build
npm ci && npx playwright install chromium
node record.mjs ../NN-journey [clip ...]      # real screens
node narrate.mjs ../NN-journey                # voice and music; stops if a line does not fit its scene
node render.mjs ../NN-journey --frame 12 a.jpg   # one still, to check before rendering
node render.mjs ../NN-journey                 # NN-journey.mp4; run it again if it is interrupted
```

| Variable | What it is |
|---|---|
| `MUSIC` | The music file, which you download from its page under [Music](#music) |
| `HF_TOKEN` | Optional. Raises the free quota of the Hugging Face Space that speaks the narration |
| `KOKORO` | Optional. A folder with `kokoro.onnx` and `af_heart.npz`. If the Space refuses, the same model speaks on your computer (`pip install kokoro-onnx`) |

### Recording films 08–34 on Windows

Use a fresh temporary folder outside the checkout. Set both `FILM_HOME` and `FONTI_HOME` to that folder for the recorder and the server. The commands change marks, visibility and profile settings in this catalog. Put the installed `fonti` on PATH. Copy Oggio’s `backend/src/Oggio.Discovery/sources.json` and Fonti’s `docs/schema/oggio-events.schema.json` into the folder. From that folder, run the following commands with a Tutti client token available to the server through `TUTTI_TOKEN`.

```powershell
fonti config set tutti-address https://tutti.local
fonti config set agent-queue tutti
fonti sources import sources.json --topic oggio
fonti serve --port 4655 --no-open --link-file "$env:FILM_HOME/link"
```

Run the recorder from `_build` in number order. The repeated import demonstrates duplicate handling. The installation clip checks the Windows task named Fonti. The short editions hold selected WebGPU frames between swipes so you can read each screen. The standard renderer above animates the entire scene.

## Music

| Track | Artist | Source | Licence |
|---|---|---|---|
| Beautiful Boom Bap, 92.99 BPM | Music_Unlimited | [Pixabay](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) | [Pixabay Content License](https://pixabay.com/service/license-summary/) |

The licence does not allow a track to be shared on its own, so never commit the music file.
