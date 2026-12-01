import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { Contact, ContactDetail, ContactFormState, ContactFormValues, ContactInput, ContactLookup, ContactQuery } from '../types/Contact.types'

/** The address of the Contact Directory list. */
export const CONTACT_LIST_PATH = '/contact-directory'

/** The edit identity of the router state: the contact id, or `undefined` for an add. */
export const toContactFormState = (state: unknown): ContactFormState => {
  const value = state as Partial<ContactFormState> | null | undefined
  return { id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the contact list from the table state (the API sorts favourites first, then by the sort key). */
export const toContactQuery = (state: TableState): ContactQuery => ({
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
export const emptyContact = (): ContactFormValues => ({ firstName: '', lastName: '', categoryId: '', company: '', jobTitle: '', email: '', phone: '', notes: '' })

/** Fills the edit form from the API contact. */
export const toFormValues = (contact: ContactDetail): ContactFormValues => ({
  firstName: contact.firstName,
  lastName: contact.lastName ?? '',
  categoryId: idToText(contact.categoryId),
  company: contact.company,
  jobTitle: contact.jobTitle,
  email: contact.email,
  phone: formatUsPhone(contact.phone),
  notes: contact.notes ?? '',
})

/** The body of an add or an update of a contact. */
export const toInput = (values: ContactFormValues): ContactInput => ({
  firstName: values.firstName.trim(),
  lastName: emptyToUndefined(values.lastName) ?? null,
  categoryId: toPositiveInt(values.categoryId) ?? 0,
  company: values.company.trim(),
  jobTitle: values.jobTitle.trim(),
  email: values.email.trim(),
  phone: values.phone.trim(),
  notes: emptyToUndefined(values.notes) ?? null,
})
