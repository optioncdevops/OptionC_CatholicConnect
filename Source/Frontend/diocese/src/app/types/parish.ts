import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { LookupOption, StateOption } from './diocese'

/** A parish as the list shows it (`ParishBaseResult`). */
export interface ParishSummary {
  id: number
  code: string
  name: string
  patron: string
  vicariateId: number | null
  vicariateName: string | null
  establishedOn: string
  pastorId: number | null
  pastorName: string | null
  city: string
  mobile: string
}

/** A parish with every field of the edit form (`ParishResult`). */
export interface Parish extends ParishSummary {
  startedOn: string
  addressLine1: string
  addressLine2: string | null
  stateId: number
  stateName: string
  zipCode: string
  countryId: number
  countryName: string
  landline: string | null
  email: string
  website: string | null
  landmark: string | null
  history: string | null
  notes: string | null
}

/** A mission parish of a parish, as the parish edit and profile pages list them (`MissionParishLinkResult`). */
export interface MissionParishLink {
  id: number
  code: string
  name: string
  patron: string
  city: string
}

/** The gender of the parish administrator (`Gender`: 0 Male, 1 Female). */
export type Gender = 0 | 1

/** The login of the parish administrator (`ParishAdministratorResult`); the password is never sent by the API. */
export interface ParishAdministrator {
  firstName: string
  lastName: string | null
  gender: Gender | null
  email: string
}

/** The clergy role ids of `dbo.Role`. */
export const CLERGY_ROLE = { associatePastor: 11, assistantPastor: 12 } as const

/** An associate (role 11) or assistant (role 12) pastor of the parish (`ParishClergyResult`). */
export interface ParishClergyMember {
  userId: number
  name: string
  roleId: number
}

/** One parish with its mission parishes, administrator and clergy (`ParishDetailResult`, one call). */
export interface ParishDetail {
  parish: Parish
  missionParishes: MissionParishLink[]
  administrator: ParishAdministrator | null
  clergy: ParishClergyMember[]
}

/** The lists of the parish form (`ParishOptionsResult`) and whether the server generates the Id. */
export interface ParishOptions {
  isAutoCode: boolean
  prefix: string | null
  vicariates: LookupOption[]
  /** Pastors without a parish: the choices for the pastor of a new parish. */
  freePastors: LookupOption[]
  /** Every active priest: the choices for associate and assistant pastors. */
  clergy: LookupOption[]
  countries: LookupOption[]
  states: StateOption[]
}

/** The address and contact fields a parish and a mission parish share (`ParishPlaceBaseDTO`). */
export interface ParishPlaceInput {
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
}

/**
 * What the parish form sends (`ParishDTO` on an add, `ParishUpdateDTO` on an update). The code and the clergy only on an add; the
 * administrator password is required on an add and, on an update, sent only when a new one is typed.
 */
export interface ParishInput extends ParishPlaceInput {
  vicariateId: number | null
  landmark: string | null
  adminFirstName: string
  adminLastName: string
  adminGender: Gender
  adminEmail: string
  adminPassword: string | null
  adminConfirmPassword: string | null
  code?: string | null
  pastorId?: number | null
  associatePastorIds?: number[]
  assistantPastorIds?: number[]
}

/** The list query of the parish list (`ParishQueryDTO`): the shared paging plus an optional vicariate. */
export interface ParishQuery extends PageQuery {
  vicariateId?: number
}
