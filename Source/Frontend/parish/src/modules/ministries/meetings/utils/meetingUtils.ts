import type { TableState } from '@app/components/dataTable'
import { isoDatePart, toInputDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Meeting, MeetingActionItem, MeetingActionItemFormRow, MeetingBaseInput, MeetingFormValues, MeetingInput, MeetingKind, MeetingQuery, MeetingRouteState,
  MeetingTabKey, MeetingTabTarget, MeetingUpdateInput,
} from '../types/Meeting.types'

/** What a ministry kind fixes: the API controller and the page whose right applies (P44) and where the ministry is chosen. */
export interface MeetingKindConfig {
  controller: 'CouncilMeeting' | 'AssociationMeeting' | 'CommunityMeeting'
  /** The menu route of the ministry page: its right governs the meetings. */
  menuPath: string
  /** The edit route of the ministry: the Details tab (owner request 2026-12-22). */
  editPath: string
}

/** The three ministry kinds with minutes of meeting (legacy `momType` 2, 1, 4). */
export const MEETING_KINDS: Readonly<Record<MeetingKind, MeetingKindConfig>> = Object.freeze({
  council: { controller: 'CouncilMeeting', menuPath: '/councils', editPath: '/edit-council' },
  association: { controller: 'AssociationMeeting', menuPath: '/associations', editPath: '/edit-association' },
  community: { controller: 'CommunityMeeting', menuPath: '/communities', editPath: '/edit-community' },
})

const KINDS = Object.keys(MEETING_KINDS) as MeetingKind[]
const isKind = (value: unknown): value is MeetingKind => typeof value === 'string' && (KINDS as string[]).includes(value)
const positive = (value: unknown): number | undefined => (typeof value === 'number' ? toPositiveInt(String(value)) : undefined)

/** The state the meeting screens received (`{ kind, ministryId, id }`), or `undefined` when it is missing or broken. */
export const meetingStateFrom = (state: unknown): MeetingRouteState | undefined => {
  if (typeof state !== 'object' || state === null || !('kind' in state) || !isKind(state.kind)) return undefined
  const ministryId = 'ministryId' in state ? positive(state.ministryId) : undefined
  if (ministryId === undefined) return undefined
  return { kind: state.kind, ministryId, id: 'id' in state ? positive(state.id) : undefined }
}

/** The state that returns to the meetings page of the ministry. */
export const meetingListState = (state: MeetingRouteState): MeetingRouteState => ({ kind: state.kind, ministryId: state.ministryId })

/** The query of the grid from the table state and the ministry. */
export const toMeetingQuery = (ministryId: number, state: TableState): MeetingQuery => ({
  ministryId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A new form: nothing typed, no action item. */
export const emptyMeeting = (): MeetingFormValues => ({ name: '', venue: '', attendees: '', startsAt: '', endsAt: '', agenda: '', proceedings: '', remarks: '', actionItems: [] })

/** A new action item row. */
export const emptyActionItemRow = (): MeetingActionItemFormRow => ({ item: '', responsibleMinistryMemberId: '', responsibleName: '', deadline: '' })

const toActionItemRow = (item: MeetingActionItem): MeetingActionItemFormRow => ({
  item: item.item,
  responsibleMinistryMemberId: idToText(item.responsibleMinistryMemberId),
  responsibleName: item.responsibleName ?? '',
  deadline: isoDatePart(item.deadline),
})

/** Fills the edit form from the API row. */
export const toMeetingFormValues = (meeting: Meeting): MeetingFormValues => ({
  name: meeting.name,
  venue: meeting.venue ?? '',
  attendees: String(meeting.attendees),
  startsAt: toInputDateTime(meeting.startsAt),
  endsAt: toInputDateTime(meeting.endsAt),
  agenda: meeting.agenda ?? '',
  proceedings: meeting.proceedings ?? '',
  remarks: meeting.remarks ?? '',
  actionItems: meeting.actionItems.map(toActionItemRow),
})

const toBaseInput = (v: MeetingFormValues): MeetingBaseInput => ({
  name: v.name.trim(),
  venue: emptyToUndefined(v.venue),
  attendees: toNumberOrUndefined(v.attendees),
  startsAt: v.startsAt,
  endsAt: v.endsAt,
  agenda: emptyToUndefined(v.agenda),
  proceedings: emptyToUndefined(v.proceedings),
  remarks: emptyToUndefined(v.remarks),
  actionItems: v.actionItems.map((row) => ({ item: row.item.trim(), responsibleMinistryMemberId: toPositiveInt(row.responsibleMinistryMemberId) ?? 0, deadline: row.deadline })),
})

/** The JSON body of an add: the form and the ministry. */
export const toMeetingInput = (ministryId: number, v: MeetingFormValues): MeetingInput => ({ ...toBaseInput(v), ministryId })

/** The JSON body of an update: the form and the id (the ministry is the row's). */
export const toMeetingUpdateInput = (id: number, v: MeetingFormValues): MeetingUpdateInput => ({ ...toBaseInput(v), id })

/** The tabs of one council, association or community, in their order; the same strip as on its edit page (owner request 2026-12-22). */
export const MEETING_TABS: readonly { key: MeetingTabKey; id: string; label: string }[] = Object.freeze([
  { key: 'details', id: 'tabDetails', label: 'Details' },
  { key: 'meetings', id: 'tabMeetings', label: 'Meetings' },
  { key: 'activities', id: 'tabActivities', label: 'Activities' },
])

/** The route and state a tab of one ministry opens: Details its edit form, Meetings `/ministry-meetings`, Activities `/parent-activities`. */
export const meetingTabTarget = (kind: MeetingKind, ministryId: number, key: MeetingTabKey): MeetingTabTarget => {
  if (key === 'meetings') return { path: '/ministry-meetings', state: { kind, ministryId } }
  if (key === 'activities') return { path: '/parent-activities', state: { kind, parentId: ministryId } }
  return { path: MEETING_KINDS[kind].editPath, state: { id: ministryId } }
}
