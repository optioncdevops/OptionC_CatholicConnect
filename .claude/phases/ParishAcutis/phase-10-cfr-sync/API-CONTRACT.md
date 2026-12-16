# Phase 10 - API contract of the two CFR Sync pages

Two pages (one route `/cfr-sync`, menu feature 10, since 2026-11-30; the feature and route columns below are the original of 2026-11-23), two controllers with the same six actions (`GetCfrSyncHistory` added 2026-12-16, 12 endpoints in all). Base: `/api/v1/CfrSyncDiocese/{Action}` and `/api/v1/CfrSyncParish/{Action}` (gateway `/parish-acutis/api/v1/...`). Bearer token of an Acutis user.

| Page | Controller | Entity types | Menu feature | Route | CFR identity |
|---|---|---|---|---|---|
| Diocese | `CfrSyncDiocese` | `Diocese`, `DioceseUser` | 10 "CFR Sync - Diocese" | `/cfr-sync-diocese` | `CfrSync:Diocese` |
| Parish | `CfrSyncParish` | `Parish` (main), `Mission`, `ParishUser` | 11 "CFR Sync - Parish" | `/cfr-sync-parish` | `CfrSync:Parish` |

GET needs Read Only or Read/Write on the controller's own feature; POST needs Read/Write (a dry run included). Every answer is the envelope `{ statusCode, statusMessage, resultData, errors[{field,message}], traceId, timestamp, rowUniqueId }`, camelCase; the toast shows `statusMessage`. Validation errors (400, "Invalid Request.") name the field in PascalCase (`Scope`, `Cursor`, `EntityId`, `EntityType`, `PageSize`). Enums are strings (case-insensitive; the number also works). The kind is never sent: the controller decides it, and status, list and run never mix the kinds.

Status codes: 200 (also when rows failed), 400 (validator, or "Entity Type Is Not Valid." for an entity type of the other page), 401, 403 ("You Do Not Have Permission To Perform This Action."), 404 (retry of an entity that is not a row: "No Record Found."), 412 ("CFR Sync Is Not Configured. Contact Your Administrator." when THAT page's identity or the base URL is not set), 500.

## GET GetCfrSyncStatus
No parameters. `resultData`: `{ kind: "Diocese"|"Parish", isConfigured: bool (this page's identity), batchSize: 25, lastRunDate: string|null (UTC), entities: [ { entityType, total, synced, failed, skipped, notSynced, lastProcessedDate|null } ] }`. Diocese page entities: `Diocese`, `DioceseUser`; Parish page: `Parish`, `Mission`, `ParishUser`, in that order. Message "Data Retrieved Successfully.". `isConfigured` false: disable "Sync now" (a dry run still works).

## GET GetCfrSyncList
Query: `pageNumber` (default 1), `pageSize` (1..100, default 10), `search` (prefix of the name, or the exact id), `sortBy` (`EntityType`, `DisplayName`, `Status`, `LastProcessedDate`, `EntityId`; default = push order), `sortDescending`, `entityType` (one of the page's types, else 400), `status` (Synced|Failed|Skipped|NotSynced). `resultData`: `{ items: [ { entityType, entityId, parentDioceseId, identifier, displayName, status: "Synced"|"Failed"|"Skipped"|"Not Synced", lastOutcome, lastErrorCode, lastErrorMessage, lastProcessedDate } ], totalCount, pageNumber, pageSize }`. `identifier` is the id as text. For a user row `entityId` is the `dbo.UserDetails.Id` (a user with both flags appears once in each page).

## GET GetCfrSyncAudit
Query: `entityType` (one of the page's types), `entityId` (>0). `resultData`: array (newest first, at most 50) of `{ id, runId, entityType, entityId, parentDioceseId, identifier, displayName, success, outcome, errorCode, errorMessage, processedDate, triggeredBy, dryRun }`. Never a password.

## GET GetCfrSyncHistory (2026-12-16; needs `usp_CfrSync_Manage` version 5, script `930`, written and NOT applied to any database)
Same feature right as the other reads. Query `CfrSyncHistoryQueryDTO : PagedQueryDTO`: `pageNumber`, `pageSize` (1..100), `search` (name, identifier, error code, message), `sortBy` (`DisplayName`, `EntityType`, `Status`, `ProcessedDate`, `EntityId`; default newest first), `sortDescending`, `entityType?` (one of the page's types, else 400 "Entity Type Is Not Valid."), `status?` (`Synced`|`Failed`|`Skipped`; `NotSynced` is refused 400), `runId?`. Every real push (`DryRun = 0`) of the page's kind. `resultData`: `PagedResult` of `CfrSyncAuditResult` (the fields of GetCfrSyncAudit). Never a password.

## POST RunCfrSync (one batch of at most 25 rows)
Body: `{ scope: "All"|"One"|"FailedOnly", entityId?: int (required for One), includeUsers: bool (default true), dryRun: bool, runId?: guid, cursor?: string, pendingOnly: bool (default false; 2026-12-16, true = Sync Again: only rows CFR does not hold yet, i.e. never pushed, failed or skipped) }`. `One` on the Diocese page = that diocese and its users; on the Parish page = that parish (or mission), its missions and the users of both. `Row` is refused (400). `cursor` matches `^[1-5]:[0-9]{1,9}:[0-9]{1,9}$` (three parts now).
Loop: first call without `runId`/`cursor`; while `remaining > 0` call again with the same body plus the answer's `runId` and `cursor = nextCursor`.
`resultData`: `{ runId, dryRun, processed, succeeded, failed, skipped, remaining, nextCursor: string|null, rows: [ { entityType, entityId, parentDioceseId, identifier, displayName, status: "Synced"|"Failed"|"Skipped"|"Would Send", outcome: "Created"|"Updated"|"NoChange"|"Skipped"|null, errorCode, message, httpStatus } ] }`. In a dry run `succeeded` counts "Would Send" rows, CFR is not called and no audit is written. Messages: "CFR Sync Batch Completed." / "CFR Sync Preview Completed. Nothing Was Sent.". Row `message` examples: "Skipped: Diocese Not Synced." (a diocese user whose diocese failed, or a parish whose diocese CFR does not know while the Diocese identity is not configured), "Skipped: Main Parish Not Synced.", "Skipped: Parish Not Synced.", "Skipped: Last Name Is Missing.", "Skipped: First Name Is Missing.", "Skipped: Email Is Missing.", "Skipped: Password Could Not Be Read.", "Email Is Not Valid.", "Diocese Name Is Missing.", "Parish Name Is Missing.", "CFR Answered With Status N. ...", "The Request To CFR Failed.", "The Diocese Could Not Be Synced First.", and notes such as "Address Cut To 255 Characters.". `errorCode`: a CFR code (`DIOCESE_NOT_ONBOARDED`, `MAIN_PARISH_INVALID`, `ORG_NOT_ONBOARDED`...), `VALIDATION_FAILED`, `REQUEST_FAILED` or `CFR_HTTP_ERROR`.

## POST RetryCfrSyncRow
Body: `{ entityType (one of the page's types), entityId }`. Same `resultData` (`remaining` 0, `nextCursor` null). 404 when not a row of that page. Message "CFR Sync Retry Completed.".

## Behaviour notes
- Order: Diocese page: dioceses, then diocese users. Parish page: main parishes, then missions, then parish users. A failed organisation skips its users (audited as Skipped). A parish is never skipped because of its diocese: when CFR answers `DIOCESE_NOT_ONBOARDED` the diocese is pushed first with the Diocese identity (recorded in the Diocese page's audit) and the parish is sent again once.
- Users are chosen by access flags: live, active, not locked `dbo.UserDetails` with `HasDiocesePortalAccess = 1` and a `DioceseId` (DioceseUser), or `HasParishPortalAccess = 1` and a `ParishId` (ParishUser, missions included). A user with both flags is pushed twice, with the same `externalUserId`, once per page.
- No endpoint ever returns a password or a client secret.
- Caveat: the two CFR identities may differ in id and secret but must belong to the same CFR product.
