## What and why
<!-- One or two sentences. -->

## How it was verified
<!-- Commands with real output, not adjectives. -->
```
(build / test / lint / audit commands and results)
```

## Quality
- [ ] Build, lint, format, tests pass; no gate weakened (`|| true`, `continue-on-error`, lower threshold)
- [ ] A new check is added to the branch ruleset in this PR
- [ ] Docs match the code; a sentence about a control names the file that enforces it

## Security (tick each class this change touches, name the id from the recurring-issue checklist)
- [ ] RC-01 injection: user text reaching SQL, log, CSV, header, HTML or URL is escaped; hostile-value test added
- [ ] RC-02 unbounded input: regex worst case tested, body and field size capped
- [ ] RC-03 crypto and passwords: AEAD / Argon2id or scrypt, no ECB, no key as IV, nothing sensitive in URL or log
- [ ] RC-04 secrets: no secret value in the diff, `.env` ignored, no default credential, app refuses to start on an empty secret
- [ ] RC-05 authN/authZ: every new endpoint states its auth; identity from the token, not the body; default is closed
- [ ] RC-06 errors: no exception text to the client, no empty catch, health checks really probe
- [ ] RC-07 abuse: rate limit and lockout on public and login endpoints, tested on the real app
- [ ] RC-08 supply chain: actions pinned to SHA, minimal `permissions:`, lock file updated
- [ ] RC-09 dependencies: no vulnerable or EOL package or framework added; audit output pasted
- [ ] RC-12 files and concurrency: atomic write, cleanup on error path, no race between processes
- [ ] None of the above applies (say why in one line)
