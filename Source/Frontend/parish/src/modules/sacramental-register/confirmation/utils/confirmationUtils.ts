import type { DateRange } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import { formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { Confirmation, ConfirmationCertificate, ConfirmationFormValues, ConfirmationInput, ConfirmationMember, ConfirmationOptions, ConfirmationQuery, ConfirmationRow, ConfirmationUpdateInput } from '../types/Confirmation.types'

/** The id the edit and certificate screens received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const confirmationIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the register from the table state and the date range: the page, the sort, the search and the range ends that are set. */
export const toConfirmationQuery = (state: TableState, range: DateRange): ConfirmationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  fromDate: emptyToUndefined(range.from),
  toDate: emptyToUndefined(range.to),
})

/** "Last, First Middle" of a row or entry. */
export const confirmationPersonName = (row: Pick<ConfirmationRow, 'firstName' | 'middleName' | 'lastName'>): string => `${row.lastName}, ${joinFilled([row.firstName, row.middleName], ' ')}`

/** "First Middle Last" of an entry, as a certificate prints it. */
export const confirmationFullName = (row: Pick<ConfirmationRow, 'firstName' | 'middleName' | 'lastName'>): string => joinFilled([row.firstName, row.middleName, row.lastName], ' ')

/** The label of the chosen member in the picker of an edit form ("Last, First (code)"). */
export const confirmationMemberLabel = (entry: Confirmation): string => (entry.memberCode ? `${confirmationPersonName(entry)} (${entry.memberCode})` : confirmationPersonName(entry))

/** A new form: no member, the parish name as the place and the pastor as the minister. */
export const emptyConfirmation = (options?: ConfirmationOptions): ConfirmationFormValues => ({
  memberId: '', code: '', firstName: '', middleName: '', lastName: '', fatherName: '', motherName: '', confirmationName: '', confirmationDate: '', sponsorName: '',
  place: options?.parishName ?? '', ministerName: options?.pastorName ?? '', bookNumber: '', bookPage: '', entryNumber: '', notations: '', remarks: '',
})

/** Fills the edit form from the API entry: a missing text is an empty field, the member id becomes text, the dates `yyyy-MM-dd`. */
export const toConfirmationFormValues = (entry: Confirmation): ConfirmationFormValues => ({
  memberId: idToText(entry.memberId),
  code: entry.code,
  firstName: entry.firstName,
  middleName: entry.middleName ?? '',
  lastName: entry.lastName,
  fatherName: entry.fatherName ?? '',
  motherName: entry.motherName ?? '',
  confirmationName: entry.confirmationName ?? '',
  confirmationDate: isoDatePart(entry.confirmationDate),
  sponsorName: entry.sponsorName ?? '',
  place: entry.place,
  ministerName: entry.ministerName,
  bookNumber: entry.bookNumber ?? '',
  bookPage: entry.bookPage ?? '',
  entryNumber: entry.entryNumber ?? '',
  notations: entry.notations ?? '',
  remarks: entry.remarks ?? '',
})

/** The form values a chosen member fills: the names, and the parents of the member's baptism entry (a parent the baptism does not hold stays as typed). */
export const confirmationMemberValues = (member: ConfirmationMember, current: Pick<ConfirmationFormValues, 'fatherName' | 'motherName'>): Pick<ConfirmationFormValues, 'firstName' | 'middleName' | 'lastName' | 'fatherName' | 'motherName'> => ({
  firstName: member.firstName,
  middleName: member.middleName ?? '',
  lastName: member.lastName,
  fatherName: member.fatherName ?? current.fatherName,
  motherName: member.motherName ?? current.motherName,
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out), the member as a number; the code only when typed. */
export const toConfirmationInput = (v: ConfirmationFormValues): ConfirmationInput => ({
  memberId: toPositiveInt(v.memberId),
  code: emptyToUndefined(v.code),
  firstName: v.firstName.trim(),
  middleName: emptyToUndefined(v.middleName),
  lastName: v.lastName.trim(),
  fatherName: emptyToUndefined(v.fatherName),
  motherName: emptyToUndefined(v.motherName),
  confirmationName: emptyToUndefined(v.confirmationName),
  confirmationDate: v.confirmationDate,
  sponsorName: emptyToUndefined(v.sponsorName),
  place: v.place.trim(),
  ministerName: v.ministerName.trim(),
  bookNumber: emptyToUndefined(v.bookNumber),
  bookPage: emptyToUndefined(v.bookPage),
  entryNumber: emptyToUndefined(v.entryNumber),
  notations: emptyToUndefined(v.notations),
  remarks: emptyToUndefined(v.remarks),
})

/** The JSON body of an update: the add body (without a code: it never changes) plus the id. */
export const toConfirmationUpdateInput = (id: number, v: ConfirmationFormValues): ConfirmationUpdateInput => ({ ...toConfirmationInput(v), code: undefined, id })

/** The letterhead of a certificate: the parish, its address and the diocese. */
export const confirmationLetterhead = (certificate: ConfirmationCertificate): string[] => {
  const parish = certificate.parish
  return [
    parish.parishName,
    joinFilled([parish.addressLine1, parish.addressLine2]),
    joinFilled([parish.city, joinFilled([parish.stateName, parish.zipCode], ' '), parish.countryName]),
    parish.dioceseName,
  ]
}

/** The register reference of an entry ("Book 4, Page 17, Entry 3"), or `-` when none is recorded. */
export const confirmationRegisterReference = (entry: Pick<Confirmation, 'bookNumber' | 'bookPage' | 'entryNumber'>): string =>
  joinFilled([entry.bookNumber ? `Book ${entry.bookNumber}` : undefined, entry.bookPage ? `Page ${entry.bookPage}` : undefined, entry.entryNumber ? `Entry ${entry.entryNumber}` : undefined])

/** The issue line of a certificate. */
export const confirmationIssuedText = (issuedOn: string): string => `Issued On ${formatDate(issuedOn)}`
