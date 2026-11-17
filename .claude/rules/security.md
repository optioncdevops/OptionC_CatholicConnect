---
paths:
  - "Source/Backend/src/**/Security/**/*.cs"
  - "Source/Backend/src/**/Authentication/**/*.cs"
  - "Source/Backend/src/Shared/CatholicConnect.Core/**/*.cs"
  - "Source/Backend/src/Shared/CatholicConnect.Unified/HashEncryption.cs"
  - "Source/Database/**/*Password*.sql"
---

# Security rules (loaded when authentication, authorization or crypto code is opened)

Load `.claude/skills/security-review/SKILL.md` for the full checklist. In short:

- Authorization is server-side: `[Authorize]` plus the service's `[FeatureAccess(...)]`. Scope (parish, diocese, user) comes from `UserContextData`, never from the request.
- A password is handled only in SQL Server as `Source/Database/README.md` rules 9 to 11 say. Never log, return, cache or put one in a URL or an exception message.
- No secret in a committed file: JWT key, connection strings, SMTP and encryption keys come from user secrets or the environment.
- A failure answers through `ResultArgs` with a catalog message, never exception text.
- A change to a sign-in, token or access check needs a test for the refusal case (anonymous, other scope, wrong role).
