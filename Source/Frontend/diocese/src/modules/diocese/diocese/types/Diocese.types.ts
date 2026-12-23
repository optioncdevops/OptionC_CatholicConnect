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
  /** The date the NEW holder took the office (`yyyy-MM-dd`); sent only for an office whose holder changed, else omitted. */
  bishopJoinedOn?: string
  bishopSecretaryJoinedOn?: string
  vicarGeneralJoinedOn?: string
  administratorJoinedOn?: string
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
  /** The date the new holder took the office: asked only for an office whose person changed; empty until then. */
  bishopJoinedOn: string
  bishopSecretaryJoinedOn: string
  vicarGeneralJoinedOn: string
  administratorJoinedOn: string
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

/** One line of the leadership history (`DioceseLeadershipRow`): a current or past holder of one of the four offices. Dates are `yyyy-MM-dd`. */
export interface DioceseLeadershipRow {
  id: number
  roleKind: number
  personId: number | null
  personName: string
  /** Null means the date was not recorded. */
  startDate: string | null
  /** Null for the current holder. */
  endDate: string | null
  notes: string | null
  isCurrent: boolean
}

/** The body of a history add (`roleKind`, both dates) or update (`id`; a current holder sends only the start date and the notes, with the name unchanged and no end date). */
export interface DioceseLeadershipInput {
  id?: number
  roleKind?: number
  personName: string
  startDate: string | null
  endDate: string | null
  notes: string | null
}

/** The values of the leadership history dialog: every field is text, dates are `yyyy-MM-dd`. */
export interface LeadershipFormValues {
  roleKind: string
  personName: string
  startDate: string
  endDate: string
  notes: string
}
