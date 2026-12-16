# Phase 4: Donor groups, memberships, following an organization, tracked sharing

Branch: MattMoney `feature/donor-to-mattmoney` (phases 1-3 uncommitted in the same tree). Behaviour follows the Donor service (`Source/Backend/src/Services/Donor`, database `optionccom_ed`) where MM has no rule. Names that clash with MM are renamed (`GAP-ANALYSIS.md` section 2): Donor "Group" = **Donor Circle** (MM "Group" is an admin billing group), Donor "Subscription" = **Follow** (MM "Subscription" is a payment schedule).

## Scope

| # | Item | What |
|---|---|---|
| G1 | Donor circles | A donor creates a family or friends circle, invites donors (by MM user or e-mail), members accept or decline, exit; circle admins; owner leaves only after handing over. Tables in schema `Donor`. |
| G2 | Pay as | Phase 2 one-time and phase 3 recurring gifts may be given as individual, circle or organization (Donor's rule on who may choose which). |
| G3 | Memberships | Donor's referred / invited organizations with accept / decline, mapped onto MM's one-user-row-per-org model (accepting creates or links the role 5 user row in the other church org through the phase 1 sign-up path). |
| G4 | Follow | A donor follows an organization or a circle (Donor "subscription"); list, unfollow. |
| G5 | Tracked sharing | Share an event by link (sharer recorded, expiry, accept), by e-mail to many addresses (stored) and to circles; built on MM's `GetEventShareLink` and public fundraiser link views. |
| G6 | Invitation and giving trees | From the share records: who invited whom, and the gifts that came through each share; admin and donor views. |
| G7 | Notifications | Circle invitations and membership requests feed a notification list (MM `modules/notifications` is placeholder data: replace for donors). |

## Safety rules

- Every read and write checks org, role and circle membership on the server; a donor never sees another circle's members or gifts.
- Share tokens are random, stored hashed, expire, and are rate limited when redeemed anonymously.
- E-mail invitations: rate limited per sender; no address enumeration in answers.
- Scripts dated, guarded, re-runnable, applied to dev `optioncmm` twice.

## Status

**Separation (2026-12-16).**
- A circle recurring gift no longer writes a Billing header.
- One church per donor: membership join and respond and share accept refuse an e-mail that already has a MattMoney user in another organization (outcome 11 / 422). Joining a second church is therefore not possible.
- MattMoney's notifications files are restored. The donor has a separate Notifications page.

Built 2026-12-16 on `feature/donor-to-mattmoney` (not committed). No real payment or mail was sent: tests mock both.

**Built**
- Scripts, each applied to dev `optioncmm` twice with both runs clean, in order: `2026-12-15_Donor_Recurring_Fixes.sql` (phase 3 fixes, 9 batches), `2026-12-15_Donor_Circles.sql` (45), `2026-12-15_Donor_Memberships.sql` (13), `2026-12-15_Donor_Sharing.sql` (31). Two rolled-back verification scripts exercised every new procedure (access refusals, invite, respond, admin flag, transfer, exit, delete, follows, mail allowance 429, pay as circle with replay and a non-member, membership invite / respond / join of a second Platform church, share link / e-mail / circles, resolve, accept, e-mail link reuse, expiry, revoke, trees, report, notifications) and left no data.
- G1 circles (`DonorCircleController`), G4 follow (`DonorFollowController`), G3 memberships (`DonorMembershipController`), G5/G6 sharing and trees (`DonorShareController`, plus the anonymous `DonorSharePublicController.ResolveShare`), G7 notifications (`DonorNotificationController`): church only (except the public resolve), validators, services with the Donor access checks, repositories through `IDapperHandler`. Tables `Donor.Circle`, `CircleMember`, `Follow`, `MailAllowance`, `MembershipInvitation`, `ShareLink`, `ShareReferral`, `CircleShare`, `NotificationRead`. `CircleID` was added to `Donor.Donation` and `Donor.RecurringGift`.
- G2: Pay As 3 = Circle on Donate and Add Recurring Gift. `usp_Donation_BeginOnline` and `usp_RecurringGift_Create` were re-created with an optional `@CircleID`, keeping the idempotency claim and replay first. The request hash only changes when a circle is given, so phase 2/3 replays still match.
- Frontend: donor My Circles (invitations, create), Circle Details (members, invite by e-mail, admin, transfer, exit, delete, follow, events shared in the circle), Following, My Memberships, Sharing (pending link accept, my links with revoke, invitation tree), a Share Event dialog on the event details page, and the public page `/donor-share/{token}`. Admin pages: Donor Circles, Membership Invitations, Share Report and Giving Tree. Menu entries come from `MattMoneyMenuBuilder`. The header bell and the Notifications page now show the donor's real notifications in place of the placeholder data.
- Tests: AdminService `DonorCircleTests` (41) and `DonorShareTests` (49), new cases in `DonorGivingTests`/`DonorRecurringTests` for InvalidCircle, and AcutisService `MattMoneyMenuBuilderDonorCommunityTests` (7). All pass; only the 6 known failures remain.

**Decisions**
- A circle belongs to one church org. An e-mail invitee is a placeholder linked to the donor on sign-in. The owner hands over before leaving. Purpose is required, as in Donor.
- Share tokens: 32 random bytes, base64url (43 characters). Only the SHA-256 hash is stored. A token lasts 30 days and can be revoked. An e-mail link belongs to one person: another account gets "already used". Resolve shows only the event name, organization, dates and place, with the same 404 for every invalid link; a malformed token never reaches the database. Resolve, accept, create and e-mail are rate limited.
- A donor may share only a live event with Global Share on, and only for an organization he follows. The donor admin (write access) may share any live event. Links are built only on a trusted origin.
- Mail goes through MM's `ISMTPMailService`, at most 100 per sender per 60 minutes (kept in the database under an app lock). The text is HTML-encoded. Answers give counts, never which addresses exist.
- Accepting a membership, or a share from another Platform church, reuses the phase 1 join path (`usp_Member_Join`): the same user name and password, and a separate sign-in per org.

**Known limits**
- Gift lists do not yet show the circle name of a gift given as a circle (the Donor Circles admin page shows the totals).
- A share link opened before sign-in is kept in the browser tab (sessionStorage) and offered on the Sharing page after sign-in; MM's sign-in has no return-to path.
- Only donors (role 5) share from the app; the admin share API exists, but no admin page calls it yet.
