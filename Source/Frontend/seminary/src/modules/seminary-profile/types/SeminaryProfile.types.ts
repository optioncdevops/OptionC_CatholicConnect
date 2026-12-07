/** The seminary the signed-in person works in (Seminary API `SeminaryProfile/GetProfile`; the token names the seminary). Dates are ISO text. */
export interface SeminaryProfile {
  id: number
  name: string
  abbreviation: string | null
  /** 1 Minor Seminary, 2 Major Seminary, 3 Religious Seminary. */
  seminaryType: number
  /** 1 Diocese, 2 Congregation. */
  ownerType: number
  ownerName: string
  ownerProvinceName: string | null
  locatedInDioceseName: string | null
  establishedOn: string | null
  /** When the record was created (Seminary.Seminary.CreatedAt, UTC), shown as Created On. */
  createdOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string
  county: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string | null
  countryId: number
  countryName: string | null
  phone: string | null
  fax: string | null
  email: string
  website: string | null
  academicYearStartMonth: number
  isActive: boolean
  currentAcademicYear: string | null
  stageIds: number[]
}

/** What `SeminaryProfile/UpdateProfile` takes (`SeminaryProfileDTO`); the owner's fields are never sent. */
export interface SeminaryProfileInput {
  name: string
  abbreviation: string | null
  seminaryType: number
  stageIds: number[]
  establishedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string
  county: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number
  phone: string | null
  fax: string | null
  email: string
  website: string | null
  academicYearStartMonth: number
  currentAcademicYear: string
}

/** The form of Seminary Profile: the editable details, plus the owner's fields, the state and the country shown locked. */
export interface SeminaryProfileValues {
  name: string
  /** The seminary type id as text. */
  type: string
  /** The PPF stage ids offered, as text. */
  stagesOffered: string[]
  address: string
  city: string
  state: string
  country: string
  /** The zip code (US format for the United States). */
  zipCode: string
  /** The country id as text (not shown; it decides the zip code rule). */
  countryId: string
  phone: string
  fax: string
  email: string
  website: string
  academicYear: string
  ownerType: string
  owner: string
  province: string
  locatedIn: string
  status: string
}
