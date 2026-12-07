import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the register (`GetBaptisms`): the page, the search, the sort (`code`, `name`, `baptismName`, `ministerName`, `baptismDate`) and the date range. */
export interface BaptismQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** One row of the register (`BaptismListResult`). */
export interface BaptismRow {
  id: number
  code: string
  memberId: number | null
  familyName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  baptismName: string
  baptismDate: string
  godfatherName: string | null
  godmotherName: string | null
  ministerName: string
}

/** One entry read whole (`BaptismResult`). */
export interface Baptism extends BaptismRow {
  memberCode: string | null
  gender: number
  dateOfBirth: string | null
  placeOfBirth: string | null
  fatherName: string
  motherName: string
  place: string
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  notations: string | null
  remarks: string | null
}

/** The defaults of the form (`GetBaptismOptions`). */
export interface BaptismOptions {
  isAutomaticCode: boolean
  codePrefix: string | null
  parishName: string
  pastorName: string | null
}

/** One member of the picker (`PersonSearchResult`; the detail is the member code). */
export interface MemberOption {
  id: number
  name: string
  detail: string | null
}

/** The member a form is prefilled from (`SacramentMemberResult`). */
export interface SacramentMember {
  id: number
  code: string
  firstName: string
  middleName: string | null
  lastName: string
  gender: number
  dateOfBirth: string
  familyName: string
  baptismId: number | null
  baptismDate: string | null
}

/** The parish header of a certificate (`CertificateParishResult`; the logo is base64). */
export interface CertificateParish {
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

/** The data of a baptism certificate (`SacramentCertificateResult<BaptismResult>`). */
export interface BaptismCertificate {
  entry: Baptism
  parish: CertificateParish
  issuedOn: string
}

/** The values of the form: the member and gender as text, the dates `yyyy-MM-dd`. */
export interface BaptismFormValues {
  memberId: string
  code: string
  firstName: string
  middleName: string
  lastName: string
  gender: string
  dateOfBirth: string
  placeOfBirth: string
  fatherName: string
  motherName: string
  baptismName: string
  baptismDate: string
  place: string
  ministerName: string
  godfatherName: string
  godmotherName: string
  bookNumber: string
  bookPage: string
  entryNumber: string
  notations: string
  remarks: string
}

/** The JSON body of `SaveBaptism` (`BaptismDTO`); the parish comes from the token. */
export interface BaptismInput {
  memberId?: number
  code?: string
  firstName: string
  middleName?: string
  lastName: string
  gender: number
  dateOfBirth?: string
  placeOfBirth?: string
  fatherName: string
  motherName: string
  baptismName: string
  baptismDate: string
  place: string
  ministerName: string
  godfatherName?: string
  godmotherName?: string
  bookNumber?: string
  bookPage?: string
  entryNumber?: string
  notations?: string
  remarks?: string
}

/** The JSON body of `UpdateBaptism` (`BaptismUpdateDTO`); the code never changes. */
export interface BaptismUpdateInput extends BaptismInput {
  id: number
}
