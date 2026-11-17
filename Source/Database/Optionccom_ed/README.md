# Donor scripts (database `optionccom_ed`)

Re-runnable T-SQL scripts for the **Donor** service, applied in number order to **`optionccom_ed`** only. This folder has its own number sequence starting at `001`; it is separate from `../2.Script`, whose scripts belong to `optionccom_parish` and are never run here.

`optionccom_ed` already holds a full copy of the legacy EcoSystem database (`optionccom_catholicsoft`), data included. The rules for that are in `.claude/architecture/Donor/database/SKILL.md` section 1.1. In short:
- an existing table is reused, never recreated, dropped or rebuilt
- a reused table changes only through guarded `ALTER` statements, and its rows stay
- new tables and every procedure follow rule 0.25 (`Donor.{Feature}`, `Donor.usp_{Feature}_Manage` with `@ActionId`)
- the `Volunteer`, `EMS`, `Event`, `Survey`, `ACH` and `Access` schemas are left alone
- nothing is ever run against `optionccom_catholicsoft`

The general script rules of `../README.md` apply here too:
- file name `{NNN}_{Schema}_{Topic}.sql`
- every script can be run more than once
- an applied script is never edited
- `@ActionId` values come from `DefaultNumber`, in order
- lists are paged in SQL
- no secrets and no personal data in a script

Apply with `sqlcmd -C -I -b -d optionccom_ed -i {script}`, with the password in `SQLCMDPASSWORD` and never in a file. Apply each script twice to prove it can be re-run.

| Script | Creates or changes | Applied |
|---|---|---|
| `001_dbo_PasswordEncryption.sql` | **rewritten 2026-11-17 (owner request; an exception to the never-edit rule, as `../2.Script/042`):** `dbo.fn_PasswordEncrypt` and `dbo.fn_PasswordDecrypt` (AES-256 `ENCRYPTBYPASSPHRASE`, the key from the sqlcmd variable `PasswordEncryptionKey` kept inside them, `WITH ENCRYPTION`; until then a database master key, `PasswordCertificate` and `PasswordKey`), `dbo.UserDetails.PasswordEncrypted` (guarded ADD), `dbo.usp_Password_Encrypt`, `dbo.fn_PasswordMatches`, `dbo.fn_PasswordDecrypt` (passwords up to 50 characters) | 2026-11-14, twice |
| `002_dbo_UserDetails_PasswordConvert.sql` | fills `PasswordEncrypted` (own legacy password through `dbo.DecryptUserPassword`, else `DefaultUserPassword`), `IX_UserDetails_Email`; since 2026-11-17 it encrypts with `dbo.fn_PasswordEncrypt` (no more `PasswordKey`) | 2026-11-14, twice (570 converted, 1 default) |
| `003_Donor_Menu.sql` | `UX_Menu_List_RoleId_Menu_Id`, 45 rows of `Donor.Menu_List` (MERGE on RoleId, Menu_Id) | 2026-11-14, twice |
| `004_Access_PasswordReset.sql` | `Access.PasswordResetRequests` `TokenHash`, `ExpiresAt`, `UsedAt` and two indexes, `IX_Ref_DonorDetails_DonorId`, `Donor.usp_PasswordReset_Manage` (ActionId 1 to 3) | 2026-11-14, twice |
| `005_Donor_Authentication.sql` | `Donor.fn_UserMembership`, `Donor.usp_Authentication_GetUser`, `Donor.usp_Authentication_GetAccess`, `Donor.usp_Authentication_ChangePassword`, `Donor.usp_Registration_Manage` (ActionId 1 to 3) | 2026-11-14, twice |

| `006_Donor_Authentication_MenuShape.sql` | `Donor.usp_Authentication_GetUser` version 2: menu kind 1 top / 2 child, accessRight 1 (the shared app's meaning) | 2026-11-14, twice |
| `007_dbo_UserDetails_SsoTrigger.sql` | disables the legacy trigger `dbo.EDV_SSOUserInsert` (owner decision, Donor phase 1) | 2026-11-16, twice |
| `008_Donor_Directory.sql` | phase 1 list indexes (Ref_DonorDetails, GroupsDetails, DonorGroupMembers, Ref_NewGroupMemberDetails, LastImporteddonors, Organizations), menu rows 109 / 223 and General Settings removed, table types `OrganizationAccessList`, `DonorAccessList`, `DonorImportRow`, `GroupMemberList`, `IdList` | 2026-11-16, twice |
| `009_Donor_Organization.sql` | `Donor.fn_OrganizationMember`, `Donor.usp_Lookup_Get` (ActionId 1 to 3), `Donor.usp_Organization_Manage` (ActionId 1, 2, 4 to 8; 3 reserved) | 2026-11-16, twice (re-applied twice after a header-only change) |
| `010_Donor_Donor.sql` | `Donor.fn_DonorProfile`, `Donor.usp_Donor_Manage` (ActionId 1 to 12), `Donor.usp_Profile_Manage` (ActionId 2, 4, 6) | 2026-11-16, twice (re-applied twice after a header-only change) |
| `011_Donor_Import.sql` | table type `Donor.ImportEmailList`, `Donor.usp_DonorImport_Manage` (ActionId 1 check e-mails, 2 commit with `Donor.DonorImportRow`, 3 revert list, 4 revert; the revert list is the legacy `Donor.LastImporteddonors`) | 2026-11-16, twice |
| `012_Donor_Group.sql` | table type `Donor.GroupMemberUpdateList`, `Donor.fn_UserOrganization`, `Donor.usp_Group_Manage` (ActionId 1 to 14), `Donor.usp_Membership_Manage` (ActionId 1 to 2), `Donor.usp_Subscription_Manage` (ActionId 1 to 6), `Donor.usp_Registration_Manage` re-created (ActionId 3 links the pending group invitations of a new account's e-mail; the rest as `005`) | 2026-11-16, twice (re-applied twice after the e2e fixes of the same day, before any other use) |
| `013_Donor_Event.sql` | new tables `Donor.Event` (PK, CHECK status 1 to 4 and end not before start, `IX_Event_OrgId_IsDeleted_StartDate`), `Donor.EventItem` (FK, `IX_EventItem_EventId_IsDeleted`), `Donor.EventImage` (FK, `IX_EventImage_EventId`); one-time copy of `Event.Events` (72) and `Event.InKindRequests` (43) with the same ids, guarded on `Donor.Event` being empty, identities reseeded to 72 / 43, legacy `IsActive` inverted, no images; table type `Donor.EventItemList`; `Donor.usp_Event_Manage` (ActionId 1 to 9) | 2026-11-16, twice (first run copied 72 + 43, second copied nothing) |
| `014_Donor_Category.sql` | `IX_OrgDonationPurposeCategory_OrgId_IsDeleted` on the legacy table (rows unchanged), `Donor.usp_Category_Manage` (ActionId 1 to 6) | 2026-11-16, twice |
| `015_Donor_InHand.sql` | guarded indexes on the legacy in-hand tables (`Donor.InKindOrCashInHand` organisation / donor / group, the three child tables on `Ref_InHandId`) and on the read-only `Donor.Donations` (event, organisation, donor with `PaymentStatusId`); rows unchanged; table type `Donor.InKindLineList`; `Donor.usp_InHand_Manage` (ActionId 1 create, 2 form lists, 3 group members) | 2026-11-16, twice |
| `016_Donor_Donation.sql` | `Donor.fn_OrganizationDonation` (inline: the counted donations of an organisation), `Donor.usp_Donation_Manage` (ActionId 1 cheque status, 2 online list, 3 online history, 4 in-hand list, 5 cheque list, 6 single donor, 7 group donations) | 2026-11-16, twice |
| `017_Donor_Commitment.sql` | guarded indexes on the legacy `Donor.Commitments` (event, donor with `IsItemReceived`) and `Donor.Ref_InKindOrGiftDetails` (`InkindItemId`); rows unchanged; table types `Donor.PledgeLineList`, `Donor.ReceiptLineList`; `Donor.usp_Commitment_Manage` (ActionId 1 save pledges, 2 event picker, 3 delete own, 4 pledge form, 5 my list (donor); 6 pledges list, 7 pledge status, 8 confirmation load, 9 confirm (Admin)) | 2026-11-16, twice |

| `018_dbo_PasswordEncryption_Passphrase.sql` | converts a database built with the first `001` (the steps of `../2.Script/117`, for `dbo.UserDetails` and `Event.Participant`, passwords up to 50 characters): re-encrypts every password with the key kept inside the functions and drops `PasswordKey`, `PasswordCertificate` and the master key | 2026-11-17: rehearsed on LocalDB (old database with a 50-character, a legacy-converted, a default and an Event password, conversion, re-runs, fresh `001` + `002`), then applied to `optionccom_ed` on the development server twice (exit 0) followed by the rewritten `001` (exit 0): 580 passwords converted, the SHA-256 fingerprint of all 580 decrypted passwords identical before and after, 580 / 580 match, 0 keys or certificates left (both legacy triggers of `dbo.UserDetails` were disabled) |

Scripts `001` and `018` need the environment variable `PasswordEncryptionKey` (the password encryption key: keep it in the vault and always use the value the database was built with), and `002` needs `DefaultUserPassword`; `optionccom_ed` on the development server was converted with the same key as `optionccom_parish` (Diocese API user-secrets, `Database:PasswordEncryptionKey`); `DefaultUserPassword` is in the Donor API user-secrets (`Database:DefaultUserPassword`). `Database:DbMasterKeyPassword` is needed only once more, for the master key step of `018` on a restored copy. Next free number: `019`. `012` re-creates `Donor.usp_Registration_Manage` of `005`: run `012` after `005`.
