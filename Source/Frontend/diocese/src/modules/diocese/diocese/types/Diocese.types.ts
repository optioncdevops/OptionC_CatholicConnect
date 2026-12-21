/** One entry of a form list (a person, a country), as the Diocese API sends it (`LookupResult`). */
export interface LookupOption {
  id: number
  name: string
}

/** A state with the country it belongs to (`StateLookupResult`). */
export interface StateOption extends LookupOption {
  countryId: number
}

/** The signed-in user's diocese (`DioceseResult`). Dates are ISO text from the API. */
export interface DioceseProfile {
  id: number
  code: string | null
  name: string
  motto: string | null
  bishopId: number | null
  bishopSecretaryId: number | null
  vicarGeneralId: number | null
  administratorId: number | null
  startedOn: string | null
  establishedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  email: string | null
  mobile: string | null
  /** The country calling code of the landline (`+1`); null for a record saved before the code existed. */
  landlineCountryCode: string | null
  /** The landline: national digits, or the text as it was saved before the number was normalised. */
  phone: string | null
  fax: string | null
  website: string | null
  history: string | null
  notes: string | null
}

/** What the diocese details form sends (`DioceseDTO`): the diocese itself is the user's own, never part of the body. */
export interface DioceseInput {
  name: string
  motto: string | null
  bishopId: number | null
  bishopSecretaryId: number | null
  vicarGeneralId: number | null
  administratorId: number | null
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number
  zipCode: string
  countryId: number
  email: string
  mobile: string
  landlineCountryCode: string | null
  phone: string | null
  fax: string | null
  website: string | null
  history: string | null
  notes: string | null
}

/** The lists of the diocese details form (`DioceseOptionsResult`). */
export interface DioceseOptions {
  bishops: LookupOption[]
  priests: LookupOption[]
  countries: LookupOption[]
  states: StateOption[]
}

/** The values of the diocese details form: every field is text (ids as text for the selects), dates are `yyyy-MM-dd`. */
export interface DioceseFormValues {
  code: string
  name: string
  motto: string
  bishopId: string
  bishopSecretaryId: string
  vicarGeneralId: string
  administratorId: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  email: string
  mobile: string
  landlineCountryCode: string
  phone: string
  fax: string
  website: string
  history: string
  notes: string
}
