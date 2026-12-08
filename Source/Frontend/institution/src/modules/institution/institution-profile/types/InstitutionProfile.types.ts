/**
 * The institution of the session (`Institution/GetInstitutionProfile`, `institution`): the owner fields, read only in the portal (IN22), with their names, and the
 * institution's own fields. `hasLogo` says whether `GetInstitutionLogo` has an image.
 */
export interface InstitutionProfile {
  id: number
  name: string
  code: string | null
  institutionTypeId: number
  institutionTypeName: string
  sponsorKind: number
  ownerName: string
  dioceseId: number
  dioceseName: string
  locatedInParishId: number | null
  locatedInParishName: string | null
  catholicRecognitionOn: string | null
  establishedOn: string | null
  closedOn: string | null
  isActive: boolean
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string | null
  countryId: number | null
  countryName: string | null
  phone: string | null
  email: string | null
  website: string | null
  motto: string | null
  vision: string | null
  mission: string | null
  hasLogo: boolean
}

/** An open supporting parish of the institution (read only). */
export interface SupportingParish {
  parishId: number
  parishName: string
  startedOn: string
}

/** The answer of `Institution/GetInstitutionProfile`. */
export interface InstitutionProfileDetail {
  institution: InstitutionProfile
  supportingParishes: SupportingParish[]
}

/** A country of the form; `hasStates` says a state is required. */
export interface CountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the form with its country. */
export interface StateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The answer of `Institution/GetInstitutionOptions`. */
export interface InstitutionProfileOptions {
  countries: CountryOption[]
  states: StateOption[]
}

/** The values of the Institution Profile form (texts and select values as strings, the chosen logo file). */
export interface InstitutionProfileFormValues {
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  phone: string
  email: string
  website: string
  motto: string
  vision: string
  mission: string
  logo: File[]
  removeLogo: boolean
}

/** The multipart body of `Institution/UpdateInstitutionProfile` (a field left `undefined` is not sent and is saved empty). */
export interface InstitutionProfileInput {
  addressLine1?: string
  addressLine2?: string
  city?: string
  stateId?: number
  zipCode?: string
  countryId?: number
  phone?: string
  email?: string
  website?: string
  motto?: string
  vision?: string
  mission?: string
  logo?: File
  removeLogo: boolean
}
