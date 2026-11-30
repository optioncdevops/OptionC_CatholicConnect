import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One entry of a form list (a parish, a country), as the Diocese API sends it (`LookupResult`); a parish reads "Name (City)". */
export interface MissionParishLookup {
  id: number
  name: string
}

/** A state with the country it belongs to (`StateLookupResult`). */
export interface MissionParishStateOption extends MissionParishLookup {
  countryId: number
}

/** A mission parish as the list shows it (`MissionParishBaseResult`). */
export interface MissionParishSummary {
  id: number
  code: string
  name: string
  mainParishId: number
  mainParishName: string
  patron: string
  establishedOn: string
  mobile: string
}

/** A mission parish with every field of the edit form (`MissionParishResult`). */
export interface MissionParish extends MissionParishSummary {
  startedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number
  zipCode: string
  countryId: number
  landline: string | null
  email: string
  website: string | null
  history: string | null
  notes: string | null
}

/** The lists of the mission parish form and list filter (`MissionParishOptionsResult`) and whether the server generates the Id. */
export interface MissionParishOptions {
  isAutoCode: boolean
  prefix: string | null
  parishes: MissionParishLookup[]
  countries: MissionParishLookup[]
  states: MissionParishStateOption[]
}

/** What the mission parish form sends (`MissionParishDTO` / `MissionParishUpdateDTO`); the code only on an add, the id only on an update. */
export interface MissionParishInput {
  name: string
  patron: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number
  zipCode: string
  countryId: number
  mobile: string
  landline: string | null
  email: string
  website: string | null
  history: string | null
  notes: string | null
  mainParishId: number
  code?: string | null
}

/** The list query of the mission parish list (`MissionParishQueryDTO`): the shared paging plus an optional parish. */
export interface MissionParishQuery extends PageQuery {
  mainParishId?: number
}

/** The values of the mission parish form: every field is text (ids as text for the selects), dates are `yyyy-MM-dd`. */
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
  mainParishId: string
}
