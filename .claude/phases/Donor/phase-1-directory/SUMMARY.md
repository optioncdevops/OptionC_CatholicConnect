# Phase 1 - Donor Directory - summary

## Result

**State: Closed (2026-11-16)**, with two gates waived by the owner:
- the 100,000-row plan check (`TEST.md` DB-4: "dont run not needed");
- shared files byte-identical in the six apps: `FormPhoneField` and `phoneFormat.ts` stay in `donor` only ("dont you dare to touch other projects").

The owner delegated the browser click-through; it was run as an automated headless-Chrome pass (`TEST.md` UI-1 to UI-8). Items are `Tested`; `Verified` stays with the owner.

## What exists (counts)

| Area | What was built |
|---|---|
| Database | Scripts `007` to `012` in `Source/Database/Optionccom_ed/`, applied twice: SSO trigger disabled (007); indexes, menu rows, table types (008); `fn_OrganizationMember`, look-ups, organisations (009); `fn_DonorProfile`, donors, profile (010); import and revert (011); groups, organisation memberships, subscriptions, registration link (012) |
| Backend | 8 controllers: Lookup (3 actions), Organization (8), Donor (13), Profile (4), Group (14), Membership (2), Subscription (6), DonorImport (5) |
| Tests | Donor API 326, Donor Application 267; `e2e-phase1.ps1` 91 cases, direct and through the gateway |
| Frontend (`donor`) | Modules `organizations`, `donors` (with My Profile and Import Donors), `groups`, `organization`, `subscription`; dashboard also at `/dashboard` |

## Decisions

Owner decisions and every "follow the legacy" decision are in `PHASE.md` 1.1. The main ones:
- SSO trigger disabled; Donor is standalone.
- The Admin or SuperAdmin types first passwords; imported donors have none.
- My Profile lives in `donors` (F-1).
- Groups, memberships and subscriptions are Donor-role only.
- Import headers must be in template order.
- Revert soft-deletes in one transaction.

## Open after closing

- Owner acceptance in the browser (`Verified`).
- Data facts left as they are (legacy):
  - 7 pending group invitations belong to e-mails that have accounts now.
  - Many home organisations are missing from `dbo.Organizations`, so those donors see empty Organization and Subscribe pages.
- The Subscription "Paid" amount and the group donations dialog come with phase 2.
