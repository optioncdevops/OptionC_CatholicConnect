/** A pastor as the list shows it (`GetPriests`): the person, the current parish and the e-mail and phone columns. */
export interface PriestSummary {
  id: number
  firstName: string
  lastName: string | null
  parishName: string | null
  roleName: string
  /** He is the parish priest of the parish he serves: the role is shown as "Parish Priest". */
  isParishPriest: boolean
  designationName: string | null
  contactEmail: string | null
  email: string
  mobile: string | null
  /** The person is a parish pastor or clergy member or a vicar: the API refuses a delete. */
  isReferred: boolean
  /** The men's congregation of the pastor's membership (list only), or `null` for a diocesan priest. */
  congregationName: string | null
  congregationAbbreviation: string | null
}

/** The profile and account of one pastor (`GetPriest`, the `priest` part): the list columns plus every field of the form. The password is never sent. */
export interface Priest extends PriestSummary {
  roleId: number
  isActive: boolean
  isLocked: boolean
  hasPortalAccess: boolean
  parishId: number | null
  prefixId: number | null
  middleName: string | null
  birthDate: string | null
  bloodGroupId: number | null
  designationId: number | null
  consecrators: string | null
  missionParishId: number | null
  missionParishName: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  mailingSameAsAddress: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  notes: string | null
  hasPhoto: boolean
  hasSignature: boolean
}

/** The five sacrament blocks, as the API stores and returns them (every value is optional; the dates are ISO text). */
export interface PriestSacrament {
  baptismDate: string | null
  baptismGodFather: string | null
  baptismGodMother: string | null
  baptismParish: string | null
  baptismPastor: string | null
  baptismPlace: string | null
  eucharistDate: string | null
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
  anointingDate: string | null
  anointingPlace: string | null
  anointingParish: string | null
  anointingPastor: string | null
  burialPlace: string | null
  burialRites: string | null
}

/** One row of the Education tab as the API returns it. */
export interface PriestEducation {
  id: number
  educationLevelId: number
  educationLevelName: string
  educationProgramId: number | null
  educationProgramName: string | null
  institution: string
  yearOfPassing: number
  notes: string | null
}

/** One row of the Formation tab as the API returns it. */
export interface PriestFormation {
  id: number
  formationStageId: number
  formationStageName: string
  institution: string
  dateFrom: string
  dateTo: string
  place: string | null
  head: string
}

/** One posting of the History tab (read only); `experienceText` is computed by the API ("2 Years 3 Months 1 Day"). */
export interface PriestHistory {
  id: number
  parishId: number
  parishName: string
  roleId: number
  roleName: string
  /** The posting was as parish priest: the role is shown as "Parish Priest". */
  isParishPriest: boolean
  dateFrom: string
  dateTo: string | null
  /** The cluster the posting serves (a Pastor Transfer to a cluster), or null. */
  clusterId: number | null
  clusterName: string | null
  experienceText: string
}

/** One pastor with the lists of its tabs (`GetPriest`). */
export interface PriestDetail {
  priest: Priest
  sacrament: PriestSacrament | null
  education: PriestEducation[]
  formation: PriestFormation[]
  history: PriestHistory[]
}

/** A form list entry: an id and a name. */
export interface PriestLookup {
  id: number
  name: string
}

/** An education level; `hasPrograms` says whether a program is asked for with it. */
export interface PriestEducationLevelOption extends PriestLookup {
  hasPrograms: boolean
}

/** An education program with the level it belongs to. */
export interface PriestEducationProgramOption extends PriestLookup {
  educationLevelId: number
}

/** A parish option: the name and the city. */
export interface PriestParishOption extends PriestLookup {
  city: string
}

/** A mission parish option, with the parish it belongs to. */
export interface PriestMissionParishOption extends PriestParishOption {
  parishId: number
}

/** A state option, with its country. */
export interface PriestStateOption extends PriestLookup {
  countryId: number
}

/** The lists of the pastor form (`GetPriestOptions`). */
export interface PriestOptions {
  bloodGroups: PriestLookup[]
  prefixes: PriestLookup[]
  designations: PriestLookup[]
  educationLevels: PriestEducationLevelOption[]
  educationPrograms: PriestEducationProgramOption[]
  formationStages: PriestLookup[]
  parishes: PriestParishOption[]
  missionParishes: PriestMissionParishOption[]
  countries: PriestLookup[]
  states: PriestStateOption[]
  roles: PriestLookup[]
}

/** The list query: the paging contract of the API (rule F-14). */
export interface PriestQuery {
  pageNumber: number
  pageSize: number
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** An education row of the form (every value is text so a select and a text box can hold it); a new row has no `key` from the API. */
export interface PriestEducationRow {
  key: string
  educationLevelId: string
  educationLevelName: string
  educationProgramId: string
  educationProgramName: string
  institution: string
  yearOfPassing: string
  notes: string
}

/** A formation row of the form. */
export interface PriestFormationRow {
  key: string
  formationStageId: string
  formationStageName: string
  institution: string
  dateFrom: string
  dateTo: string
  place: string
  head: string
}

/** The sacraments of the form: dates as `yyyy-MM-dd` text and texts, empty when not given. */
export type PriestSacramentValues = { [Key in keyof PriestSacrament]: string }

/** Every field of the add and edit form (text, booleans and the two row lists). */
export interface PriestFormValues {
  roleId: string
  parishId: string
  /** On an add of a Pastor with a parish: he becomes its parish priest (on) or one of its pastors (off). */
  isParishPriest: boolean
  prefixId: string
  firstName: string
  middleName: string
  lastName: string
  birthDate: string
  bloodGroupId: string
  designationId: string
  consecrators: string
  missionParishId: string
  mobile: string
  contactEmail: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  mailingSameAsAddress: boolean
  mailingAddressLine1: string
  mailingAddressLine2: string
  mailingCity: string
  mailingCountryId: string
  mailingStateId: string
  mailingZipCode: string
  hasPortalAccess: boolean
  loginEmail: string
  password: string
  confirmPassword: string
  isLocked: boolean
  isActive: boolean
  notes: string
  sacrament: PriestSacramentValues
  education: PriestEducationRow[]
  formation: PriestFormationRow[]
}

/** The body of an add (`role` and `parish` included) or update call; the password only when typed. */
export interface PriestInput {
  roleId?: number
  parishId?: number | null
  isParishPriest?: boolean
  firstName: string
  lastName: string
  prefixId: number | null
  middleName: string | null
  birthDate: string
  bloodGroupId: number | null
  designationId: number | null
  contactEmail: string
  mobile: string
  consecrators: string | null
  missionParishId: number | null
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  zipCode: string
  countryId: number | null
  mailingSameAsAddress: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  notes: string | null
  hasPortalAccess: boolean
  loginEmail: string | null
  password: string | null
  confirmPassword: string | null
  isLocked: boolean
  isActive: boolean
  sacrament: Partial<Record<keyof PriestSacrament, string | null>>
  education: { educationLevelId: number; educationProgramId: number | null; institution: string; yearOfPassing: number; notes: string | null }[]
  formation: { formationStageId: number; institution: string; dateFrom: string; dateTo: string; place: string | null; head: string }[]
}
