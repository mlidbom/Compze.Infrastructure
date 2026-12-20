---
name: no-main-commits-while-a-release-candidate-is-in-ci
description: "hold memory and other commits to main from a release candidate's CI dispatch until main fast-forwards to it"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 67b3fd60-d710-4c64-b1a8-3af8f4ee8602
  modified: 2026-12-20T23:00:39.270Z
---

From the moment I dispatch CI on a release candidate until main fast-forwards to it, push nothing to main, memory
commits included.

**Why:** the release needs main to fast-forward to the candidate, so the candidate must contain main's tip. A memory
commit I pushed to main mid-CI (2026-12-20, 11ae1c7d) made the haigent merge main into a new SHA and run CI again,
which cost one CI round on a release that Compze waited for. A push that touches only `.aigents/` starts no CI on main,
but it still moves main.

**How to apply:** write the memory file at once, and commit and push it after the release's fast-forward. Note the
pending commit in `working-state.md` so a clear doesn't lose it. See [[who-is-told-of-an-internals-release]].
