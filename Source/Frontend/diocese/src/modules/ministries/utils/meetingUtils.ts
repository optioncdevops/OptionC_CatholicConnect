import { isoDatePart, isoTimePart, joinDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Meeting, MeetingFormValues, MeetingInput, MeetingActionItemRow, MeetingPersonOption } from '../types/Meeting.types'
import { activityStateFromLocation, type ActivityLocationState } from './activityUtils'

/** The page title and toast title of the minutes of meeting screens. */
export const MEETING_TITLE = 'Minutes Of Meeting'

/** The routes of the meeting screens (rule F-22): the identity travels in `location.state` (`ActivityLocationState`: the ministry, its id and the meeting id); `view` is the read-only detail with the print button. */
export const MEETING_PATHS = Object.freeze({ add: '/add-meeting', edit: '/edit-meeting', view: '/view-meeting' } as const)

/** The state of a meeting screen from `location.state`: the same shape as an activity screen's, and the owner must be a ministry body (a program has no minutes). */
export const meetingStateFromLocation = (state: unknown): ActivityLocationState | undefined => {
  const parsed = activityStateFromLocation(state)
  return parsed?.owner.meetingController ? parsed : undefined
}

/** A new meeting form: starting and ending today, every number empty, no action items. */
export const emptyMeeting = (): MeetingFormValues => ({
  name: '', venue: '', attendees: undefined, startDate: todayIsoDate(), startTime: '', endDate: todayIsoDate(), endTime: '', agenda: '', proceedings: '', remarks: '', actionItems: [],
})

/** The key of an action item row from the API: its row number, so it stays the same across saves. */
const storedKey = (rowNo: number): string => `i${String(rowNo)}`

/** The key of the next new action item row: rows from the API keep `i{rowNo}`, new rows are numbered `n1`, `n2`, ... after the highest new one. */
export const nextActionItemKey = (rows: readonly { key: string }[]): string =>
  `n${String(rows.reduce((highest, row) => (row.key.startsWith('n') ? Math.max(highest, toPositiveInt(row.key.slice(1)) ?? 0) : highest), 0) + 1)}`

/** Fills the edit form from the API record: the dates and the times come apart, the ids become the text of the selects, a missing text an empty field. */
export const toMeetingFormValues = (meeting: Meeting): MeetingFormValues => ({
  name: meeting.name,
  venue: meeting.venue ?? '',
  attendees: meeting.attendees,
  startDate: isoDatePart(meeting.startsAt),
  startTime: isoTimePart(meeting.startsAt),
  endDate: isoDatePart(meeting.endsAt),
  endTime: isoTimePart(meeting.endsAt),
  agenda: meeting.agenda ?? '',
  proceedings: meeting.proceedings ?? '',
  remarks: meeting.remarks ?? '',
  actionItems: meeting.actionItems.map((row): MeetingActionItemRow => ({
    key: storedKey(row.rowNo),
    item: row.item,
    responsibleUserId: idToText(row.responsibleUserId),
    responsibleName: row.responsibleName,
    deadline: isoDatePart(row.deadline),
  })),
})

/** The body of an add or update call: the dates and the times join into date-times, an empty text becomes `null`, and the full item list is sent (it replaces the stored one). */
export const toMeetingInput = (values: MeetingFormValues): MeetingInput => ({
  name: values.name.trim(),
  venue: emptyToUndefined(values.venue) ?? null,
  attendees: values.attendees ?? 0,
  startsAt: joinDateTime(values.startDate, values.startTime),
  endsAt: joinDateTime(values.endDate, values.endTime),
  agenda: emptyToUndefined(values.agenda) ?? null,
  proceedings: emptyToUndefined(values.proceedings) ?? null,
  remarks: emptyToUndefined(values.remarks) ?? null,
  actionItems: values.actionItems.map((row) => ({ item: row.item.trim(), responsibleUserId: toPositiveInt(row.responsibleUserId) ?? 0, deadline: row.deadline })),
})

/** The members of the responsible-person select as options; the person already chosen stays in the list even when the typed search no longer finds them. */
export const toResponsibleOptions = (people: readonly MeetingPersonOption[], chosen?: { userId: string; name: string }) => {
  const options = people.map((person) => ({ value: idToText(person.id), label: person.name }))
  return chosen && chosen.userId !== '' && !options.some((option) => option.value === chosen.userId) ? [{ value: chosen.userId, label: chosen.name }, ...options] : options
}
