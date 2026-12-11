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

/** The answer of `ParishProfile/GetParishProfile`: the parish and its clergy in one call (the API's mission parishes are not shown). */
export interface ParishProfileDetail {
  parish: ParishProfile
  clergy: ParishClergyMember[]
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

/** One posting of a priest to the parish (`PastorHistoryResult`): the priest, the role of the posting and its dates; `dateTo` is null while the priest still serves. */
export interface PastorHistoryRow {
  id: number
  userId: number
  name: string
  roleName: string
  dateFrom: string
  dateTo: string | null
}
