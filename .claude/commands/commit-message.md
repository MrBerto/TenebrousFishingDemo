---
description: Generate a concise commit message for currently staged files
---

Look at the staged changes (`git diff --staged` and `git status`) and write a commit message for them. Do not run `git commit` — only produce the message.

The user invoking this command is itself their signal that they've already tested the staged change and found nothing wrong worth flagging. Don't hedge, caveat, or mention testing/verification status in the message — write it as a normal, confident commit message.

Rules:
- First line: short summary (under 70 chars) capturing the *intent* of the change, not a file-by-file listing.
- Follow with a few bullet points (2-5 max) covering the key changes, each focused on *why*/*what changed at a high level*, not restating the diff line by line.
- Each bullet point must be a single unwrapped line (no manual line breaks within a bullet), even if it runs long — this overrides the repo's existing commit style, which wraps bullet text across multiple lines.
- No fluff, no "This commit...", no trailing summary.
- If nothing is staged, say so and stop.
- Match this repo's existing commit style (check `git log` for tone/format) unless it conflicts with the above.

Output the message in a single fenced code block so it's easy to copy into `git commit -m`.
