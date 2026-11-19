import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One live stream of an event, link-only (`LiveStreamResult`); `startsAt` and `endsAt` are local to the time zone of the event (`2026-11-20T09:00:00`). */
export interface LiveStream {
  id: number
  title: string
  description: string | null
  joinUrl: string
  meetingId: string | null
  passcode: string | null
  startsAt: string
  endsAt: string
  createdAt: string
}

/** The live streams of an event, at most 50 by start, with the event header the form needs (`LiveStream/GetLiveStreams`). */
export interface LiveStreamList {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** True for an online event; only an online event can have live streams (409 otherwise). */
  isOnline: boolean
  /** The time zone of the event (a Windows time zone name); every time of the page is local to it. */
  timeZoneId: string
  /** The start of the event, local. */
  eventStart: string
  /** The end of the event, local. */
  eventEnd: string
  items: LiveStream[]
}

/** The body of `LiveStream/SaveLiveStream` and `LiveStream/UpdateLiveStream`; the dates are `yyyy-MM-dd`, the times `HH:mm`, local to the event. */
export interface LiveStreamInput {
  title: string
  description: string | null
  joinUrl: string
  meetingId: string | null
  passcode: string | null
  startDate: string
  startTime: string
  endDate: string
  endTime: string
}

/** The values of the live stream form: an empty optional text is `''`. */
export interface LiveStreamFormValues {
  title: string
  description: string
  joinUrl: string
  meetingId: string
  passcode: string
  startDate: string
  startTime: string
  endDate: string
  endTime: string
}

/** The edit identity in the router state of `/add-live-stream` (the event only) and `/edit-live-stream` (the event and the live stream). */
export interface LiveStreamFormState {
  eventId: number
  id?: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface LiveStreamEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface LiveStreamEventPickQuery extends PageQuery {
  tab: 0
}
