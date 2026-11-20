import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import { CHECK_IN_STATUS } from '../validators/CheckIn.validator'
import type { CheckInAttendee, CheckInEventPick, CheckInEventPickQuery, CheckInQuery } from '../types/CheckIn.types'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const CHECK_IN_PICK_PAGE_SIZE = 25

/** The options of the Check-In Status filter, in the order shown. */
export const CHECK_IN_STATUS_OPTIONS: readonly Option[] = [
  { value: CHECK_IN_STATUS.all, label: 'All' },
  { value: CHECK_IN_STATUS.checkedIn, label: 'Checked In' },
  { value: CHECK_IN_STATUS.notCheckedIn, label: 'Not Checked In' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The `checkedIn` value of the API for the status select: `true`, `false`, or `undefined` for All. */
export const checkedInOfStatus = (status: string): boolean | undefined => {
  if (status === CHECK_IN_STATUS.checkedIn) return true
  if (status === CHECK_IN_STATUS.notCheckedIn) return false
  return undefined
}

/** The query of the check-in list from the event, the status and the table state (sort keys `name`, `ticket`, `email`, `checkedInAt`). */
export const toCheckInQuery = (eventId: number | undefined, status: string, state: TableState): CheckInQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  checkedIn: checkedInOfStatus(status),
})

/** The query of the event picker: every event (tab 0) or the ongoing ones (tab 1), searched by the start of the typed name, the first page, by name. */
export const toCheckInEventPickQuery = (search: string, tab: CheckInEventPickQuery['tab'] = 0): CheckInEventPickQuery => ({
  tab,
  pageNumber: 1,
  pageSize: CHECK_IN_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toCheckInEventOptions = (items: readonly CheckInEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The full name of an attendee as the grid shows it (`Jones, Mary`). */
export const attendeeNameText = (row: CheckInAttendee): string => joinFilled([row.lastName, row.firstName])

/** The check-in time as the grid shows it: the API time is UTC without a zone suffix, shown in the local time zone; blank when not checked in. */
export const checkedInAtText = (row: CheckInAttendee): string => (row.checkedInAt ? formatUtcDateTime(row.checkedInAt) : '')
