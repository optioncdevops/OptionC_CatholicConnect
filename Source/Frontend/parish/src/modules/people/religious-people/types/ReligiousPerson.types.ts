import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The three pages of the module: religious men (type 8), religious women (type 9) and seminarians (type 35). */
export type ReligiousKind = 'men' | 'women' | 'seminarians'

/** The query of a grid (`GetPeople`); the sort keys the API whitelists are `name`, `designation`, `parishName` and `email`. */
export type ReligiousPersonQuery = PageQuery

/** One row of a grid (`GetPeople`, `ReligiousPersonBaseResult`). */
export interface ReligiousPersonRow {
  id: number
  firstName: string
  lastName: string
  email: string
  mobile: string
  designationName: string
  parishId: number | null
  parishName: string | null
  missionParishName: string | null
  hasPortalAccess: boolean
  /** The congregation of the person's membership (Religious Men / Women Congregations), or `null` for a diocesan person. */
  congregationName: string | null
  congregationAbbreviation: string | null
}

/** The person of the edit form (`GetPerson`, first part); never a password or a file path. */
export interface ReligiousPerson {
  id: number
  personType: number
  parishId: number | null
  parishName: string | null
  missionParishId: number | null
  prefixId: number | null
  firstName: string
  middleName: string | null
  lastName: string
  dateOfBirth: string
  bloodGroupId: number | null
  designationId: number
  consecrators: string | null
  mobile: string
  email: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  zipCode: string
  countryId: number
  fax: string | null
  isMailingSameAsPhysical: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  mailingFax: string | null
  notes: string | null
  hasPortalAccess: boolean
  loginEmail: string | null
  isActive: boolean
  isLocked: boolean
  hasPhoto: boolean
}

/** The sacraments of the person (`GetPerson`, second part); every value may be empty. */
export interface ReligiousSacrament {
  baptismDate: string | null
  baptismGodfather: string | null
  baptismGodmother: string | null
  baptismParish: string | null
  baptismPastor: string | null
  baptismPlace: string | null
  eucharistDate: string | null
  reconciliationDate: string | null
  eucharistParish: string | null
  eucharistPastor: string | null
  eucharistPlace: string | null
  confirmationDate: string | null
  confirmationParish: string | null
  confirmationPastor: string | null
  confirmationPlace: string | null
  ordinationDate: string | null
  ordinationParish: string | null
  ordinationBishop: string | null
  ordinationPlace: string | null
  ordinationWitness1: string | null
  ordinationWitness2: string | null
  anointingDate: string | null
  anointingPlace: string | null
  anointingParish: string | null
  anointingPastor: string | null
  burialPlace: string | null
  burialRites: string | null
}

/** One row of the education grid as the API returns it. */
export interface ReligiousEducation {
  id: number
  educationLevelId: number
  educationLevelName: string
  educationProgramId: number | null
  educationProgramName: string | null
  institution: string
  yearOfPassing: number
  notes: string | null
}

/** One row of the formation grid as the API returns it. */
export interface ReligiousFormation {
  id: number
  formationStageId: number
  formationStageName: string
  institution: string
  headOfInstitution: string
  dateFrom: string
  dateTo: string
  place: string | null
}

/** The answer of `GetPerson`. */
export interface ReligiousPersonDetail {
  person: ReligiousPerson
  sacrament: ReligiousSacrament
  educations: ReligiousEducation[]
  formations: ReligiousFormation[]
}

/** An id and a name of a lookup list. */
export interface ReligiousLookup {
  id: number
  name: string
}

/** The lists of the form (`GetPersonOptions`); the parishes and mission parishes are those of the user's scope. */
export interface ReligiousPersonOptions {
  prefixes: ReligiousLookup[]
  bloodGroups: (ReligiousLookup & { code: string })[]
  designations: ReligiousLookup[]
  formationStages: ReligiousLookup[]
  educationLevels: ReligiousLookup[]
  programs: (ReligiousLookup & { educationLevelId: number })[]
  parishes: ReligiousLookup[]
  missionParishes: (ReligiousLookup & { mainParishId: number })[]
  countries: { countryId: number; countryName: string; hasStates: boolean }[]
  states: { stateId: number; countryId: number; stateName: string }[]
}

/** One education row of the form: the ids as the selects hold them and the names the grid shows. */
export interface ReligiousEducationFormRow {
  educationLevelId: string
  educationLevelName: string
  educationProgramId: string
  educationProgramName: string
  institution: string
  yearOfPassing: string
  notes: string
}

/** One formation row of the form: the stage as the select holds it, its name for the grid and the dates `yyyy-MM-dd`. */
export interface ReligiousFormationFormRow {
  formationStageId: string
  formationStageName: string
  institution: string
  headOfInstitution: string
  dateFrom: string
  dateTo: string
  place: string
}

/** The sacrament fields of the form (dates `yyyy-MM-dd`, texts; empty when not known). */
export type ReligiousSacramentFormValues = { [K in keyof ReligiousSacrament]: string }

/** The values of the person form: the selects hold ids as text, the dates `yyyy-MM-dd`, the grids their rows. */
export interface ReligiousPersonFormValues extends ReligiousSacramentFormValues {
  parishId: string
  missionParishId: string
  prefixId: string
  firstName: string
  middleName: string
  lastName: string
  dateOfBirth: string
  bloodGroupId: string
  designationId: string
  consecrators: string
  mobile: string
  email: string
  fax: string
  addressLine1: string
  addressLine2: string
  city: string
  stateId: string
  countryId: string
  zipCode: string
  isMailingSameAsPhysical: boolean
  mailingAddressLine1: string
  mailingAddressLine2: string
  mailingCity: string
  mailingStateId: string
  mailingCountryId: string
  mailingZipCode: string
  mailingFax: string
  notes: string
  hasPortalAccess: boolean
  loginEmail: string
  password: string
  confirmPassword: string
  isActive: boolean
  isLocked: boolean
  educations: ReligiousEducationFormRow[]
  formations: ReligiousFormationFormRow[]
}

/** One education row of the JSON body. */
export interface ReligiousEducationInput {
  educationLevelId: number
  educationProgramId?: number
  institution: string
  yearOfPassing: number
  notes?: string
}

/** One formation row of the JSON body. */
export interface ReligiousFormationInput {
  formationStageId: number
  institution: string
  headOfInstitution: string
  dateFrom: string
  dateTo: string
  place?: string
}

/** The JSON body of `SavePerson` (`ReligiousPersonDTO`); the type comes from the page, the diocese from the token. */
export interface ReligiousPersonInput extends Partial<Record<keyof ReligiousSacrament, string>> {
  parishId?: number
  missionParishId?: number
  prefixId?: number
  firstName: string
  middleName?: string
  lastName: string
  dateOfBirth: string
  bloodGroupId?: number
  designationId: number
  consecrators?: string
  mobile: string
  email: string
  addressLine1: string
  addressLine2?: string
  city: string
  stateId?: number
  zipCode: string
  countryId: number
  fax?: string
  isMailingSameAsPhysical: boolean
  mailingAddressLine1?: string
  mailingAddressLine2?: string
  mailingCity?: string
  mailingStateId?: number
  mailingZipCode?: string
  mailingCountryId?: number
  mailingFax?: string
  notes?: string
  hasPortalAccess: boolean
  loginEmail?: string
  password?: string
  confirmPassword?: string
  isActive: boolean
  isLocked: boolean
  educations: ReligiousEducationInput[]
  formations: ReligiousFormationInput[]
}

/** The JSON body of `UpdatePerson` (`ReligiousPersonUpdateDTO`); an empty password keeps the current one. */
export interface ReligiousPersonUpdateInput extends ReligiousPersonInput {
  id: number
}
