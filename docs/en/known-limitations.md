# Known limitations

Registration does not confirm delivery. Header and trailer checks cannot establish PDF safety. Development uses a simulated scanner. Outside Development a real scanner is required. Legal retention and disposition are deferred.

## Access boundary

Use a requester with an active unit grant and a separate reviewer with `Permissions.Workflows.Approve` on an active approval path. Use a test account with Files upload and read access.

The dashboard shows up to 100 authorized matches including referrals. Check authorization for each detail view.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)
