import type { DateRange } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { Anointing, AnointingFormValues, AnointingInput, AnointingMember, AnointingOptions, AnointingQuery, AnointingRow, AnointingUpdateInput } from '../types/Anointing.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const anointingIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the register from the table state and the date range: the page, the sort, the search and the range ends that are set. */
export const toAnointingQuery = (state: TableState, range: DateRange): AnointingQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  fromDate: emptyToUndefined(range.from),
  toDate: emptyToUndefined(range.to),
})

/** "Last, First Middle" of a row or entry. */
export const anointingPersonName = (row: Pick<AnointingRow, 'firstName' | 'middleName' | 'lastName'>): string => `${row.lastName}, ${joinFilled([row.firstName, row.middleName], ' ')}`

/** The label of the chosen member in the picker of an edit form ("Last, First (code)"). */
export const anointingMemberLabel = (entry: Anointing): string => (entry.memberCode ? `${anointingPersonName(entry)} (${entry.memberCode})` : anointingPersonName(entry))

/** A new form: no member, the parish name as the place and the pastor as the minister. */
export const emptyAnointing = (options?: AnointingOptions): AnointingFormValues => ({
  memberId: '', code: '', firstName: '', middleName: '', lastName: '', anointingDate: '', location: '', place: options?.parishName ?? '', ministerName: options?.pastorName ?? '',
  massDate: '', bookNumber: '', bookPage: '', entryNumber: '', notations: '', remarks: '',
})

/** Fills the edit form from the API entry: a missing text is an empty field, the member id becomes text, the dates `yyyy-MM-dd`. */
export const toAnointingFormValues = (entry: Anointing): AnointingFormValues => ({
  memberId: idToText(entry.memberId),
  code: entry.code,
  firstName: entry.firstName,
  middleName: entry.middleName ?? '',
  lastName: entry.lastName,
  anointingDate: isoDatePart(entry.anointingDate),
  location: entry.location ?? '',
  place: entry.place,
  ministerName: entry.ministerName,
  massDate: isoDatePart(entry.massDate),
  bookNumber: entry.bookNumber ?? '',
  bookPage: entry.bookPage ?? '',
  entryNumber: entry.entryNumber ?? '',
  notations: entry.notations ?? '',
  remarks: entry.remarks ?? '',
})

/** The form values a chosen member fills: the names. */
export const anointingMemberValues = (member: AnointingMember): Pick<AnointingFormValues, 'firstName' | 'middleName' | 'lastName'> => ({
  firstName: member.firstName,
  middleName: member.middleName ?? '',
  lastName: member.lastName,
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out), the member as a number; the code only when typed. */
export const toAnointingInput = (v: AnointingFormValues): AnointingInput => ({
  memberId: toPositiveInt(v.memberId),
  code: emptyToUndefined(v.code),
  firstName: v.firstName.trim(),
  middleName: emptyToUndefined(v.middleName),
  lastName: v.lastName.trim(),
  anointingDate: v.anointingDate,
  location: emptyToUndefined(v.location),
  place: v.place.trim(),
  ministerName: v.ministerName.trim(),
  massDate: emptyToUndefined(v.massDate),
  bookNumber: emptyToUndefined(v.bookNumber),
  bookPage: emptyToUndefined(v.bookPage),
  entryNumber: emptyToUndefined(v.entryNumber),
  notations: emptyToUndefined(v.notations),
  remarks: emptyToUndefined(v.remarks),
})

/** The JSON body of an update: the add body (without a code: it never changes) plus the id. */
export const toAnointingUpdateInput = (id: number, v: AnointingFormValues): AnointingUpdateInput => ({ ...toAnointingInput(v), code: undefined, id })
