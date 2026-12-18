import type { ApiResult } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { BadgeTone, ProgressStepItem } from '@app/components/ui'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { CFR_SYNC_KIND_ENTITY_TYPES, CFR_SYNC_LIMITS, CFR_SYNC_MESSAGES, validateCfrSyncRun } from '../validators/CfrSync.validator'
import type {
  CfrSyncAuditRow,
  CfrSyncConfirmCopy,
  CfrSyncEntityType,
  CfrSyncHistoryQuery,
  CfrSyncHistoryStatus,
  CfrSyncKind,
  CfrSyncListItem,
  CfrSyncListQuery,
  CfrSyncPending,
  CfrSyncProgress,
  CfrSyncRunInput,
  CfrSyncRunOptions,
  CfrSyncRunOutcome,
  CfrSyncRunResult,
  CfrSyncRunState,
  CfrSyncRunSummary,
  CfrSyncModalHead,
  CfrSyncStatusFilter,
  CfrSyncStep,
  CfrSyncStepState,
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
  /** The entity types of the page, in the order the API lists them: the types of the history filter, and the only types the page may ask for. */
  entityTypes: readonly CfrSyncEntityType[]
  /** The label of the organization of the page ("Diocese", "Parish"). */
  organizationLabel: string
  /** The type of the organizations the Migrate buttons start (a main parish for the Parish kind: its missions go along). */
  organizationType: CfrSyncEntityType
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
    organizationLabel: 'Diocese',
    organizationType: 'Diocese',
    usersText: 'Diocese Users',
  },
  Parish: {
    kind: 'Parish',
    controller: 'CfrSyncParish',
    title: 'CFR Sync',
    route: '/cfr-sync',
    entityTypes: CFR_SYNC_KIND_ENTITY_TYPES.Parish,
    organizationLabel: 'Parish',
    organizationType: 'Parish',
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

/** The status of a row of the list or the filter choice that means every status. */
export const CFR_SYNC_ALL_STATUSES = 'All'

/** The entity type choice of the history filter that means every type. */
export const CFR_SYNC_ALL_TYPES = 'All'

/** True for a diocese, parish or mission row (the organizations; the other rows are users). */
export const isCfrSyncOrganizationType = (type: CfrSyncEntityType): boolean => type === 'Diocese' || type === 'Parish' || type === 'Mission'

/** The status text of an organization row of the Enable page: Migrated or Not Migrated, every other status keeps the API's word. */
export const cfrSyncStatusText = (status: string): string => {
  switch (status) {
    case 'Synced': return 'Migrated'
    case 'Not Synced': return 'Not Migrated'
    default: return status
  }
}

/** The options of the Status select of the Enable page: every status first, then the four statuses the API filters on (an organization reads Migrated / Not Migrated). */
export const cfrSyncStatusOptions = (): { value: string; label: string }[] => [
  { value: CFR_SYNC_ALL_STATUSES, label: 'All Statuses' },
  { value: 'Synced', label: cfrSyncStatusText('Synced') },
  { value: 'Failed', label: 'Failed' },
  { value: 'Skipped', label: 'Skipped' },
  { value: 'NotSynced', label: cfrSyncStatusText('Not Synced') },
]

/** The status the API takes for a filter choice of the Enable page (`undefined` for every status). */
export const statusFilterOf = (key: string | undefined): CfrSyncStatusFilter | undefined =>
  key === 'Synced' || key === 'Failed' || key === 'Skipped' || key === 'NotSynced' ? key : undefined

/** The text of the button of an organization row: Sync Again for one already migrated (only what is not synced yet is sent), Migrate for every other status (sent whole, with all its users). */
export const cfrSyncRowActionLabel = (status: string): string => (status === 'Synced' ? 'Sync Again' : 'Migrate')

/** The list query of the Enable page from the table state and the status choice: organizations only; the column ids are the sort keys the API whitelists. */
export const toCfrSyncListQuery = (state: TableState, status: string | undefined): CfrSyncListQuery => ({
  organizationsOnly: true,
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, CFR_SYNC_LIMITS.pageSizeMax),
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0] ? state.sorting[0].desc : undefined,
  status: statusFilterOf(status),
})

/** The badge colour of a status of the list, of a history row or of a run row. */
export const cfrSyncStatusTone = (status: string): BadgeTone => {
  switch (status) {
    case 'Synced':
    case 'Success': return 'success'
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

//#region History

/** The options of the Status select of the history: every status first, then the three statuses a push can have (a push the API accepted reads Success). */
export const cfrSyncHistoryStatusOptions = (): { value: string; label: string }[] => [
  { value: CFR_SYNC_ALL_STATUSES, label: 'All Statuses' },
  { value: 'Synced', label: 'Success' },
  { value: 'Failed', label: 'Failed' },
  { value: 'Skipped', label: 'Skipped' },
]

/** The options of the Type select of the history: every type first, then the types of the page. */
export const cfrSyncHistoryTypeOptions = (config: CfrSyncKindConfig): { value: string; label: string }[] => [
  { value: CFR_SYNC_ALL_TYPES, label: 'All Types' },
  ...config.entityTypes.map((type) => ({ value: type, label: cfrSyncEntityLabel(type) })),
]

/** The type a choice of the history Type select stands for (`undefined` for every type or a type that is not the page's). */
export const historyTypeOf = (config: CfrSyncKindConfig, key: string | undefined): CfrSyncEntityType | undefined =>
  config.entityTypes.find((type) => type === key)

/** The status a choice of the history Status select stands for (`undefined` for every status). */
export const historyStatusOf = (key: string | undefined): CfrSyncHistoryStatus | undefined =>
  key === 'Synced' || key === 'Failed' || key === 'Skipped' ? key : undefined

/** The word shown for a history row: Success for a push CFR accepted, Skipped for a row that was not sent on purpose, Failed for the rest. */
export const cfrSyncHistoryStatusText = (row: Pick<CfrSyncAuditRow, 'success' | 'outcome'>): string => {
  if (row.success) return 'Success'
  return row.outcome === 'Skipped' ? 'Skipped' : 'Failed'
}

/** The history query from the table state and the two filters: the column ids are the sort keys the API whitelists. */
export const toCfrSyncHistoryQuery = (state: TableState, entityType: CfrSyncEntityType | undefined, status: CfrSyncHistoryStatus | undefined): CfrSyncHistoryQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, CFR_SYNC_LIMITS.pageSizeMax),
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0] ? state.sorting[0].desc : undefined,
  entityType,
  status,
})

//#endregion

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
  pendingOnly: options.pendingOnly,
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

/** The live figures of a run, counted from its result rows: organizations and users synced, rows failed and skipped, and the first problems with their reasons. */
export const summarizeCfrSyncRun = (progress: CfrSyncProgress): CfrSyncRunSummary => {
  let organizationsSynced = 0
  let usersSynced = 0
  let failed = 0
  let skipped = 0
  const issues: CfrSyncRunSummary['issues'] = []
  let problems = 0
  for (const row of progress.rows) {
    if (row.status === 'Synced') {
      if (isCfrSyncOrganizationType(row.entityType)) organizationsSynced += 1
      else usersSynced += 1
      continue
    }
    if (row.status === 'Failed') failed += 1
    else if (row.status === 'Skipped') skipped += 1
    else continue
    problems += 1
    if (issues.length < CFR_SYNC_LIMITS.maxIssues) issues.push(row)
  }
  return { organizationsSynced, usersSynced, failed, skipped, issues, issuesCut: problems > issues.length }
}

/**
 * The step lines of a run in the order the server works through them (the organization, then its administrators), like the legacy live modal: a step is waiting until the one before it is through, active while
 * rows come back, done after, and failed when it ended with rows that failed or were skipped. The organizations come first in every batch, so the number of users is known once the first user row is back
 * (everything that is still to do is then a user); the row being sent now is the last row back.
 */
export const buildCfrSyncSteps = (progress: CfrSyncProgress, isRunning: boolean): [CfrSyncStep, CfrSyncStep] => {
  const counts = { organizations: { synced: 0, problems: 0 }, users: { synced: 0, problems: 0 } }
  for (const row of progress.rows) {
    const step = isCfrSyncOrganizationType(row.entityType) ? counts.organizations : counts.users
    if (row.status === 'Synced') step.synced += 1
    else if (row.status === 'Failed' || row.status === 'Skipped') step.problems += 1
  }
  const organizationsSeen = counts.organizations.synced + counts.organizations.problems
  const usersSeen = counts.users.synced + counts.users.problems
  const last = progress.rows.length > 0 ? progress.rows[progress.rows.length - 1] : undefined
  const lastName = last ? (last.displayName?.trim() || last.identifier) : undefined
  const organizationsThrough = usersSeen > 0 || !isRunning || (progress.batches > 0 && progress.remaining === 0)
  const stepOf = (key: CfrSyncStep['key'], label: string, total: number | null, through: boolean, started: boolean): CfrSyncStep => {
    const step = counts[key]
    const finishedRows = step.synced + step.problems
    let state: CfrSyncStepState = 'pending'
    if (started) state = !isRunning || through ? (step.problems > 0 ? 'failed' : 'done') : 'active'
    const percent = total === null ? null : total === 0 ? (state === 'pending' ? null : 100) : Math.min(100, Math.round((finishedRows / total) * 100))
    return { key, label, state, synced: step.synced, problems: step.problems, total, percent: state === 'done' && percent !== null ? 100 : percent, current: state === 'active' ? lastName : undefined }
  }
  const usersTotal = organizationsThrough ? Math.max(usersSeen, progress.processed + progress.remaining - organizationsSeen) : null
  const usersRunDone = !isRunning || progress.remaining === 0
  return [
    stepOf('organizations', 'Organization Registered', organizationsThrough ? organizationsSeen : null, organizationsThrough, true),
    stepOf('users', 'Administrators Synced', usersTotal, usersRunDone, organizationsThrough),
  ]
}

/** The words of the state of a step line. */
const STEP_STATE_TEXT: Record<CfrSyncStepState, string> = { pending: 'Waiting', active: 'In Progress', done: 'Completed', failed: 'Failed' }

/**
 * The lines of the live modal, the five of the reference window that exist here: Organization Enabled, Loading Data, Organization Registered and Administrators Synced (every user sent is the administrator of
 * its organization, so the reference "Users Synced" line has no rows here and is left out). Enabling an organization is its first push, so that line follows the organization row; Loading Data is done
 * once the first batch has come back. A line that ends with rows that failed or were skipped is shown as failed with the number.
 */
export const buildCfrSyncStepItems = (progress: CfrSyncProgress, isRunning: boolean): ProgressStepItem[] => {
  const [organizations, users] = buildCfrSyncSteps(progress, isRunning)
  const loaded = progress.batches > 0 || !isRunning
  const enabledState: CfrSyncStepState = !loaded ? 'active' : organizations.problems > 0 && organizations.synced === 0 ? 'failed' : 'done'
  const asItem = (step: CfrSyncStep, count: string | undefined): ProgressStepItem => ({
    key: step.key === 'organizations' ? 'Organizations' : 'Users',
    label: step.label,
    state: step.state,
    count,
    stateText: STEP_STATE_TEXT[step.state],
    percent: step.state === 'pending' ? undefined : step.percent,
    detail: step.current ? `Now syncing - ${step.current}` : undefined,
    problem: step.problems > 0 ? `${intToText(step.problems)} Failed Or Skipped` : undefined,
  })
  const countOf = (step: CfrSyncStep): string | undefined => (step.state === 'pending' ? undefined : step.total === null ? intToText(step.synced) : `${intToText(step.synced + step.problems)} / ${intToText(step.total)}`)
  return [
    { key: 'Enabled', label: 'Organization Enabled', state: enabledState, count: enabledState === 'done' ? '1' : undefined, stateText: STEP_STATE_TEXT[enabledState] },
    { key: 'Loading', label: 'Loading Data', state: loaded ? 'done' : 'active', stateText: STEP_STATE_TEXT[loaded ? 'done' : 'active'] },
    asItem(organizations, countOf(organizations)),
    asItem(users, countOf(users)),
  ]
}
/** The head of the live modal for a run: the phase text, the status badge and the overall percent (rows finished of rows in all). */
export const buildCfrSyncModalHead = (progress: CfrSyncProgress, isRunning: boolean, finished: CfrSyncRunState | undefined): CfrSyncModalHead => {
  const usersStarted = progress.rows.some((row) => !isCfrSyncOrganizationType(row.entityType))
  const total = progress.processed + progress.remaining
  const percent = finished === 'completed' ? 100 : total === 0 ? 0 : Math.min(100, Math.round((progress.processed / total) * 100))
  if (isRunning) {
    return { phase: progress.batches === 0 ? 'Starting The Sync' : usersStarted ? 'Syncing Administrators' : 'Registering The Organization In CFR', statusText: 'Running', statusTone: 'info', percent }
  }
  switch (finished) {
    case 'completed': return { phase: 'Sync Finished', statusText: 'Completed', statusTone: 'success', percent }
    case 'stopped': return { phase: 'Sync Stopped', statusText: 'Stopped', statusTone: 'warning', percent }
    default: return { phase: 'Sync Did Not Finish', statusText: 'Failed', statusTone: 'danger', percent }
  }
}
/** The sentence the confirm dialog shows whenever users are sent: their passwords go to CFR (owner decision 2026-11-23). */
export const CFR_SYNC_PASSWORD_NOTICE = 'User Passwords Are Sent To CFR.'

/** The texts of the confirm dialog: what Migrate or Sync Again sends, and that the user passwords go along. */
export const cfrSyncConfirmCopy = (config: CfrSyncKindConfig, pending: CfrSyncPending): CfrSyncConfirmCopy => {
  const noun = cfrSyncEntityLabel(pending.entityType)
  const missions = pending.entityType === 'Diocese' ? [] : ['Its Missions And Their Users Are Sent With It.']
  if (pending.syncAgain) {
    return {
      title: 'Sync Again',
      confirmLabel: 'Sync Again',
      lines: [`${pending.label} Is Checked In CFR And Only What Is Not Synced Yet Is Sent: ${config.usersText} That Failed Or Were Never Sent. Rows Already Synced Are Skipped.`, ...missions, CFR_SYNC_PASSWORD_NOTICE],
    }
  }
  return {
    title: `Migrate This ${noun}`,
    confirmLabel: 'Migrate',
    lines: [`${pending.label} Will Be Enabled In CFR And Sent Together With All Of Its Users.`, ...missions, CFR_SYNC_PASSWORD_NOTICE],
  }
}

//#endregion
