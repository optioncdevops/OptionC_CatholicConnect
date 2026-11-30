import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The current Bishop's Message of the diocese (`BishopMessageResult`): rich text, empty when none has been saved yet, with the current version. */
export interface BishopMessage {
  message: string
  /** The number of the current version (0 when the message has no history yet). */
  versionNo: number
  /** The UTC time the current version was saved (no `Z`), or null. */
  updatedOn: string | null
  updatedByName: string | null
  /** The IANA time zone of the diocese (`America/Chicago`), or null when none is configured: dates are then shown in the browser time zone. */
  timeZoneId: string | null
}

/** What the Bishop's Message form sends (`BishopMessageDTO`): the text and the version the person saw (a newer one is a conflict). */
export interface BishopMessageInput {
  message: string
  /** The version the person saw; 0 when no message exists yet. Always sent: the API refuses a save without it and answers 409 when a newer version exists. */
  expectedVersionNo: number
}

/** The values of the Bishop's Message form. */
export interface BishopMessageFormValues {
  message: string
}

/** One row of the Message History (`BishopMessageVersionRowResult`). `changeType` is 1 Created, 2 Updated, 3 Restored. */
export interface BishopMessageVersionRow {
  versionNo: number
  updatedOn: string
  updatedByName: string
  changeType: number
  restoredFromVersionNo: number | null
  changeSummary: string | null
  isCurrent: boolean
}

/** One saved version with its text (`BishopMessageVersionResult`). */
export interface BishopMessageVersion extends BishopMessageVersionRow {
  message: string
  previousVersionNo: number | null
}

/** The query of the Message History (`BishopMessageHistoryQueryDTO`): paging and search plus the dates (`yyyy-MM-dd`) and the person who saved. */
export interface BishopMessageHistoryQuery extends PageQuery {
  dateFrom?: string
  dateTo?: string
  /** The browser time zone, sent only while the diocese has none configured (the API ignores it otherwise). */
  timeZoneId?: string
  updatedByName?: string
}

/** What a restore sends (`BishopMessageRestoreDTO`). */
export interface BishopMessageRestoreInput {
  versionNo: number
  expectedVersionNo?: number
}

/** A piece of a comparison: text and how it differs. */
export interface BishopMessageDiffSegment {
  text: string
  kind: 'same' | 'added' | 'removed'
}

/** One paragraph row of a comparison. A changed paragraph carries its word-level pieces. */
export interface BishopMessageDiffRow {
  kind: 'same' | 'added' | 'removed' | 'changed'
  segments: BishopMessageDiffSegment[]
}

/** The compact summary of a comparison, counted from the real difference. */
export interface BishopMessageDiffSummary {
  paragraphsUpdated: number
  paragraphsAdded: number
  paragraphsRemoved: number
  wordsAdded: number
  wordsRemoved: number
  /** True when no word changed but the saved markup differs (bold, a list, a link). */
  formattingOnly: boolean
}

/** The result of comparing two versions. */
export interface BishopMessageDiff {
  rows: BishopMessageDiffRow[]
  /** True when the change was too large for a word-level comparison and some paragraphs are shown as replaced. */
  approximate: boolean
  summary: BishopMessageDiffSummary
}
