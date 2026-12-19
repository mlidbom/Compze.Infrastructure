---
name: nuget-org-trusted-publishing-names-the-new-repository
description: "when nuget.org unlocks Magnus's account, its Trusted Publishing policy for publish.yml must trust mlidbom/Compze.Infrastructure, not the old Compze.Internals"
metadata:
  node_type: memory
  type: project
  originSessionId: 6bee2e9f-6573-4afd-9824-f90cfc95ffdd
  modified: 2026-12-19T21:41:59.538Z
---

nuget.org has locked Magnus's account since 2026-12-10, so publish.yml's `nuget-org` job is paused and no Trusted
Publishing policy exists for this fproj yet. When the account unlocks and Magnus adds one (owner MagnusLidbom), it must
name the repository `mlidbom/Compze.Infrastructure`, workflow file `publish.yml`: the repository was renamed from
mlidbom/Compze.Internals on 2026-12-19.

**Why:** the policy trusts a repository by name; one that names the old repository makes the first nuget.org release
after the unlock fail. Topic [nuget.org Trusted Publishing for the renamed repository](cloyt:topic?id=80354004041a48128555dea1c0f508ee),
deferred by Magnus.

**How to apply:** when Magnus says nuget.org is unlocked, or before un-pausing the `nuget-org` job, remind him of the
policy's repository and workflow file; creating it is his change to an external account. Related:
[[who-is-told-of-an-internals-release]].
