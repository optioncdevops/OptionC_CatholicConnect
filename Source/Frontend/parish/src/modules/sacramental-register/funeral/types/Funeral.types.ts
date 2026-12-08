import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the register (`GetFunerals`): the page, the search, the sort (`code`, `name`, `ministerName`, `deathDate`, `burialDate`) and the range of the date of death. */
export interface FuneralQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** One row of the register (`FuneralListResult`). */
export interface FuneralRow {
  id: number
  code: string
  memberId: number | null
  familyName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  dateOfDeath: string
  placeOfDeath: string
  burialDate: string
  ministerName: string
}

/** One entry read whole (`FuneralResult`; the place is the place of the funeral). */
export interface Funeral extends FuneralRow {
  memberCode: string | null
  causeOfDeath: string | null
  spouseName: string | null
  place: string
  burialPlace: string | null
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  notations: string | null
  remarks: string | null
}

/** The defaults of the form (`GetFuneralOptions`). */
export interface FuneralOptions {
  isAutomaticCode: boolean
  codePrefix: string | null
  parishName: string
  pastorName: string | null
}

/** One member of the picker (`PersonSearchResult`; the detail is the member code). */
export interface FuneralMemberOption {
  id: number
  name: string
  detail: string | null
}

/** The member the form is prefilled from (`SacramentMemberResult`; the names only are used). */
export interface FuneralMember {
  id: number
  code: string
  firstName: string
  middleName: string | null
  lastName: string
  familyName: string
}

/** The parish header of a certificate (`CertificateParishResult`; the logo is base64). */
export interface FuneralCertificateParish {
  parishName: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateName: string | null
  zipCode: string
  countryName: string | null
  dioceseName: string
  pastorName: string | null
  logo: string | null
  logoContentType: string | null
  /** The parish priest's stored signature as base64 (printed above the Parish Priest line), or null when he has none. */
  pastorSignature: string | null
  pastorSignatureContentType: string | null
}

/** The data of a death and burial certificate (`SacramentCertificateResult<FuneralResult>`). */
export interface FuneralCertificate {
  entry: Funeral
  parish: FuneralCertificateParish
  issuedOn: string
}

/** The values of the form: the member as text, the dates `yyyy-MM-dd`. */
export interface FuneralFormValues {
  memberId: string
  code: string
  firstName: string
  middleName: string
  lastName: string
  dateOfDeath: string
  placeOfDeath: string
  causeOfDeath: string
  spouseName: string
  place: string
  burialDate: string
  burialPlace: string
  ministerName: string
  bookNumber: string
  bookPage: string
  entryNumber: string
  notations: string
  remarks: string
}

/** The JSON body of `SaveFuneral` (`FuneralDTO`); the parish comes from the token. */
export interface FuneralInput {
  memberId?: number
  code?: string
  firstName: string
  middleName?: string
  lastName: string
  dateOfDeath: string
  placeOfDeath: string
  causeOfDeath?: string
  spouseName?: string
  place: string
  burialDate: string
  burialPlace?: string
  ministerName: string
  bookNumber?: string
  bookPage?: string
  entryNumber?: string
  notations?: string
  remarks?: string
}

/** The JSON body of `UpdateFuneral` (`FuneralUpdateDTO`); the code never changes. */
export interface FuneralUpdateInput extends FuneralInput {
  id: number
}
