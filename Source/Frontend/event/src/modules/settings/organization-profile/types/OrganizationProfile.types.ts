import type { CurrencyRow } from '@modules/event-context'

/** The organization profile of the signed-in user's parish (`OrganizationProfile/GetOrganizationProfile`): the stored row, or one pre-filled from the parish when none is stored yet. */
export interface OrganizationProfileDetail {
  organizationName: string
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  phone: string | null
  email: string | null
  webAddress: string | null
  twitter: string | null
  facebook: string | null
  industryId: number | null
  businessTypeId: number | null
  /** The default currency of the organization: the saved choice, else the currency of its country, else USD. */
  currencyCode: string
}

/** The body of the save (`OrganizationProfile/SaveOrganizationProfile`). The parish and the user are never sent: the API takes them from the token. An empty optional text is sent as `null`. */
export interface OrganizationProfileInput {
  organizationName: string
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number
  phone: string
  email: string
  webAddress: string | null
  twitter: string | null
  facebook: string | null
  industryId: number | null
  businessTypeId: number | null
  currencyCode: string | null
}

/** A country of the select (`OrganizationProfile/GetOrganizationProfileOptions`). */
export interface ProfileCountry {
  id: number
  name: string
  /** True when the country has states: the State select shows and is required. */
  hasStates: boolean
}

/** A state of the chosen country. */
export interface ProfileState {
  id: number
  name: string
}

/** An industry or a business type of the form (`OrganizationProfile/GetOrganizationProfileOptions`). */
export interface ProfileLookup {
  id: number
  name: string
}

/** The lists of the form: every country, the states of the country asked for, the industries and the business types. */
export interface OrganizationProfileOptions {
  countries: ProfileCountry[]
  states: ProfileState[]
  industries: ProfileLookup[]
  businessTypes: ProfileLookup[]
  currencies: CurrencyRow[]
}

/** The values of the form. Selects hold the id as text. */
export interface OrganizationProfileFormValues {
  organizationName: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  phone: string
  email: string
  webAddress: string
  twitter: string
  facebook: string
  industryId: string
  businessTypeId: string
  currencyCode: string
}
