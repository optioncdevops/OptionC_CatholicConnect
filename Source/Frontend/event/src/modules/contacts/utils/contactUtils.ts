import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import { eventPickLabel } from '@modules/event-context'
import { CONTACT_EVENT_PICK_PAGE_SIZE } from '../validators/Contact.validator'
import type { Contact, ContactDetail, ContactEventPick, ContactEventPickQuery, ContactFormState, ContactFormValues, ContactInput, ContactLookup, ContactQuery } from '../types/Contact.types'

/** The address of the Contact Directory list. */
export const CONTACT_LIST_PATH = '/contact-directory'

/** The edit identity of the router state: the contact id, or `undefined` for an add. */
export const toContactFormState = (state: unknown): ContactFormState => {
  const value = state as Partial<ContactFormState> | null | undefined
  return { id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the contact list from the table state and the event filter (the API sorts favourites first, then by the sort key). */
export const toContactQuery = (state: TableState, eventId?: number): ContactQuery => ({
  eventId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The categories of the parish as the options of the Category select (the id as text). */
export const toCategoryOptions = (items: readonly ContactLookup[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The full name of a contact: first name and last name. */
export const contactName = (contact: Contact): string => joinFilled([contact.firstName, contact.lastName], ' ')

/** A new contact form: nothing typed. */
export const emptyContact = (): ContactFormValues => ({ eventId: '', firstName: '', lastName: '', categoryId: '', company: '', jobTitle: '', email: '', phone: '', notes: '' })

/** Fills the edit form from the API contact. */
export const toFormValues = (contact: ContactDetail): ContactFormValues => ({
  eventId: contact.eventId === null ? '' : idToText(contact.eventId),
  firstName: contact.firstName,
  lastName: contact.lastName ?? '',
  categoryId: idToText(contact.categoryId),
  company: contact.company,
  jobTitle: contact.jobTitle,
  email: contact.email,
  phone: contact.phone,
  notes: contact.notes ?? '',
})

/** The body of an add or an update of a contact. */
export const toInput = (values: ContactFormValues): ContactInput => ({
  eventId: toPositiveInt(values.eventId) ?? 0,
  firstName: values.firstName.trim(),
  lastName: emptyToUndefined(values.lastName) ?? null,
  categoryId: toPositiveInt(values.categoryId) ?? 0,
  company: values.company.trim(),
  jobTitle: values.jobTitle.trim(),
  email: values.email.trim(),
  phone: values.phone.trim(),
  notes: emptyToUndefined(values.notes) ?? null,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toContactEventPickQuery = (search: string, tab: 0 | 1 = 0): ContactEventPickQuery => ({
  tab,
  pageNumber: 1,
  pageSize: CONTACT_EVENT_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toContactEventOptions = (items: readonly ContactEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The options of the Event select of the form: the searched events, with the event the contact already has first when the search does not return it. */
export const withCurrentEventOption = (options: readonly Option[], eventId: number | null, eventName: string): Option[] =>
  eventId === null || options.some((option) => option.value === idToText(eventId)) ? [...options] : [{ value: idToText(eventId), label: eventName }, ...options]
