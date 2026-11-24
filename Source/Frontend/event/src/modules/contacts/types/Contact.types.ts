import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One contact of the parish directory (`ContactResult`); contacts belong to the parish, not to an event. */
export interface Contact {
  id: number
  firstName: string
  lastName: string | null
  categoryId: number
  categoryName: string
  company: string
  jobTitle: string
  email: string
  phone: string
  isFavourite: boolean
  /** The event the contact is in charge of (null for a contact made before events were chosen); participants see the contact on that event's public page. */
  eventId: number | null
  /** The name of that event, or blank. */
  eventName: string
}

/** A contact with its notes, the answer of the edit form (`ContactDetailResult`). */
export interface ContactDetail extends Contact {
  notes: string | null
}

/** A category of the parish (support data node 2) for the Category select. */
export interface ContactLookup {
  id: number
  name: string
}

/** The contact form (`Contact/GetContactById`): the contact (`null` for the blank form) and the categories. */
export interface ContactForm {
  contact: ContactDetail | null
  categories: ContactLookup[]
}

/** The query of the list: the page, sort and search, and optionally one event. Contacts sort by `name` (default, favourites first), `company`, `email`. */
export interface ContactQuery extends PageQuery {
  eventId?: number | undefined
}

/** The body of `Contact/SaveContact` and `Contact/UpdateContact`; the contact id travels in the query string. */
export interface ContactInput {
  eventId: number
  firstName: string
  lastName: string | null
  categoryId: number
  company: string
  jobTitle: string
  email: string
  phone: string
  notes: string | null
}

/** The values of the contact form: the category is the text of the select. */
export interface ContactFormValues {
  /** The text of the Event select. */
  eventId: string
  firstName: string
  lastName: string
  categoryId: string
  company: string
  jobTitle: string
  email: string
  phone: string
  notes: string
}

/** The edit identity in the router state of `/add-contact` (none) and `/edit-contact` (the contact). */
export interface ContactFormState {
  id?: number
}

/** An event of the picker (`Event/GetEvents`). */
export interface ContactEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface ContactEventPickQuery extends PageQuery {
  tab: 0 | 1
}
