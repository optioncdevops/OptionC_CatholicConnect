import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One contact of the parish directory (`ContactResult`): an address book entry of the parish (a vendor, a speaker, a helper), not tied to an event. */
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

/** The query of the list: the page, sort and search. Contacts sort by `name` (default, favourites first), `company`, `email`. */
export type ContactQuery = PageQuery

/** The body of `Contact/SaveContact` and `Contact/UpdateContact`; the contact id travels in the query string. */
export interface ContactInput {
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
