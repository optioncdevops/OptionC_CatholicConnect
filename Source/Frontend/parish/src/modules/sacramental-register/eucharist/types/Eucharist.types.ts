import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the register (`GetEucharists`): the page, the search, the sort (`code`, `name`, `ministerName`, `eucharistDate`) and the date range. */
export interface EucharistQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** One row of the register (`EucharistListResult`). */
export interface EucharistRow {
  id: number
  code: string
  memberId: number | null
  familyName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  eucharistDate: string
  reconciliationDate: string | null
  ministerName: string
}

/** One entry read whole (`EucharistResult`). */
export interface Eucharist extends EucharistRow {
  memberCode: string | null
  fatherName: string | null
  motherName: string | null
  place: string
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  notations: string | null
  remarks: string | null
}

/** The defaults of the form (`GetEucharistOptions`). */
export interface EucharistOptions {
  isAutomaticCode: boolean
  codePrefix: string | null
  parishName: string
  pastorName: string | null
}

/** One member of the picker (`PersonSearchResult`; the detail is the member code). */
export interface EucharistMemberOption {
  id: number
  name: string
  detail: string | null
}

/** The member a form is prefilled from (`SacramentMemberResult`): the names and the baptism (the parents of the baptism entry, the date of the entry or the profile). */
export interface EucharistMember {
  id: number
  code: string
  firstName: string
  middleName: string | null
  lastName: string
  familyName: string
  baptismId: number | null
  baptismDate: string | null
  fatherName: string | null
  motherName: string | null
}

/** The parish header of a certificate (`CertificateParishResult`; the logo is base64). */
export interface EucharistCertificateParish {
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

/** The data of a holy eucharist certificate (`SacramentCertificateResult<EucharistResult>`). */
export interface EucharistCertificate {
  entry: Eucharist
  parish: EucharistCertificateParish
  issuedOn: string
}

/** The values of the form: the member as text, the dates `yyyy-MM-dd`. */
export interface EucharistFormValues {
  memberId: string
  code: string
  firstName: string
  middleName: string
  lastName: string
  fatherName: string
  motherName: string
  eucharistDate: string
  reconciliationDate: string
  place: string
  ministerName: string
  bookNumber: string
  bookPage: string
  entryNumber: string
  notations: string
  remarks: string
}

/** The JSON body of `SaveEucharist` (`EucharistDTO`); the parish comes from the token. */
export interface EucharistInput {
  memberId?: number
  code?: string
  firstName: string
  middleName?: string
  lastName: string
  fatherName?: string
  motherName?: string
  eucharistDate: string
  reconciliationDate?: string
  place: string
  ministerName: string
  bookNumber?: string
  bookPage?: string
  entryNumber?: string
  notations?: string
  remarks?: string
}

/** The JSON body of `UpdateEucharist` (`EucharistUpdateDTO`); the code never changes. */
export interface EucharistUpdateInput extends EucharistInput {
  id: number
}
