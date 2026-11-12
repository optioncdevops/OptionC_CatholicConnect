/**
 * The parish of the signed-in user (`ParishProfile/GetParishProfile`, `parish`): the details with the names of the diocese, vicariate, pastor,
 * state and country, whether a logo is stored (fetched through `GetParishLogo`) and the number of mission parishes. The code never changes.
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
  missionParishCount: number
}

/** One member of the parish clergy (`ParishProfile/GetParishProfile`, `clergy`): the pastor first (role 6), then the associate (11) and assistant (12) pastors. */
export interface ParishClergyMember {
  userId: number
  name: string
  email: string
  roleId: number
  roleName: string
}

/** One mission parish of the parish as the profile lists it (`ParishProfile/GetParishProfile`, `missionParishes`). */
export interface MissionParishLink {
  id: number
  code: string
  name: string
  patron: string
  city: string
}

/** The answer of `ParishProfile/GetParishProfile`: the parish, its clergy and its mission parishes in one call. */
export interface ParishProfileDetail {
  parish: ParishProfile
  clergy: ParishClergyMember[]
  missionParishes: MissionParishLink[]
}

/** An entry of the Vicariate, Pastor and clergy selects (`ParishProfile/GetParishOptions`). */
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

/** The lists of the edit form in one call: the vicariates of the diocese, the free pastors (plus the current one), the clergy candidates, the countries and the states. */
export interface ParishProfileOptions {
  vicariates: LookupOption[]
  pastors: LookupOption[]
  clergy: LookupOption[]
  countries: CountryOption[]
  states: StateOption[]
}

/**
 * The multipart body of `ParishProfile/UpdateParishProfile`: the place fields, the vicariate, the pastor and clergy, the landmark and the logo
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
  associatePastorIds: string[]
  assistantPastorIds: string[]
  logo: File[]
  removeLogo: boolean
}
