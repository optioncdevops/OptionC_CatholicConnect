import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The ministries that keep minutes of meeting (`MinistryKind`); each has its own controller and the right of its own page (decision P44). */
export type MeetingKind = 'council' | 'association' | 'community'

/** What the meeting screens received in `location.state`: the ministry kind, the ministry and, on an edit or a print, the meeting. */
export interface MeetingRouteState {
  kind: MeetingKind
  ministryId: number
  id?: number
}

/** The query of the meetings grid (`GetMeetings`); the sort keys the API whitelists are `startsAt` (default, latest first) and `name`. */
export interface MeetingQuery extends PageQuery {
  ministryId: number
}

/** One row of the meetings grid (`MeetingListResult`). */
export interface MeetingRow {
  id: number
  name: string
  venue: string | null
  attendees: number
  startsAt: string
  endsAt: string
  actionItemCount: number
  attachmentCount: number
}

/** One action item of a meeting (`MeetingActionItemResult`). */
export interface MeetingActionItem {
  rowNo: number
  item: string
  responsibleMinistryMemberId: number
  responsibleName: string | null
  deadline: string
}

/** One attachment of a meeting (`MeetingAttachmentResult`); the file itself is read with `GetMeetingAttachment`. */
export interface MeetingAttachment {
  id: number
  originalFileName: string
  sizeBytes: number
}

/** The meeting of the edit form and the print page (`MeetingResult`). */
export interface Meeting extends MeetingRow {
  ministryId: number
  ministryName: string
  ministryIsActive: boolean
  agenda: string | null
  proceedings: string | null
  remarks: string | null
  actionItems: MeetingActionItem[]
  attachments: MeetingAttachment[]
}

/** An id and a name of a lookup list. */
export interface MeetingLookup {
  id: number
  name: string
}

/** The ministry and the responsible person choices of the form (`GetMeetingOptions`). */
export interface MeetingOptions {
  ministry: { name: string; establishedOn: string; isActive: boolean }
  responsible: MeetingLookup[]
}

/** One action item row of the form: the responsible person as an id text, with the name shown in the grid. */
export interface MeetingActionItemFormRow {
  item: string
  responsibleMinistryMemberId: string
  responsibleName: string
  deadline: string
}

/** The values of the form: the start and the end as `yyyy-MM-ddTHH:mm` (native date-time inputs), the attendees as text. */
export interface MeetingFormValues {
  name: string
  venue: string
  attendees: string
  startsAt: string
  endsAt: string
  agenda: string
  proceedings: string
  remarks: string
  actionItems: MeetingActionItemFormRow[]
}

/** One action item of a save (`MeetingActionItemDTO`). */
export interface MeetingActionItemInput {
  item: string
  responsibleMinistryMemberId: number
  deadline: string
}

/** The columns an add and an update both send (`MeetingBaseDTO`). */
export interface MeetingBaseInput {
  name: string
  venue?: string
  attendees?: number
  startsAt: string
  endsAt: string
  agenda?: string
  proceedings?: string
  remarks?: string
  actionItems: MeetingActionItemInput[]
}

/** The JSON body of `SaveMeeting` (`MeetingDTO`); the kind is the controller's, the parish the token's. */
export interface MeetingInput extends MeetingBaseInput {
  ministryId: number
}

/** The JSON body of `UpdateMeeting` (`MeetingUpdateDTO`); the ministry is the row's. */
export interface MeetingUpdateInput extends MeetingBaseInput {
  id: number
}

/** The tabs of one council, association or community (owner request 2026-12-22; the same strip as its edit page): Details, Meetings and Activities. */
export type MeetingTabKey = 'details' | 'meetings' | 'activities'

/** Where a tab opens: its route and the `location.state` that names the ministry (rule F-22). */
export interface MeetingTabTarget {
  path: string
  state: { id: number } | { kind: MeetingKind; ministryId: number } | { kind: MeetingKind; parentId: number }
}
