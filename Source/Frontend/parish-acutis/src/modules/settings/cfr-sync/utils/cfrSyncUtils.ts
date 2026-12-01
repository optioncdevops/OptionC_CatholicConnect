import type { ApiResult } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { CFR_SYNC_KIND_ENTITY_TYPES, CFR_SYNC_LIMITS, CFR_SYNC_MESSAGES, validateCfrSyncRun } from '../validators/CfrSync.validator'
import type {
  CfrSyncConfirmCopy,
  CfrSyncEntityType,
  CfrSyncKind,
  CfrSyncListItem,
  CfrSyncListQuery,
  CfrSyncPending,
  CfrSyncProgress,
  CfrSyncRunInput,
  CfrSyncRunOptions,
  CfrSyncRunOutcome,
  CfrSyncRunResult,
  CfrSyncStatusFilter,
} from '../types/CfrSync.types'

/** The names of the two API controllers (one per page); the kind is never sent in a request, the controller decides it. */
export type CfrSyncController = 'CfrSyncDiocese' | 'CfrSyncParish'

/** Everything that differs between the two pages: the same view takes it as one value. */
export interface CfrSyncKindConfig {
  kind: CfrSyncKind
  controller: CfrSyncController
  /** The title of the page and of every toast (rule F-11). */
  title: string
  /** The route of the page; also the route of its menu entry (`ParishAcutis.ModuleFeature`), so `useFeatureAccess` reads the right of this page. */
  route: string
  /** The entity types of the page, in the order the API lists them: the tabs, and the only types the page may send. */
  entityTypes: readonly CfrSyncEntityType[]
  /** The page-level button that enables every organization of the page in CFR (the users are not sent). */
  enableAllLabel: string
  /** The label of the organization picker of the Sync Users page. */
  organizationLabel: string
  /** The type of the organizations the picker lists (a main parish for the Parish kind: its missions are under it). */
  organizationType: CfrSyncEntityType
  /** What Sync All sends, for the confirm dialog. */
  allSentText: string
  /** The users of the page, for the confirm dialog. */
  usersText: string
}

/** The two kinds of the one CFR Sync page (rule F-22: one route, `/cfr-sync`, menu feature 10; the page switches between them). */
export const CFR_SYNC_KINDS: Readonly<Record<CfrSyncKind, CfrSyncKindConfig>> = Object.freeze({
  Diocese: {
    kind: 'Diocese',
    controller: 'CfrSyncDiocese',
    title: 'CFR Sync',
    route: '/cfr-sync',
    entityTypes: CFR_SYNC_KIND_ENTITY_TYPES.Diocese,
    enableAllLabel: 'Enable All Dioceses',
    organizationLabel: 'Diocese',
    organizationType: 'Diocese',
    allSentText: 'All Dioceses',
    usersText: 'Diocese Users',
  },
  Parish: {
    kind: 'Parish',
    controller: 'CfrSyncParish',
    title: 'CFR Sync',
    route: '/cfr-sync',
    entityTypes: CFR_SYNC_KIND_ENTITY_TYPES.Parish,
    enableAllLabel: 'Enable All Parishes',
    organizationLabel: 'Parish',
    organizationType: 'Parish',
    allSentText: 'All Parishes And Missions',
    usersText: 'Parish Users',
  },
})

/** The Title Case label of an entity type ("Diocese User", "Parish User"). */
export const cfrSyncEntityLabel = (type: CfrSyncEntityType): string => {
  switch (type) {
    case 'DioceseUser': return 'Diocese User'
    case 'ParishUser': return 'Parish User'
    default: return type
  }
}

/** True for a user row (it is sent with the password of the user). */
export const isCfrSyncUserType = (type: CfrSyncEntityType): boolean => type === 'DioceseUser' || type === 'ParishUser'

/** The status of a row of the list or the filter choice that means every status. */
export const CFR_SYNC_ALL_STATUSES = 'All'

/** What a list shows: the organizations (the Enable page, whose statuses read Enabled / Not Enabled) or the users of one organization (the Sync Users page). */
export type CfrSyncGroup = 'organizations' | 'users'

/** The status text of a row: an organization is Enabled or Not Enabled, every other status and every user keeps the API's word. */
export const cfrSyncStatusText = (status: string, group: CfrSyncGroup): string => {
  if (group === 'users') return status
  switch (status) {
    case 'Synced': return 'Enabled'
    case 'Not Synced': return 'Not Enabled'
    default: return status
  }
}

/** The options of the Status select: every status first, then the four statuses the API filters on (an organization reads Enabled / Not Enabled). */
export const cfrSyncStatusOptions = (group: CfrSyncGroup): { value: string; label: string }[] => [
  { value: CFR_SYNC_ALL_STATUSES, label: 'All Statuses' },
  { value: 'Synced', label: cfrSyncStatusText('Synced', group) },
  { value: 'Failed', label: 'Failed' },
  { value: 'Skipped', label: 'Skipped' },
  { value: 'NotSynced', label: cfrSyncStatusText('Not Synced', group) },
]

/** The status the API takes for a filter choice (`undefined` for every status). */
export const statusFilterOf = (key: string | undefined): CfrSyncStatusFilter | undefined =>
  key === 'Synced' || key === 'Failed' || key === 'Skipped' || key === 'NotSynced' ? key : undefined

/**
 * The text of the button of a row: for a diocese, parish or mission it enables the organization alone (Enable for one never sent, Retry for one that failed or was skipped, Re-enable for one already in CFR);
 * for a user it is Sync, Retry or Re-sync. Every row can always be sent again.
 */
export const cfrSyncRowActionLabel = (status: string, type: CfrSyncEntityType): string => {
  const organization = isCfrSyncOrganizationType(type)
  switch (status) {
    case 'Synced': return organization ? 'Re-enable' : 'Re-sync'
    case 'Failed':
    case 'Skipped': return 'Retry'
    default: return organization ? 'Enable' : 'Sync'
  }
}

/** True for a diocese, parish or mission row: Enable sends it alone (a run of that one organization, its missions included); a user row is sent alone. */
export const isCfrSyncOrganizationType = (type: CfrSyncEntityType): boolean => type === 'Diocese' || type === 'Parish' || type === 'Mission'

/** The list query of the table state, the status filter and the scope of the page (organizations only, users only, one organization): page, sort (the column ids are the sort keys the API whitelists), search and the status. */
export const toCfrSyncListQuery = (state: TableState, status: string | undefined, scope: Pick<CfrSyncListQuery, 'organizationsOnly' | 'usersOnly' | 'organizationId'>): CfrSyncListQuery => ({
  ...scope,
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, CFR_SYNC_LIMITS.pageSizeMax),
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0] ? state.sorting[0].desc : undefined,
  status: statusFilterOf(status),
})

/** The badge colour of a status of the list or of a run row. */
export const cfrSyncStatusTone = (status: string): BadgeTone => {
  switch (status) {
    case 'Synced': return 'success'
    case 'Failed': return 'danger'
    case 'Skipped': return 'warning'
    case 'Would Send': return 'info'
    default: return 'neutral'
  }
}

/** The name of a row: its display name, else its identifier (a row of the list always has an identifier). */
export const cfrSyncRowName = (row: Pick<CfrSyncListItem, 'displayName' | 'identifier'>): string => row.displayName?.trim() || row.identifier

/** The error of a row as one text (the code and the message), or `-` when it has none. */
export const cfrSyncErrorText = (code: string | null | undefined, message: string | null | undefined): string => joinFilled([code, message], ': ') || '-'

//#region Run loop

/** The progress of a run before its first answer. */
export const emptyCfrSyncProgress = (dryRun: boolean): CfrSyncProgress => ({
  runId: null, dryRun, batches: 0, processed: 0, succeeded: 0, failed: 0, skipped: 0, remaining: 0, rows: [], rowsCut: false,
})

/** The progress after one more batch: the counts are added up, `remaining` and the run id are those of the batch, the rows are kept up to the limit. */
export const addBatchToProgress = (progress: CfrSyncProgress, batch: CfrSyncRunResult): CfrSyncProgress => {
  const room = Math.max(0, CFR_SYNC_LIMITS.maxResultRows - progress.rows.length)
  const kept = batch.rows.slice(0, room)
  return {
    runId: batch.runId,
    dryRun: batch.dryRun,
    batches: progress.batches + 1,
    processed: progress.processed + batch.processed,
    succeeded: progress.succeeded + batch.succeeded,
    failed: progress.failed + batch.failed,
    skipped: progress.skipped + batch.skipped,
    remaining: batch.remaining,
    rows: [...progress.rows, ...kept],
    rowsCut: progress.rowsCut || kept.length < batch.rows.length,
  }
}

/** The body of the first call of a run: the options, no run id and no cursor. */
export const firstRunInput = (options: CfrSyncRunOptions): CfrSyncRunInput => ({
  scope: options.scope,
  entityId: options.entityId,
  includeUsers: options.includeUsers,
  usersOnly: options.usersOnly,
  dryRun: options.dryRun,
})

/** The body of the next call: the same options plus the run id and the cursor of the answer; `undefined` when the answer says nothing remains or gives no cursor to continue from. */
export const nextRunInput = (options: CfrSyncRunOptions, batch: CfrSyncRunResult): CfrSyncRunInput | undefined =>
  batch.remaining > 0 && batch.nextCursor ? { ...firstRunInput(options), runId: batch.runId, cursor: batch.nextCursor } : undefined

/** What the loop needs from the page: the call of one batch, the live progress and whether the person asked to stop. */
export interface CfrSyncLoopHooks {
  send: (input: CfrSyncRunInput) => Promise<ApiResult<CfrSyncRunResult>>
  onProgress: (progress: CfrSyncProgress) => void
  shouldStop: () => boolean
}

/**
 * Runs batches until nothing remains: the first call has no run id and no cursor, every next call carries those of the last answer. It stops after the current batch when the
 * person asks (`stopped`), and when an answer still has rows to do but gives no new cursor (`stalled`: it would call the same batch again for ever). A refused call
 * ends it with `failed` and the progress made so far. The same pure function runs in every environment; only the hooks touch the page.
 */
export async function runCfrSyncLoop(options: CfrSyncRunOptions, hooks: CfrSyncLoopHooks): Promise<CfrSyncRunOutcome> {
  let progress = emptyCfrSyncProgress(options.dryRun)
  let input: CfrSyncRunInput | undefined = firstRunInput(options)
  let last: ApiResult<CfrSyncRunResult> | undefined
  while (input) {
    const problem = validateCfrSyncRun(input)
    if (problem) return { state: 'failed', progress, last, error: new Error(problem) }
    try {
      last = await hooks.send(input)
    } catch (error) {
      return { state: 'failed', progress, last, error }
    }
    progress = addBatchToProgress(progress, last.data)
    hooks.onProgress(progress)
    if (last.data.remaining <= 0) return { state: 'completed', progress, last }
    const next = nextRunInput(options, last.data)
    if (!next || next.cursor === input.cursor) return { state: 'stalled', progress, last, error: new Error(CFR_SYNC_MESSAGES.runNotAdvancing) }
    if (hooks.shouldStop()) return { state: 'stopped', progress, last }
    input = next
  }
  return { state: 'completed', progress, last }
}

//#endregion

//#region Display

/** The label above the progress bar: how many rows are processed of how many there are (the processed ones and those still to do). */
export const cfrSyncProgressLabel = (progress: CfrSyncProgress): string =>
  `Processed ${intToText(progress.processed)} Of ${intToText(progress.processed + progress.remaining)}`

/** The most the bar counts to: the rows processed and those still to do (at least 1, so an empty run does not divide by zero). */
export const cfrSyncProgressMax = (progress: CfrSyncProgress): number => Math.max(1, progress.processed + progress.remaining)

/** The sentence the confirm dialog shows whenever users are sent: their passwords go to CFR (owner decision 2026-11-23). */
export const CFR_SYNC_PASSWORD_NOTICE = 'User Passwords Are Sent To CFR.'

/** The texts of the confirm dialog for the page's kind: what the action sends, and (when users go along) that their passwords are sent. */
export const cfrSyncConfirmCopy = (config: CfrSyncKindConfig, pending: CfrSyncPending): CfrSyncConfirmCopy => {
  if (pending.kind === 'row') {
    return {
      title: 'Sync Row',
      confirmLabel: 'Sync',
      lines: [
        `${pending.label} Will Be Sent To CFR Now. A Preview Does Not Apply To A Single Row.`,
        ...(isCfrSyncUserType(pending.entity.entityType) ? [CFR_SYNC_PASSWORD_NOTICE] : []),
      ],
    }
  }
  const { scope, includeUsers, usersOnly } = pending.options
  const users = usersOnly
    ? [`Only ${config.usersText} Are Sent: Their Organizations Are Not. A User Whose Organization Failed In Its Last Push Is Skipped.`, CFR_SYNC_PASSWORD_NOTICE]
    : includeUsers ? [`${config.usersText} Are Sent Too.`, CFR_SYNC_PASSWORD_NOTICE] : [`${config.usersText} Are Not Sent.`]
  switch (scope) {
    case 'One': {
      const type = pending.entityType ?? config.kind
      const noun = cfrSyncEntityLabel(type)
      const missions = type === 'Diocese' || usersOnly ? [] : ['Its Missions Are Sent With It.']
      const title = usersOnly ? `Sync Users Of This ${noun}` : includeUsers ? `Sync This ${noun}` : `Enable This ${noun}`
      const sent = usersOnly ? `All Users Of ${pending.label ?? `This ${noun}`}${type === 'Diocese' ? '' : ' And Its Missions'} Will Be Sent To CFR.` : `${pending.label ?? `This ${noun}`} Will Be Sent To CFR.`
      return { title, confirmLabel: usersOnly ? 'Sync Users' : includeUsers ? 'Sync' : 'Enable', lines: [sent, ...missions, ...users] }
    }
    case 'FailedOnly':
      return { title: 'Retry Failed', confirmLabel: 'Retry', lines: [`Only The ${config.allSentText} That Failed Or Were Skipped Will Be Sent To CFR Again.`, ...users] }
    default: {
      const batches = `The Run Goes On In Batches Of ${intToText(CFR_SYNC_LIMITS.batchSize)} Rows Until Everything Is Sent.`
      return { title: config.enableAllLabel, confirmLabel: 'Enable', lines: [`${config.allSentText} Will Be Sent To CFR. ${batches}`, ...users] }
    }
  }
}

//#endregion
