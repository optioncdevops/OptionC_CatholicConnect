import type { CfrSyncEntityRef, CfrSyncEntityType, CfrSyncKind, CfrSyncRunInput } from '../types/CfrSync.types'

/*
 * The rules of the CFR Sync page: a preview of the API validators (`CfrSyncQueryDTOValidator`, `CfrSyncRunDTOValidator`, `CfrSyncEntityDTOValidator`)
 * that stops a request the API would refuse. The server stays authoritative. The page has no text form; the one text field is the search of the table.
 */

/**
 * The limits of the page. Search, page size, batch and cursor come from the API (`Paging.MaxSearchLength`, `Paging.MaxPageSize`, `CfrSyncLimits.RowsPerBatch`,
 * `CfrSyncLimits.CursorMaxLength`); the result row limit and the two timeouts are choices of this page: the table of a run keeps at most `maxResultRows` rows (the counts
 * stay exact), a batch of 25 rows may take a minute per row to CFR in the worst case, and a retry of a user may take longer.
 */
export const CFR_SYNC_LIMITS = Object.freeze({
  searchMaxLength: 100,
  pageSizeMax: 100,
  batchSize: 25,
  cursorMaxLength: 21,
  maxResultRows: 5000,
  maxIssues: 100,
  runTimeoutMs: 300_000,
  retryTimeoutMs: 120_000,
} as const)

/** The shape of a cursor the API gives (`CfrSyncLimits.CursorPattern`): a stage from 1 to 5, a colon, an id, a colon and an id. */
export const CFR_SYNC_CURSOR_PATTERN = /^[1-5]:[0-9]{1,9}:[0-9]{1,9}$/

/** The texts of the rules: Title Case sentences (the same words as the API validator where it has one). */
export const CFR_SYNC_MESSAGES = Object.freeze({
  searchTooLong: 'Search Must Be At Most 100 Characters.',
  scopeInvalid: 'Scope Must Be All, One Or Failed Only.',
  entityRequired: 'An Entity Is Required For A Run Of One.',
  entityIdInvalid: 'Entity Id Must Be A Positive Whole Number.',
  entityTypeInvalid: 'Entity Type Is Not Valid.',
  cursorInvalid: 'Cursor Is Not Valid.',
  runInProgress: 'A Run Is Already In Progress.',
  runNotAdvancing: 'The Run Was Stopped Because The Next Batch Could Not Be Found.',
} as const)

const SCOPES: readonly string[] = ['All', 'One', 'FailedOnly']

/** The entity types each page may send and ask for (the API answers 400 "Entity Type Is Not Valid." for a type of the other page). */
export const CFR_SYNC_KIND_ENTITY_TYPES: Readonly<Record<CfrSyncKind, readonly CfrSyncEntityType[]>> = Object.freeze({
  Diocese: ['Diocese', 'DioceseUser'],
  Parish: ['Parish', 'Mission', 'ParishUser'],
})

/** The problem with the search text of the table (longer than the API takes), or `undefined` when it is acceptable. */
export const validateCfrSyncSearch = (text: string): string | undefined =>
  text.length > CFR_SYNC_LIMITS.searchMaxLength ? CFR_SYNC_MESSAGES.searchTooLong : undefined

/** The problem with an entity of a history or retry call (a type of the other page, an id that is not a positive whole number), or `undefined`. */
export const validateCfrSyncEntity = (kind: CfrSyncKind, entity: CfrSyncEntityRef): string | undefined => {
  if (!CFR_SYNC_KIND_ENTITY_TYPES[kind].includes(entity.entityType)) return CFR_SYNC_MESSAGES.entityTypeInvalid
  if (!Number.isSafeInteger(entity.entityId) || entity.entityId <= 0) return CFR_SYNC_MESSAGES.entityIdInvalid
  return undefined
}

/** The problem with the body of a run (the rules of `CfrSyncRunDTOValidator`), or `undefined` when the API would accept it. */
export const validateCfrSyncRun = (input: CfrSyncRunInput): string | undefined => {
  if (!SCOPES.includes(input.scope)) return CFR_SYNC_MESSAGES.scopeInvalid
  const needsEntity = input.scope === 'One'
  if (needsEntity && input.entityId === undefined) return CFR_SYNC_MESSAGES.entityRequired
  if (input.entityId !== undefined && (!Number.isSafeInteger(input.entityId) || input.entityId <= 0)) return CFR_SYNC_MESSAGES.entityIdInvalid
  if (input.cursor !== undefined && (input.cursor.length > CFR_SYNC_LIMITS.cursorMaxLength || !CFR_SYNC_CURSOR_PATTERN.test(input.cursor))) return CFR_SYNC_MESSAGES.cursorInvalid
  return undefined
}
