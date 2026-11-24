import type { ApiResult } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { BadgeTone, TabItem } from '@app/components/ui'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { CFR_SYNC_KIND_ENTITY_TYPES, CFR_SYNC_LIMITS, CFR_SYNC_MESSAGES, validateCfrSyncRun } from '../validators/CfrSync.validator'
import type {
  CfrSyncConfirmCopy,
  CfrSyncEntityStatus,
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
  CfrSyncStatusKey,
  CfrSyncTabKey,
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
  syncAllLabel: string
  includeUsersLabel: string
  /** The short note under the actions. */
  infoLine: string
  /** What Sync All sends, for the confirm dialog. */
  allSentText: string
  /** The users of the page, for the confirm dialog. */
  usersText: string
}

/** The note of the Diocese page. */
export const CFR_SYNC_DIOCESE_INFO = 'Sync Dioceses Before Parishes.'

/** The note of the Parish page. */
export const CFR_SYNC_PARISH_INFO = "If A Parish's Diocese Is Not In CFR Yet, It Is Sent First Automatically."

/** The two pages (rule F-22: one route each, `/cfr-sync-diocese` is menu feature 10, `/cfr-sync-parish` feature 11). */
export const CFR_SYNC_KINDS: Readonly<Record<CfrSyncKind, CfrSyncKindConfig>> = Object.freeze({
  Diocese: {
    kind: 'Diocese',
    controller: 'CfrSyncDiocese',
    title: 'CFR Sync - Diocese',
    route: '/cfr-sync-diocese',
    entityTypes: CFR_SYNC_KIND_ENTITY_TYPES.Diocese,
    syncAllLabel: 'Sync All Dioceses',
    includeUsersLabel: 'Include Diocese Users',
    infoLine: CFR_SYNC_DIOCESE_INFO,
    allSentText: 'All Dioceses',
    usersText: 'Diocese Users',
  },
  Parish: {
    kind: 'Parish',
    controller: 'CfrSyncParish',
    title: 'CFR Sync - Parish',
    route: '/cfr-sync-parish',
    entityTypes: CFR_SYNC_KIND_ENTITY_TYPES.Parish,
    syncAllLabel: 'Sync All Parishes',
    includeUsersLabel: 'Include Parish Users',
    infoLine: CFR_SYNC_PARISH_INFO,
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

/** The choices of the status filter: the value is the key, the label what the person reads. */
export const CFR_SYNC_STATUS_OPTIONS = Object.freeze([
  { value: 'All', label: 'All' },
  { value: 'Synced', label: 'Synced' },
  { value: 'Failed', label: 'Failed' },
  { value: 'Skipped', label: 'Skipped' },
  { value: 'NotSynced', label: 'Not Synced' },
] as const)

/** The status the filter holds as a `CfrSyncStatusKey`; anything else is `All`. */
export const toCfrSyncStatusKey = (value: string | undefined): CfrSyncStatusKey =>
  CFR_SYNC_STATUS_OPTIONS.find((option) => option.value === value)?.value ?? 'All'

/** The status the API takes for a filter choice (`undefined` for every status). */
export const statusFilterOf = (key: CfrSyncStatusKey): CfrSyncStatusFilter | undefined => (key === 'All' ? undefined : key)

/** The entity type the API takes for a tab (`undefined` for the All tab). */
export const entityTypeOfTab = (key: CfrSyncTabKey): CfrSyncEntityType | undefined => (key === 'All' ? undefined : key)

/** The list query of the table state, the tab and the status filter: page, sort (the column ids are the sort keys the API whitelists), search and the two filters. */
export const toCfrSyncListQuery = (state: TableState, tab: CfrSyncTabKey, status: CfrSyncStatusKey): CfrSyncListQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, CFR_SYNC_LIMITS.pageSizeMax),
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0] ? state.sorting[0].desc : undefined,
  entityType: entityTypeOfTab(tab),
  status: statusFilterOf(status),
})

/** The tabs of the list: All and one per type of the page, each with the number of records the overview counted (the overview may not have loaded yet: the label is then the name alone). */
export const cfrSyncTabItems = (config: CfrSyncKindConfig, entities: readonly CfrSyncEntityStatus[] | undefined): TabItem<CfrSyncTabKey>[] => {
  const countOf = (type: CfrSyncEntityType) => entities?.find((entity) => entity.entityType === type)?.total
  const labelOf = (name: string, total: number | undefined) => (total === undefined ? name : `${name} (${intToText(total)})`)
  const all = entities?.reduce((sum, entity) => sum + entity.total, 0)
  return [
    { key: 'All', id: 'tabCfrSyncAll', label: labelOf('All', entities ? all : undefined) },
    ...config.entityTypes.map((type): TabItem<CfrSyncTabKey> => ({ key: type, id: `tabCfrSync${type}`, label: labelOf(cfrSyncEntityLabel(type), countOf(type)) })),
  ]
}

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

/** The note under the result table when it holds only the first rows of the run. */
export const cfrSyncRowsCutNote = (): string => `Only The First ${intToText(CFR_SYNC_LIMITS.maxResultRows)} Result Rows Are Listed. The Totals Above Count Every Row.`

/** The title of the first column of the counts that says what "succeeded" is: a preview counts the rows that would be sent. */
export const cfrSyncSucceededLabel = (dryRun: boolean): string => (dryRun ? 'Would Send' : 'Succeeded')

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
  const { scope, includeUsers } = pending.options
  const users = includeUsers ? [`${config.usersText} Are Sent Too.`, CFR_SYNC_PASSWORD_NOTICE] : [`${config.usersText} Are Not Sent.`]
  switch (scope) {
    case 'One': {
      const type = pending.entityType ?? config.kind
      const noun = cfrSyncEntityLabel(type)
      const missions = type === 'Diocese' ? [] : ['Its Missions Are Sent With It.']
      return { title: `Sync This ${noun}`, confirmLabel: 'Sync', lines: [`${pending.label ?? `This ${noun}`} Will Be Sent To CFR.`, ...missions, ...users] }
    }
    case 'FailedOnly':
      return { title: 'Retry Failed', confirmLabel: 'Retry', lines: [`Only The ${config.allSentText} That Failed Or Were Skipped Will Be Sent To CFR Again.`, ...users] }
    default:
      return { title: config.syncAllLabel, confirmLabel: 'Sync', lines: [`${config.allSentText} Will Be Sent To CFR. The Run Goes On In Batches Of ${intToText(CFR_SYNC_LIMITS.batchSize)} Rows Until Everything Is Sent.`, ...users] }
  }
}

//#endregion
