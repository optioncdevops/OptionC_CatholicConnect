import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * The parish of the signed-in user (`ParishProfile/GetParishProfile`, `parish`): the details with the names of the diocese, vicariate, parish priest (`pastorId`, `pastorName`),
 * state and country, whether a logo is stored (fetched through `GetParishLogo`). The code never changes.
 */
export interface ParishProfile {
  id: number
  code: string
  name: string
  patron: string
  dioceseId: number
  dioceseName: string
  vicariateId: number | null
  vicariateName: string | null
  pastorId: number | null
  pastorName: string | null
  startedOn: string
  establishedOn: string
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
  landmark: string | null
  history: string | null
  notes: string | null
  hasLogo: boolean
}

/**
 * One member of the parish clergy (`ParishProfile/GetParishProfile`, `clergy`): the parish priest first (role 6, `isParishPriest`, role name "Parish Priest"),
 * then the pastors (6), the associate (11) and the assistant (12) pastors.
 */
export interface ParishClergyMember {
  userId: number
  name: string
  email: string
  roleId: number
  roleName: string
  isParishPriest: boolean
}

/** One opening period of the parish office (`officeTimings`, script 888; kept on Worship Settings): the week day (1 Monday to 7 Sunday) with its name, the times as `HH:mm:ss`. */
export interface ParishOfficeTiming {
  dayId: number
  dayName: string
  opensAt: string
  closesAt: string
}

/** One week day of the Office Timings section: the day and its opening hours ("09:00 - 12:30, 15:00 - 18:00", or "Closed"). */
export interface ParishOfficeDay {
  dayId: number
  dayName: string
  hours: string
}

/**
 * One time of the parish mass schedule (`massSchedule`, script 890; kept on Mass Schedule): a recurring schedule names its days (`days`, "Sunday, Monday"), a
 * dated one its date (`scheduleDate`, from today on); the start time as `HH:mm:ss`.
 */
export interface ParishMassTime {
  id: number
  typeId: number
  typeName: string
  days: string | null
  scheduleDate: string | null
  description: string | null
  startsAt: string
  placeName: string
  languageName: string
  note: string | null
}

/** The kind of a parish ministry (`Parish.vw_Ministry`): 1 association, 2 council, 4 community. */
export type ParishMinistryKind = 1 | 2 | 4

/** One active ministry of the parish (`ministries`, script 890): the id is unique within its kind only. */
export interface ParishMinistry {
  id: number
  kind: ParishMinistryKind
  name: string
}

/** One active staff member of the parish (`staff`, script 890): the primary role as the designation and the contact e-mail (never the sign-in e-mail). */
export interface ParishStaffMember {
  id: number
  name: string
  designation: string | null
  email: string | null
}

/**
 * The answer of `ParishProfile/GetParishProfile`: the parish, its clergy, its office timings, its mass schedule, its ministries, its staff and the pastor message in one call (the
 * API's mission parishes are not shown).
 */
export interface ParishProfileDetail {
  parish: ParishProfile
  clergy: ParishClergyMember[]
  /** The office periods by day and time; absent from an API older than script 888, which the page shows as no office timings. */
  officeTimings?: ParishOfficeTiming[]
  /** The mass times; absent from an API older than script 890, which the page shows as no mass times. */
  massSchedule?: ParishMassTime[]
  /** The active ministries; absent from an API older than script 890. */
  ministries?: ParishMinistry[]
  /** The active staff; absent from an API older than script 890. */
  staff?: ParishStaffMember[]
  /** The pastor message (script 893), null when none is saved; absent from an API older than script 893, which the page shows as no message. */
  pastorMessage?: ParishPastorMessage | null
}

/**
 * The pastor message of the parish (`ParishProfile/GetParishProfile`, `pastorMessage`, script 893; kept on the Pastor Message page, feature 91): the plain text and
 * when it was last saved.
 */
export interface ParishPastorMessage {
  message: string
  changedAt: string | null
}

/** An entry of the Vicariate, Parish Priest, Pastors and clergy selects (`ParishProfile/GetParishOptions`). */
export interface LookupOption {
  id: number
  name: string
}

/** A country of the edit form (`ParishProfile/GetParishOptions`); `hasStates` says a state is required. */
export interface CountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the edit form with its country (`ParishProfile/GetParishOptions`). */
export interface StateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The lists of the edit form in one call: the vicariates of the diocese, the free pastors (the Parish Priest and the Pastors selects), the clergy candidates, the countries and the states. */
export interface ParishProfileOptions {
  vicariates: LookupOption[]
  pastors: LookupOption[]
  clergy: LookupOption[]
  countries: CountryOption[]
  states: StateOption[]
}

/**
 * The multipart body of `ParishProfile/UpdateParishProfile`: the place fields, the vicariate, the parish priest (`pastorId`) and clergy, the landmark and the logo
 * (a new file, or `removeLogo` to drop the stored one). The parish, its code and its diocese are never sent: the API knows them.
 */
export interface ParishProfileUpdateInput {
  name: string
  patron: string
  startedOn: string
  establishedOn: string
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
  landmark?: string
  history?: string
  notes?: string
  vicariateId?: number
  pastorId?: number
  pastorIds: number[]
  associatePastorIds: number[]
  assistantPastorIds: number[]
  logo?: File
  removeLogo: boolean
}

/** The values of the edit form: every text as text, the dates as `yyyy-MM-dd`, the selects as id text (empty when none), the clergy as id texts, the logo as the chosen files (at most one). */
export interface ParishProfileFormValues {
  name: string
  patron: string
  startedOn: string
  establishedOn: string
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
  landmark: string
  history: string
  notes: string
  vicariateId: string
  pastorId: string
  pastorIds: string[]
  associatePastorIds: string[]
  assistantPastorIds: string[]
  logo: File[]
  removeLogo: boolean
}

/** The cluster the parish belongs to (`ParishClusterResult`); clusters are kept by the Diocese portal. */
export interface ParishCluster {
  id: number
  code: string
  name: string
  mainParishId: number
  mainParishName: string
}

/** A parish of the cluster (`ParishClusterParishResult`): the main parish first. */
export interface ParishClusterParish {
  parishId: number
  parishName: string
  city: string | null
  isMainParish: boolean
}

/** A priest serving the cluster now (`ParishClusterClergyResult`). */
export interface ParishClusterClergy {
  userId: number
  name: string
  roleId: number
  roleName: string
  dateFrom: string
}

/** The read-only Cluster card of the Parish page (`ParishClusterDetailResult`): `cluster` is null and the lists empty when the parish is in no cluster. */
export interface ParishClusterDetail {
  cluster: ParishCluster | null
  parishes: ParishClusterParish[]
  clergy: ParishClusterClergy[]
}

/** The query of the Pastor History grid (`ParishProfile/GetPastorHistory`); the sort keys the API whitelists are `pastor`, `role`, `dateFrom` and `dateTo`. */
export type PastorHistoryQuery = PageQuery

/** One posting of a priest to the parish (`PastorHistoryResult`): the priest, the role and the dates; `dateTo` is null while the priest still serves. The current priest without a posting has id 0 and no `dateFrom`. */
export interface PastorHistoryRow {
  id: number
  userId: number
  name: string
  roleName: string
  dateFrom: string | null
  dateTo: string | null
}
