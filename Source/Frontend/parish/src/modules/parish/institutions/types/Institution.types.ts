import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the grid (`GetInstitutions`); the sort keys the API whitelists are `code`, `name`, `managedBy`, `establishedOn` and `city`. */
export type InstitutionQuery = PageQuery

/** One row of the grid (`InstitutionListResult`). */
export interface InstitutionRow {
  id: number
  code: string
  name: string
  isManagedByParish: boolean
  establishedOn: string
  city: string
  mobile: string
  activeMemberCount: number
}

/** The institution of the edit form (`InstitutionResult`). */
export interface Institution {
  id: number
  code: string
  name: string
  isManagedByParish: boolean
  startedOn: string
  establishedOn: string
  motto: string | null
  vision: string | null
  mission: string | null
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  stateName: string | null
  zipCode: string
  countryId: number
  countryName: string
  mobile: string
  landline: string | null
  email: string
  website: string | null
  notes: string | null
}

/** An id and a name of a lookup list. */
export interface InstitutionLookup {
  id: number
  name: string
}

/** The lists of the institution form and of the office bearer dialog (`GetInstitutionOptions`). */
export interface InstitutionOptions {
  countries: { countryId: number; countryName: string; hasStates: boolean }[]
  states: { stateId: number; countryId: number; stateName: string }[]
  managementRoles: InstitutionLookup[]
  personTypes: InstitutionLookup[]
  defaults: { parishCountryId: number | null; parishStateId: number | null }
}

/** The values of the institution form: the selects hold ids as text, the dates `yyyy-MM-dd`. */
export interface InstitutionFormValues {
  code: string
  name: string
  isManagedByParish: boolean
  startedOn: string
  establishedOn: string
  motto: string
  vision: string
  mission: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  mobile: string
  landline: string
  email: string
  website: string
  notes: string
}

/** The JSON body of `SaveInstitution` (`InstitutionDTO`); the parish comes from the token. */
export interface InstitutionInput {
  code: string
  name: string
  isManagedByParish: boolean
  startedOn: string
  establishedOn: string
  motto?: string
  vision?: string
  mission?: string
  addressLine1: string
  addressLine2?: string
  city: string
  stateId?: number
  zipCode: string
  countryId: number
  mobile: string
  landline?: string
  email: string
  website?: string
  notes?: string
}

/** The JSON body of `UpdateInstitution` (`InstitutionUpdateDTO`). */
export interface InstitutionUpdateInput extends InstitutionInput {
  id: number
}

/** One office bearer (`InstitutionMemberResult`). */
export interface InstitutionMember {
  id: number
  institutionId: number
  personType: number
  personTypeName: string
  personId: number
  personName: string
  managementRoleId: number
  managementRoleName: string
  dateFrom: string
  dateTo: string | null
  isActive: boolean
}

/** The values of the office bearer dialog. */
export interface InstitutionMemberFormValues {
  personType: string
  personId: string
  managementRoleId: string
  dateFrom: string
  dateTo: string
  isActive: boolean
}

/** The JSON body of `SaveInstitutionMember` (`InstitutionMemberDTO`). */
export interface InstitutionMemberInput {
  institutionId: number
  personType: number
  personId: number
  managementRoleId: number
  dateFrom: string
  dateTo?: string
  isActive: boolean
}

/** The JSON body of `UpdateInstitutionMember` (`InstitutionMemberUpdateDTO`); the institution of the row never changes. */
export interface InstitutionMemberUpdateInput extends Omit<InstitutionMemberInput, 'institutionId'> {
  id: number
}

/** The query of the person picker (`SearchPeople`). */
export interface PersonSearchQuery extends PageQuery {
  personType: number
}

/** One person of the picker (`PersonSearchResult`). */
export interface PersonOption {
  id: number
  name: string
  detail: string | null
}
