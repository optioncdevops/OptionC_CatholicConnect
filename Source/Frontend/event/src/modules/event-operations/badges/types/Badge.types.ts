import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** A person who can get a badge (`Badge/GetBadgePeople`): a participant (an attendee of the event) or a speaker of the event. */
export interface BadgePerson {
  /** `A{attendee id}` or `S{speaker id}`: what the print call sends. */
  key: string
  name: string
  /** Speakers have no e-mail. */
  email: string | null
  /** `Participant` or `Speaker`. */
  role: string
}

/** One page of the people of an event with the event header the page needs. */
export interface BadgePeoplePage extends PagedResult<BadgePerson> {
  eventName: string
  /** True when the event is Completed; badges are not locked by it, the flag is only informational. */
  isCompleted: boolean
  totalPages: number
}

/** The query of the badge people: the event, the role (`0` all, `1` participants, `2` speakers) and the page, sort (`name`, `role`) and search (start of a name). */
export interface BadgePeopleQuery extends PageQuery {
  eventId: number
  role: number
}

/** The role filter of the people table, in the order shown. */
export type BadgeRoleFilter = 'all' | 'participants' | 'speakers'

/** A badge template (`Badge/GetBadgeTemplates`, `Badge/GetBadgeTemplateById`); the two system templates have `isSystem` true. */
export interface BadgeTemplate {
  id: number
  title: string
  isSystem: boolean
  bodyText: string
  textColor: string
  fontSize: number
  /** `1` left, `2` centre, `3` right. */
  alignment: number
  hasBackground: boolean
}

/** The templates of an event (the system ones first) with the event header. Not paged (at most 200). */
export interface BadgeTemplateList {
  eventName: string
  isCompleted: boolean
  items: BadgeTemplate[]
}

/** The multipart body of `Badge/SaveBadgeTemplate`; the event travels in the query string. */
export interface BadgeTemplateInput {
  title: string
  bodyText: string
  textColor: string
  fontSize: number
  alignment: number
  image?: File
}

/** The values of the template form; the alignment is the text of the radio group, the image is the list of the upload control (none or one). */
export interface BadgeTemplateFormValues {
  title: string
  bodyText: string
  textColor: string
  fontSize?: number
  alignment: string
  image: File[]
}

/** The body of `Badge/PrintBadges` (the one call that carries the event in the body). */
export interface PrintBadgesInput {
  eventId: number
  templateId: number
  keys: string[]
}

/** One choice of a fixed list: the value as text, its label and the control id. */
export interface BadgeChoice {
  value: string
  label: string
  id: string
}

/** The event in the router state of `/add-badge-template`. */
export interface BadgeFormState {
  eventId: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface BadgeEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface BadgeEventPickQuery extends PageQuery {
  tab: 0 | 1
}
