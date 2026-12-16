import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'

/** The two CFR sync pages (`CfrSyncKind` of the API): the controller decides it, it is never sent in a request. */
export type CfrSyncKind = 'Diocese' | 'Parish'

/** The kinds of record the CFR sync pushes (`CfrSyncEntityType` of the API): the Diocese page has Diocese and DioceseUser, the Parish page Parish (main), Mission and ParishUser. */
export type CfrSyncEntityType = 'Diocese' | 'Parish' | 'Mission' | 'DioceseUser' | 'ParishUser'

/** What a run pushes (`CfrSyncScope` of the API): everything of the page, one organization (with `entityId`) or only what failed. `Row` is never sent: a single row goes through the retry action. */
export type CfrSyncScope = 'All' | 'One' | 'FailedOnly'

/** The status filter the list query takes (`CfrSyncStatus` of the API as a query string). */
export type CfrSyncStatusFilter = 'Synced' | 'Failed' | 'Skipped' | 'NotSynced'

/** A choice of the status filter: every status, or one. */
export type CfrSyncStatusKey = 'All' | CfrSyncStatusFilter

/** The counts of one entity type of the overview (`GetCfrSyncStatus`). */
export interface CfrSyncEntityStatus {
  entityType: CfrSyncEntityType
  total: number
  synced: number
  failed: number
  skipped: number
  notSynced: number
  /** UTC date-time of the latest push of this type, or `null` when none was made. */
  lastProcessedDate: string | null
}

/** The overview at the top of the page (`GetCfrSyncStatus`): the types of the page, in order. */
export interface CfrSyncStatusData {
  /** The page the answer belongs to. */
  kind: CfrSyncKind
  /** False when the CFR identity of this page is not set up: a real run is refused (412), a preview still works. */
  isConfigured: boolean
  /** The most rows one batch processes (25). */
  batchSize: number
  /** UTC date-time of the latest run, or `null`. */
  lastRunDate: string | null
  entities: CfrSyncEntityStatus[]
}

/** A row of the list (`GetCfrSyncList`): the entity and the status of its latest push. */
export interface CfrSyncListItem {
  entityType: CfrSyncEntityType
  entityId: number
  parentDioceseId: number | null
  /** The row key: the id as text (a user row holds the `dbo.UserDetails.Id`; a user with both portal flags appears once on each page). */
  identifier: string
  displayName: string | null
  /** The sign-in e-mail of a user row, the contact e-mail of an organization row, or `null`. */
  email: string | null
  /** `Synced`, `Failed`, `Skipped` or `Not Synced`. */
  status: string
  lastOutcome: string | null
  lastErrorCode: string | null
  lastErrorMessage: string | null
  lastProcessedDate: string | null
}

/** The list query: the common page query and the optional filters. */
export interface CfrSyncListQuery extends PageQuery {
  entityType?: CfrSyncEntityType
  status?: CfrSyncStatusFilter
  /** True lists only dioceses, parishes and missions (the Enable page). */
  organizationsOnly?: boolean
  /** True lists only users (the Sync Users page). */
  usersOnly?: boolean
  /** The diocese, or the parish with its missions, whose rows are listed. */
  organizationId?: number
}

/** The status of a push the history can be filtered on (a never-sent entity has no history row). */
export type CfrSyncHistoryStatus = 'Synced' | 'Failed' | 'Skipped'

/** The history query (`GetCfrSyncHistory`): the common page query and the optional filters. */
export interface CfrSyncHistoryQuery extends PageQuery {
  entityType?: CfrSyncEntityType
  status?: CfrSyncHistoryStatus
  runId?: string
}

/** The entity of a history or retry call. */
export interface CfrSyncEntityRef {
  entityType: CfrSyncEntityType
  entityId: number
}

/** A row of the history of one entity (`GetCfrSyncAudit`), newest first; never a password. */
export interface CfrSyncAuditRow {
  id: number
  runId: string
  entityType: CfrSyncEntityType
  entityId: number
  parentDioceseId: number | null
  identifier: string
  displayName: string | null
  success: boolean
  outcome: string | null
  errorCode: string | null
  errorMessage: string | null
  processedDate: string
  triggeredBy: string | null
  dryRun: boolean
}

/** The body of `RunCfrSync`: one batch of at most 25 rows. The first call has no `runId` and no `cursor`; the next ones carry those of the last answer. */
export interface CfrSyncRunInput {
  scope: CfrSyncScope
  entityId?: number
  includeUsers: boolean
  /** True for the Sync Users button: only the users are sent (their organizations are not). */
  usersOnly?: boolean
  /** True for Sync Again: only the rows CFR does not hold yet (never sent, failed or skipped) are sent; rows already synced are left out. */
  pendingOnly?: boolean
  dryRun: boolean
  runId?: string
  cursor?: string
}

/** The body of `RetryCfrSyncRow`. */
export type CfrSyncRetryInput = CfrSyncEntityRef

/** What the person chose for a run: the part of the body that stays the same in every batch. */
export type CfrSyncRunOptions = Pick<CfrSyncRunInput, 'scope' | 'entityId' | 'includeUsers' | 'usersOnly' | 'pendingOnly' | 'dryRun'>

/** The result of one processed row (`rows` of a run answer). */
export interface CfrSyncRunRow {
  entityType: CfrSyncEntityType
  entityId: number
  parentDioceseId: number | null
  identifier: string
  displayName: string | null
  /** `Synced`, `Failed`, `Skipped` or `Would Send` (a preview). */
  status: string
  /** `Created`, `Updated`, `NoChange`, `Skipped` or `null`. */
  outcome: string | null
  errorCode: string | null
  /** The reason of a failed or skipped row, or the note of a sent one. */
  message: string | null
  httpStatus: number | null
}

/** The answer of one batch (`RunCfrSync`) and of a retry (`RetryCfrSyncRow`, with `remaining` 0). */
export interface CfrSyncRunResult {
  runId: string
  dryRun: boolean
  processed: number
  /** In a preview this counts the `Would Send` rows. */
  succeeded: number
  failed: number
  skipped: number
  /** Source rows still to process; the page calls again while it is above 0. */
  remaining: number
  nextCursor: string | null
  rows: CfrSyncRunRow[]
}

/** What the page shows of a run so far: the counts added up over the batches and the result rows (cut at the limit). */
export interface CfrSyncProgress {
  runId: string | null
  dryRun: boolean
  batches: number
  processed: number
  succeeded: number
  failed: number
  skipped: number
  remaining: number
  rows: CfrSyncRunRow[]
  /** True when more rows were processed than the table holds. */
  rowsCut: boolean
}

/** How a run ended: all batches done, stopped by the person after a batch, stopped because the next batch could not be found, or a batch failed. */
export type CfrSyncRunState = 'completed' | 'stopped' | 'stalled' | 'failed'

/** The end of a run: the state, the progress, the last answer (its message is the toast) and, for a failed run, the error. */
export interface CfrSyncRunOutcome {
  state: CfrSyncRunState
  progress: CfrSyncProgress
  last?: ApiResult<CfrSyncRunResult>
  error?: unknown
}

/** What the confirm dialog asks about: the run of one organization (Migrate, or Sync Again for one already migrated). */
export interface CfrSyncPending {
  options: CfrSyncRunOptions
  /** The name of the organization, for the question. */
  label: string
  entityType: CfrSyncEntityType
  /** True for Sync Again (only what is not synced yet is sent). */
  syncAgain: boolean
}

/** The texts of the confirm dialog. */
export interface CfrSyncConfirmCopy {
  title: string
  confirmLabel: string
  lines: string[]
}

/** The state of one step line of a run. */
export type CfrSyncStepState = 'pending' | 'active' | 'done' | 'failed'

/** One line of the step list of a run: the organization, then its administrators. */
export interface CfrSyncStep {
  key: 'organizations' | 'users'
  label: string
  state: CfrSyncStepState
  /** Rows of the step pushed so far. */
  synced: number
  /** Rows of the step that failed or were skipped. */
  problems: number
  /** The rows the step has in all, or `null` while that is not known yet (the users are counted once the organizations are through). */
  total: number | null
  /** 0 to 100 share of the step's rows finished, or `null` while the total is not known. */
  percent: number | null
  /** The name of the row being sent now while the step is active. */
  current: string | undefined
}

/** The head of the live modal: what the run is doing now, how it stands and how far it is overall. */
export interface CfrSyncModalHead {
  phase: string
  statusText: string
  statusTone: 'info' | 'success' | 'warning' | 'danger'
  percent: number
}
/** The figures of the live statistics: what a run has done so far, counted from its result rows (the first problems are listed, the rest only counted). */
export interface CfrSyncRunSummary {
  organizationsSynced: number
  usersSynced: number
  failed: number
  skipped: number
  /** The rows that failed or were skipped, cut at the issue limit. */
  issues: CfrSyncRunRow[]
  /** True when more rows had a problem than issues holds. */
  issuesCut: boolean
}