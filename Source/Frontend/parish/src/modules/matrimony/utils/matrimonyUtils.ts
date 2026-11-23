import type { DateRange } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import { formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { Matrimony, MatrimonyCertificate, MatrimonyFormValues, MatrimonyInput, MatrimonyMember, MatrimonyOptions, MatrimonyQuery, MatrimonySide, MatrimonyUpdateInput } from '../types/Matrimony.types'

/** The form fields of each side of an entry, so one partial serves the groom and the bride. */
export const MATRIMONY_SPOUSE_FIELDS = Object.freeze({
  groom: { memberId: 'groomMemberId', firstName: 'groomFirstName', middleName: 'groomMiddleName', lastName: 'groomLastName', dateOfBirth: 'groomDateOfBirth', fatherName: 'groomFatherName', motherName: 'groomMotherName' },
  bride: { memberId: 'brideMemberId', firstName: 'brideFirstName', middleName: 'brideMiddleName', lastName: 'brideLastName', dateOfBirth: 'brideDateOfBirth', fatherName: 'brideFatherName', motherName: 'brideMotherName' },
} as const)

/** The id the edit and certificate screens received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const matrimonyIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the register from the table state and the date range: the page, the sort, the search and the range ends that are set. */
export const toMatrimonyQuery = (state: TableState, range: DateRange): MatrimonyQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  fromDate: emptyToUndefined(range.from),
  toDate: emptyToUndefined(range.to),
})

/** "Last, First Middle" of the groom or the bride of a row. */
export const matrimonySpouseName = (row: Pick<Matrimony, 'groomFirstName' | 'groomMiddleName' | 'groomLastName' | 'brideFirstName' | 'brideMiddleName' | 'brideLastName'>, side: MatrimonySide): string =>
  side === 'groom'
    ? `${row.groomLastName}, ${joinFilled([row.groomFirstName, row.groomMiddleName], ' ')}`
    : `${row.brideLastName}, ${joinFilled([row.brideFirstName, row.brideMiddleName], ' ')}`

/** "First Middle Last" of the groom or the bride, as a certificate prints it. */
export const matrimonySpouseFullName = (row: Pick<Matrimony, 'groomFirstName' | 'groomMiddleName' | 'groomLastName' | 'brideFirstName' | 'brideMiddleName' | 'brideLastName'>, side: MatrimonySide): string =>
  side === 'groom' ? joinFilled([row.groomFirstName, row.groomMiddleName, row.groomLastName], ' ') : joinFilled([row.brideFirstName, row.brideMiddleName, row.brideLastName], ' ')

/** The picker option of the member stored on a side of an edited entry ("Last, First (code)"), or `undefined` when that side is not a member. */
export const matrimonyStoredMember = (entry: Matrimony, side: MatrimonySide): { value: string; label: string } | undefined => {
  const memberId = side === 'groom' ? entry.groomMemberId : entry.brideMemberId
  const code = side === 'groom' ? entry.groomMemberCode : entry.brideMemberCode
  if (memberId === null) return undefined
  const name = matrimonySpouseName(entry, side)
  return { value: idToText(memberId), label: code ? `${name} (${code})` : name }
}

/** A new form: no members, the parish name as the place and the pastor as the minister. */
export const emptyMatrimony = (options?: MatrimonyOptions): MatrimonyFormValues => ({
  code: '', groomMemberId: '', groomFirstName: '', groomMiddleName: '', groomLastName: '', groomDateOfBirth: '', groomFatherName: '', groomMotherName: '',
  brideMemberId: '', brideFirstName: '', brideMiddleName: '', brideLastName: '', brideDateOfBirth: '', brideFatherName: '', brideMotherName: '',
  marriageDate: '', firstWitnessName: '', secondWitnessName: '', place: options?.parishName ?? '', ministerName: options?.pastorName ?? '', bookNumber: '', bookPage: '',
  entryNumber: '', notations: '', remarks: '',
})

/** Fills the edit form from the API entry: a missing text is an empty field, the member ids become text, the dates `yyyy-MM-dd`. */
export const toMatrimonyFormValues = (entry: Matrimony): MatrimonyFormValues => ({
  code: entry.code,
  groomMemberId: idToText(entry.groomMemberId),
  groomFirstName: entry.groomFirstName,
  groomMiddleName: entry.groomMiddleName ?? '',
  groomLastName: entry.groomLastName,
  groomDateOfBirth: isoDatePart(entry.groomDateOfBirth),
  groomFatherName: entry.groomFatherName ?? '',
  groomMotherName: entry.groomMotherName ?? '',
  brideMemberId: idToText(entry.brideMemberId),
  brideFirstName: entry.brideFirstName,
  brideMiddleName: entry.brideMiddleName ?? '',
  brideLastName: entry.brideLastName,
  brideDateOfBirth: isoDatePart(entry.brideDateOfBirth),
  brideFatherName: entry.brideFatherName ?? '',
  brideMotherName: entry.brideMotherName ?? '',
  marriageDate: isoDatePart(entry.marriageDate),
  firstWitnessName: entry.firstWitnessName,
  secondWitnessName: entry.secondWitnessName,
  place: entry.place,
  ministerName: entry.ministerName,
  bookNumber: entry.bookNumber ?? '',
  bookPage: entry.bookPage ?? '',
  entryNumber: entry.entryNumber ?? '',
  notations: entry.notations ?? '',
  remarks: entry.remarks ?? '',
})

/** The values a member chosen for one side fills: the names, the date of birth, and the parents of the member's baptism entry (a parent the baptism does not hold stays as typed). */
export const matrimonySpouseValues = (member: MatrimonyMember, current: { fatherName: string; motherName: string }) => ({
  firstName: member.firstName,
  middleName: member.middleName ?? '',
  lastName: member.lastName,
  dateOfBirth: isoDatePart(member.dateOfBirth),
  fatherName: member.fatherName ?? current.fatherName,
  motherName: member.motherName ?? current.motherName,
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out), the members as numbers; the code only when typed. */
export const toMatrimonyInput = (v: MatrimonyFormValues): MatrimonyInput => ({
  code: emptyToUndefined(v.code),
  groomMemberId: toPositiveInt(v.groomMemberId),
  groomFirstName: v.groomFirstName.trim(),
  groomMiddleName: emptyToUndefined(v.groomMiddleName),
  groomLastName: v.groomLastName.trim(),
  groomDateOfBirth: emptyToUndefined(v.groomDateOfBirth),
  groomFatherName: emptyToUndefined(v.groomFatherName),
  groomMotherName: emptyToUndefined(v.groomMotherName),
  brideMemberId: toPositiveInt(v.brideMemberId),
  brideFirstName: v.brideFirstName.trim(),
  brideMiddleName: emptyToUndefined(v.brideMiddleName),
  brideLastName: v.brideLastName.trim(),
  brideDateOfBirth: emptyToUndefined(v.brideDateOfBirth),
  brideFatherName: emptyToUndefined(v.brideFatherName),
  brideMotherName: emptyToUndefined(v.brideMotherName),
  marriageDate: v.marriageDate,
  firstWitnessName: v.firstWitnessName.trim(),
  secondWitnessName: v.secondWitnessName.trim(),
  place: v.place.trim(),
  ministerName: v.ministerName.trim(),
  bookNumber: emptyToUndefined(v.bookNumber),
  bookPage: emptyToUndefined(v.bookPage),
  entryNumber: emptyToUndefined(v.entryNumber),
  notations: emptyToUndefined(v.notations),
  remarks: emptyToUndefined(v.remarks),
})

/** The JSON body of an update: the add body (without a code: it never changes) plus the id. */
export const toMatrimonyUpdateInput = (id: number, v: MatrimonyFormValues): MatrimonyUpdateInput => ({ ...toMatrimonyInput(v), code: undefined, id })

/** The letterhead of a certificate: the parish, its address and the diocese. */
export const matrimonyLetterhead = (certificate: MatrimonyCertificate): string[] => {
  const parish = certificate.parish
  return [
    parish.parishName,
    joinFilled([parish.addressLine1, parish.addressLine2]),
    joinFilled([parish.city, joinFilled([parish.stateName, parish.zipCode], ' '), parish.countryName]),
    parish.dioceseName,
  ]
}

/** The register reference of an entry ("Book 4, Page 17, Entry 3"), or `-` when none is recorded. */
export const matrimonyRegisterReference = (entry: Pick<Matrimony, 'bookNumber' | 'bookPage' | 'entryNumber'>): string =>
  joinFilled([entry.bookNumber ? `Book ${entry.bookNumber}` : undefined, entry.bookPage ? `Page ${entry.bookPage}` : undefined, entry.entryNumber ? `Entry ${entry.entryNumber}` : undefined])

/** The issue line of a certificate. */
export const matrimonyIssuedText = (issuedOn: string): string => `Issued On ${formatDate(issuedOn)}`

/** A date of a certificate, or `undefined` when none is recorded. */
export const matrimonyOptionalDate = (value: string | null): string | undefined => (value ? formatDate(value) : undefined)
