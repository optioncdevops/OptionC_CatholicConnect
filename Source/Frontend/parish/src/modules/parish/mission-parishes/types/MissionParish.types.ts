import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of the mission parish grid (`MissionParish/GetMissionParishes`). */
export interface MissionParishRow {
  id: number
  code: string
  name: string
  patron: string
  establishedOn: string
  city: string
  mobile: string
}

/** One mission parish for the edit form (`MissionParish/GetMissionParish`): the grid columns plus the rest of the place fields. */
export interface MissionParish extends MissionParishRow {
  startedOn: string
  addressLine1: string
  addressLine2: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string
  countryId: number
  countryName: string
  landline: string | null
  email: string
  website: string | null
  history: string | null
  notes: string | null
}

/** A country of the form (`MissionParish/GetMissionParishOptions`); `hasStates` says a state is required. */
export interface CountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the form with its country (`MissionParish/GetMissionParishOptions`). */
export interface StateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The code setting of the diocese and the defaults of a new form (`MissionParish/GetMissionParishOptions`, `setting`): with automatic codes the Id field is hidden on an add. */
export interface MissionParishSetting {
  isAutoCode: boolean
  prefix: string | null
  mainParishCountryId: number
  mainParishStateId: number | null
}

/** The answer of `MissionParish/GetMissionParishOptions`: the countries, the states and the setting in one call. */
export interface MissionParishOptions {
  countries: CountryOption[]
  states: StateOption[]
  setting: MissionParishSetting
}

/** The query of the grid: the shared paging, search (prefix of the name or code) and sort (`code`, `name`, `patron`, `establishedOn`, `city`). */
export type MissionParishQuery = PageQuery

/** The body of `MissionParish/SaveMissionParish`: the place fields and, when the diocese does not generate codes, the code. The API knows the main parish. */
export interface MissionParishInput {
  code?: string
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
  history?: string
  notes?: string
}

/** The body of `MissionParish/UpdateMissionParish`: the place fields plus the id (the code never changes). */
export interface MissionParishUpdateInput extends Omit<MissionParishInput, 'code'> {
  id: number
}

/** The values of the add and edit form: every text as text, the dates as `yyyy-MM-dd`, the selects as id text (empty when none). */
export interface MissionParishFormValues {
  code: string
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
  history: string
  notes: string
}
