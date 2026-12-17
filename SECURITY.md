# Security policy

Fonti runs on your own computer and reads content from the web, so we take security reports seriously. Thank you for helping keep Fonti and its users safe.

## Supported versions

| Version | Supported |
|---|---|
| Latest release on `main` | Yes |
| Older releases | No. Please upgrade first. |

## Reporting a vulnerability

**Please don't report security vulnerabilities in public issues, discussions or pull requests.**

Report them privately with GitHub's private vulnerability reporting:

1. Go to the repository's [**Security** tab](https://github.com/QuinntyneBrown/fonti/security).
2. Choose **Report a vulnerability**.
3. Describe the problem and how to reproduce it, which version or commit is affected, and what impact you expect.

Please include as much of this as you can:

- The type of issue, such as server-side request forgery, prompt injection through fetched content, path traversal, a secret leaking into logs or output, CSRF or DNS rebinding against the local web interface, or adapter sandbox escape.
- The affected files, commands or screens.
- A minimal proof of concept, using fictional data and `.example` domains.

## What to expect

- We confirm receipt within 3 business days.
- We aim to share an assessment within 10 business days, and to keep you informed while we work on a fix.
- We credit you in the advisory once it's published, unless you'd rather stay anonymous.

Please give us reasonable time to fix the problem before you disclose it publicly.

## Scope

In scope: the `fonti` command, the local web interface, the HTTP client and its limits, built-in and generated adapters, the catalog, the output files and the import.

Out of scope: the websites and APIs that Fonti reads, and problems that need someone to already control your computer or your user account.
