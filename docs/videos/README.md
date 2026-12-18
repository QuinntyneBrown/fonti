# Fonti videos

One short, narrated film for each journey in [journeys.md](../journeys.md), made when the journey reaches 100%.

| Journey | Video | Length |
|---|---|---:|
| Set up the workspace | [01-set-up-the-workspace.mp4](01-set-up-the-workspace/01-set-up-the-workspace.mp4) | 2:17 |
| Set up the first profile | [02-set-up-the-first-profile.mp4](02-set-up-the-first-profile/02-set-up-the-first-profile.mp4) | 2:04 |
| Import events into a database | [03-import-events-into-a-database.mp4](03-import-events-into-a-database/03-import-events-into-a-database.mp4) | 2:09 |
| Configure Fonti | [04-configure-fonti.mp4](04-configure-fonti/04-configure-fonti.mp4) | 2:12 |
| Open the local web interface | [05-open-the-local-web-interface.mp4](05-open-the-local-web-interface/05-open-the-local-web-interface.mp4) | 1:51 |
| Load a topic profile | [06-load-a-topic-profile.mp4](06-load-a-topic-profile/06-load-a-topic-profile.mp4) | 2:04 |
| Use the command line | [07-use-the-command-line.mp4](07-use-the-command-line/07-use-the-command-line.mp4) | 2:01 |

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

## Music

| Track | Artist | Source | Licence |
|---|---|---|---|
| Beautiful Boom Bap, 92.99 BPM | Music_Unlimited | [Pixabay](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) | [Pixabay Content License](https://pixabay.com/service/license-summary/) |

The licence does not allow a track to be shared on its own, so never commit the music file.
