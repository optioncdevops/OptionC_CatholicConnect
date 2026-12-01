import type { DateRange } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import { formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { Baptism, BaptismCertificate, BaptismFormValues, BaptismInput, BaptismOptions, BaptismQuery, BaptismRow, BaptismUpdateInput, SacramentMember } from '../types/Baptism.types'

/** The gender choices of the form (the member gender: 0 male, 1 female). */
export const GENDER_OPTIONS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }] as const

/** The id the edit and certificate screens received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const baptismIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the register from the table state and the date range: the page, the sort, the search and the range ends that are set. */
export const toBaptismQuery = (state: TableState, range: DateRange): BaptismQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  fromDate: emptyToUndefined(range.from),
  toDate: emptyToUndefined(range.to),
})

/** "Last, First Middle" of a row or entry. */
export const personName = (row: Pick<BaptismRow, 'firstName' | 'middleName' | 'lastName'>): string => `${row.lastName}, ${joinFilled([row.firstName, row.middleName], ' ')}`

/** "First Middle Last" of an entry, as a certificate prints it. */
export const fullName = (row: Pick<BaptismRow, 'firstName' | 'middleName' | 'lastName'>): string => joinFilled([row.firstName, row.middleName, row.lastName], ' ')

/** The godparents of a row, joined (`-` when neither is recorded). */
export const godparents = (row: Pick<BaptismRow, 'godfatherName' | 'godmotherName'>): string => joinFilled([row.godfatherName, row.godmotherName])

/** The text of a gender value. */
export const genderText = (gender: number): string => GENDER_OPTIONS.find((option) => option.value === String(gender))?.label ?? ''

/** The label of the chosen member in the picker of an edit form ("Last, First (code)"). */
export const memberLabel = (baptism: Baptism): string => (baptism.memberCode ? `${personName(baptism)} (${baptism.memberCode})` : personName(baptism))

/** A new form: no member, the parish name as the place and the pastor as the minister. */
export const emptyBaptism = (options?: BaptismOptions): BaptismFormValues => ({
  memberId: '', code: '', firstName: '', middleName: '', lastName: '', gender: '', dateOfBirth: '', placeOfBirth: '', fatherName: '', motherName: '', baptismName: '',
  baptismDate: '', place: options?.parishName ?? '', ministerName: options?.pastorName ?? '', godfatherName: '', godmotherName: '', bookNumber: '', bookPage: '',
  entryNumber: '', notations: '', remarks: '',
})

/** Fills the edit form from the API entry: a missing text is an empty field, the ids and the gender become text, the dates `yyyy-MM-dd`. */
export const toBaptismFormValues = (baptism: Baptism): BaptismFormValues => ({
  memberId: idToText(baptism.memberId),
  code: baptism.code,
  firstName: baptism.firstName,
  middleName: baptism.middleName ?? '',
  lastName: baptism.lastName,
  gender: String(baptism.gender),
  dateOfBirth: isoDatePart(baptism.dateOfBirth),
  placeOfBirth: baptism.placeOfBirth ?? '',
  fatherName: baptism.fatherName,
  motherName: baptism.motherName,
  baptismName: baptism.baptismName,
  baptismDate: isoDatePart(baptism.baptismDate),
  place: baptism.place,
  ministerName: baptism.ministerName,
  godfatherName: baptism.godfatherName ?? '',
  godmotherName: baptism.godmotherName ?? '',
  bookNumber: baptism.bookNumber ?? '',
  bookPage: baptism.bookPage ?? '',
  entryNumber: baptism.entryNumber ?? '',
  notations: baptism.notations ?? '',
  remarks: baptism.remarks ?? '',
})

/** The form values a chosen member fills: the names, the gender and the date of birth (the rest stays as typed). */
export const memberValues = (member: SacramentMember): Pick<BaptismFormValues, 'firstName' | 'middleName' | 'lastName' | 'gender' | 'dateOfBirth'> => ({
  firstName: member.firstName,
  middleName: member.middleName ?? '',
  lastName: member.lastName,
  gender: String(member.gender),
  dateOfBirth: isoDatePart(member.dateOfBirth),
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out), the member and gender as numbers; the code only when typed. */
export const toBaptismInput = (v: BaptismFormValues): BaptismInput => ({
  memberId: toPositiveInt(v.memberId),
  code: emptyToUndefined(v.code),
  firstName: v.firstName.trim(),
  middleName: emptyToUndefined(v.middleName),
  lastName: v.lastName.trim(),
  gender: toNumberOrUndefined(v.gender) ?? 0,
  dateOfBirth: emptyToUndefined(v.dateOfBirth),
  placeOfBirth: emptyToUndefined(v.placeOfBirth),
  fatherName: v.fatherName.trim(),
  motherName: v.motherName.trim(),
  baptismName: v.baptismName.trim(),
  baptismDate: v.baptismDate,
  place: v.place.trim(),
  ministerName: v.ministerName.trim(),
  godfatherName: emptyToUndefined(v.godfatherName),
  godmotherName: emptyToUndefined(v.godmotherName),
  bookNumber: emptyToUndefined(v.bookNumber),
  bookPage: emptyToUndefined(v.bookPage),
  entryNumber: emptyToUndefined(v.entryNumber),
  notations: emptyToUndefined(v.notations),
  remarks: emptyToUndefined(v.remarks),
})

/** The JSON body of an update: the add body (without a code: it never changes) plus the id. */
export const toBaptismUpdateInput = (id: number, v: BaptismFormValues): BaptismUpdateInput => ({ ...toBaptismInput(v), code: undefined, id })

/** The letterhead of a certificate: the parish, its address and the diocese. */
export const certificateLetterhead = (certificate: BaptismCertificate): string[] => {
  const parish = certificate.parish
  return [
    parish.parishName,
    joinFilled([parish.addressLine1, parish.addressLine2]),
    joinFilled([parish.city, joinFilled([parish.stateName, parish.zipCode], ' '), parish.countryName]),
    parish.dioceseName,
  ]
}

/** The register reference of an entry ("Book 4, Page 17, Entry 3"), or `-` when none is recorded. */
export const registerReference = (entry: Pick<Baptism, 'bookNumber' | 'bookPage' | 'entryNumber'>): string =>
  joinFilled([entry.bookNumber ? `Book ${entry.bookNumber}` : undefined, entry.bookPage ? `Page ${entry.bookPage}` : undefined, entry.entryNumber ? `Entry ${entry.entryNumber}` : undefined])

/** The issue line of a certificate. */
export const issuedText = (issuedOn: string): string => `Issued On ${formatDate(issuedOn)}`
