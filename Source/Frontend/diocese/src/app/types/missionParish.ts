import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { LookupOption, StateOption } from './diocese'
import type { ParishPlaceInput } from './parish'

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

/** The lists of the mission parish form and list filter (`MissionParishOptionsResult`); a parish reads "Name (City)". */
export interface MissionParishOptions {
  isAutoCode: boolean
  prefix: string | null
  parishes: LookupOption[]
  countries: LookupOption[]
  states: StateOption[]
}

/** What the mission parish form sends (`MissionParishDTO` / `MissionParishUpdateDTO`); the code only on an add. */
export interface MissionParishInput extends ParishPlaceInput {
  mainParishId: number
  code?: string | null
}

/** The list query of the mission parish list (`MissionParishQueryDTO`): the shared paging plus an optional parish. */
export interface MissionParishQuery extends PageQuery {
  mainParishId?: number
}
