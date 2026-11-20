import type { Option } from '@app/components/form'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  LiveStream,
  LiveStreamEventPick,
  LiveStreamEventPickQuery,
  LiveStreamFormState,
  LiveStreamFormValues,
  LiveStreamInput,
  LiveStreamList,
} from '../types/LiveStream.types'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const LIVE_STREAM_PICK_PAGE_SIZE = 25

/** Matches the `HH:mm` of a local date-time of the API (`2026-11-20T09:00:00`). */
const TIME_PART = /T(\d{2}:\d{2})/

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the live stream list of an event. */
export const liveStreamListPath = (eventId: number): string => `/live-streaming?eventId=${String(eventId)}`

/** The edit identity of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toLiveStreamFormState = (state: unknown): LiveStreamFormState | undefined => {
  const value = state as Partial<LiveStreamFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  if (eventId === undefined) return undefined
  return { eventId, id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toLiveStreamEventPickQuery = (search: string): LiveStreamEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: LIVE_STREAM_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toLiveStreamEventOptions = (items: readonly LiveStreamEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The `HH:mm` part of a local date-time of the API, taken from the text (never shifted by a time zone); `''` when there is none. */
export const isoTimePart = (value: string | null | undefined): string => TIME_PART.exec(value ?? '')?.[1] ?? ''

/** A new form: the live stream starts and ends with the event (the person narrows it down), nothing else typed. */
export const emptyLiveStream = (event: LiveStreamList): LiveStreamFormValues => ({
  title: '',
  description: '',
  joinUrl: '',
  meetingId: '',
  passcode: '',
  startDate: isoDatePart(event.eventStart),
  startTime: isoTimePart(event.eventStart),
  endDate: isoDatePart(event.eventEnd),
  endTime: isoTimePart(event.eventEnd),
})

/** Fills the edit form from the API live stream. */
export const toFormValues = (stream: LiveStream): LiveStreamFormValues => ({
  title: stream.title,
  description: stream.description ?? '',
  joinUrl: stream.joinUrl,
  meetingId: stream.meetingId ?? '',
  passcode: stream.passcode ?? '',
  startDate: isoDatePart(stream.startsAt),
  startTime: isoTimePart(stream.startsAt),
  endDate: isoDatePart(stream.endsAt),
  endTime: isoTimePart(stream.endsAt),
})

/** The body of an add or an update of a live stream. */
export const toInput = (values: LiveStreamFormValues): LiveStreamInput => ({
  title: values.title.trim(),
  description: emptyToUndefined(values.description) ?? null,
  joinUrl: values.joinUrl.trim(),
  meetingId: emptyToUndefined(values.meetingId) ?? null,
  passcode: emptyToUndefined(values.passcode) ?? null,
  startDate: values.startDate,
  startTime: values.startTime,
  endDate: values.endDate,
  endTime: values.endTime,
})
