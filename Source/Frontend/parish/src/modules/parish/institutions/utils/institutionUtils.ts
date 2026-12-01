import type { TableState } from '@app/components/dataTable'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Institution, InstitutionFormValues, InstitutionInput, InstitutionMember, InstitutionMemberFormValues, InstitutionMemberInput, InstitutionMemberUpdateInput,
  InstitutionOptions, InstitutionQuery, InstitutionUpdateInput,
} from '../types/Institution.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const institutionIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toInstitutionQuery = (state: TableState): InstitutionQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The text of the Managed By column (legacy "Managed By"). */
export const managedByText = (isManagedByParish: boolean): string => (isManagedByParish ? 'Parish' : 'Institute')

/** A new form: nothing typed, managed by the parish, the parish's country and state chosen; the dates stay empty. */
export const emptyInstitution = (options?: InstitutionOptions): InstitutionFormValues => ({
  code: '', name: '', isManagedByParish: true, startedOn: '', establishedOn: '', motto: '', vision: '', mission: '', addressLine1: '', addressLine2: '', city: '',
  countryId: idToText(options?.defaults.parishCountryId), stateId: idToText(options?.defaults.parishStateId), zipCode: '', mobile: '', landline: '', email: '', website: '', notes: '',
})

/** Fills the edit form from the API row: a missing text is an empty field, the ids become text for the selects, the dates `yyyy-MM-dd`. */
export const toInstitutionFormValues = (institution: Institution): InstitutionFormValues => ({
  code: institution.code,
  name: institution.name,
  isManagedByParish: institution.isManagedByParish,
  startedOn: isoDatePart(institution.startedOn),
  establishedOn: isoDatePart(institution.establishedOn),
  motto: institution.motto ?? '',
  vision: institution.vision ?? '',
  mission: institution.mission ?? '',
  addressLine1: institution.addressLine1,
  addressLine2: institution.addressLine2 ?? '',
  city: institution.city,
  countryId: idToText(institution.countryId),
  stateId: idToText(institution.stateId),
  zipCode: formatUsZip(institution.zipCode),
  mobile: formatUsPhone(institution.mobile),
  landline: formatUsPhone(institution.landline),
  email: institution.email,
  website: institution.website ?? '',
  notes: institution.notes ?? '',
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out), the selects as numbers. */
export const toInstitutionInput = (v: InstitutionFormValues): InstitutionInput => ({
  code: v.code.trim(),
  name: v.name.trim(),
  isManagedByParish: v.isManagedByParish,
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  motto: emptyToUndefined(v.motto),
  vision: emptyToUndefined(v.vision),
  mission: emptyToUndefined(v.mission),
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId),
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  mobile: v.mobile.trim(),
  landline: emptyToUndefined(v.landline),
  email: v.email.trim(),
  website: emptyToUndefined(v.website),
  notes: emptyToUndefined(v.notes),
})

/** The JSON body of an update: the add body plus the id. */
export const toInstitutionUpdateInput = (id: number, v: InstitutionFormValues): InstitutionUpdateInput => ({ ...toInstitutionInput(v), id })

/** A new office bearer dialog: a parish member, active, nothing else chosen. */
export const emptyInstitutionMember = (): InstitutionMemberFormValues => ({ personType: '10', personId: '', managementRoleId: '', dateFrom: '', dateTo: '', isActive: true })

/** Fills the edit dialog from the API row. */
export const toInstitutionMemberFormValues = (member: InstitutionMember): InstitutionMemberFormValues => ({
  personType: idToText(member.personType),
  personId: idToText(member.personId),
  managementRoleId: idToText(member.managementRoleId),
  dateFrom: isoDatePart(member.dateFrom),
  dateTo: isoDatePart(member.dateTo),
  isActive: member.isActive,
})

const toMemberBase = (v: InstitutionMemberFormValues) => ({
  personType: toPositiveInt(v.personType) ?? 0,
  personId: toPositiveInt(v.personId) ?? 0,
  managementRoleId: toPositiveInt(v.managementRoleId) ?? 0,
  dateFrom: v.dateFrom,
  dateTo: emptyToUndefined(v.dateTo),
  isActive: v.isActive,
})

/** The JSON body of an add: the dialog values and the institution of the form. */
export const toInstitutionMemberInput = (institutionId: number, v: InstitutionMemberFormValues): InstitutionMemberInput => ({ ...toMemberBase(v), institutionId })

/** The JSON body of an update: the dialog values and the id (the institution of the row never changes). */
export const toInstitutionMemberUpdateInput = (id: number, v: InstitutionMemberFormValues): InstitutionMemberUpdateInput => ({ ...toMemberBase(v), id })
