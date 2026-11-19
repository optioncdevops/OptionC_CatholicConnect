import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One page of the speakers of an event with the event header the page needs (`Speaker/GetSpeakers`). */
export interface SpeakerPage extends PagedResult<Speaker> {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the Speakers module is switched off in the Event Settings of the event: every write is refused (409), the page is read only. */
  isModuleEnabled: boolean
  totalPages: number
}

/** A speaker of an event (`Event.Speaker`), a list row and the answer of `Speaker/GetSpeakerById`. */
export interface Speaker {
  id: number
  /** The stored logo name (a cache key, never a URL); `null` when the speaker has no logo. */
  logoFileName: string | null
  /** The user of the parish this speaker is ("Existing User"), or `null` for a typed speaker. */
  userId: number | null
  isExistingUser: boolean
  firstName: string
  lastName: string
  email: string
  jobTitle: string | null
  organization: string | null
  profile: string | null
}

/** The query of the speaker list: the event and the page, sort (`name`, `email`) and search (start of the first or last name). */
export interface SpeakerQuery extends PageQuery {
  eventId: number
}

/** An active user of the parish for the "Existing User" picker (`Speaker/GetExistingUsers`); `isSpeaker` = already a speaker of the event. */
export interface ExistingUser {
  id: number
  name: string
  email: string
  isSpeaker: boolean
}

/** The query of the "Existing User" picker: the event and the start of the first or last name. */
export interface ExistingUserQuery extends PageQuery {
  eventId: number
}

/** The body of `Speaker/SaveSpeaker` and `Speaker/UpdateSpeaker`; the event and the speaker ids travel in the query string. */
export interface SpeakerInput {
  /** The user of an "Existing User" speaker (the API then copies the names and the e-mail and ignores the typed ones), `null` for a new one. */
  userId: number | null
  firstName: string
  lastName: string
  email: string
  jobTitle: string | null
  organization: string | null
  profile: string | null
}

/** The two kinds of speaker of the form: typed ("New") or a user of the parish ("Existing User"). */
export type SpeakerKind = 'new' | 'existing'

/** The values of the speaker form; the user id is the text of the select. */
export interface SpeakerFormValues {
  kind: SpeakerKind
  userId: string
  firstName: string
  lastName: string
  email: string
  jobTitle: string
  organization: string
  profile: string
}

/** The edit identity in the router state of `/add-speaker` (the event only) and `/edit-speaker` (the event and the speaker). */
export interface SpeakerFormState {
  eventId: number
  id?: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface SpeakerEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface SpeakerEventPickQuery extends PageQuery {
  tab: 0
}
