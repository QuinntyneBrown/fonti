# Support

## Getting help

- **Read the documentation first.** The [README](README.md) covers installation, configuration and usage. The [requirements](docs/specs/L2.md) describe exactly how each feature behaves.
- **Ask a question or report a bug** in [GitHub Issues](https://github.com/QuinntyneBrown/fonti/issues). Search for an existing issue before you open a new one.
- **Report a security problem privately.** Follow [SECURITY.md](SECURITY.md), and never post it in a public issue.

## Before you open an issue

Please include:

- The Fonti version (`fonti --version`) and your operating system.
- The command you ran or the screen you used, and what you expected.
- For a job: the profile or topic, the source ID, the adapter, and whether the job ran against a fixture or the live source.
- The relevant lines from `~/.fonti/logs/`. Check them for secrets and personal data first; Fonti masks the secrets it knows about, but you are responsible for what you post.

## Common checks

| Symptom | What to check |
|---|---|
| No request is made | Set a contact with `fonti config set contact <email-or-url>`. |
| A source fails with "Blocked by robots.txt" | The site disallows that path. Fonti won't fetch it. |
| A source needs attention | Open it, record a new fixture and test the adapter, or generate a new one. |
| The web interface says "Lost connection" | Check that `fonti serve` is still running in your terminal. |
| A sign-in link was already used | Stop Fonti and run `fonti serve` again to get a new link. |

## Support policy

Fonti is maintained on a best-effort basis. There is no guaranteed response time for questions and feature requests.
