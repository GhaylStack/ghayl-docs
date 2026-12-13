# Known limitations

A reply link records intent only. MIME metadata cannot prove file safety. There is no delivery confirmation, annual numbering or legal retention workflow.

## Access boundary

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path. Use a test account with Files upload and read access.

The dashboard shows up to 100 recent personal records. Check authorization for each detail view.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)
