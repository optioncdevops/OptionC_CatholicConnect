import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the register (`GetConfirmations`): the page, the search, the sort (`code`, `name`, `confirmationName`, `ministerName`, `confirmationDate`) and the date range. */
export interface ConfirmationQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** One row of the register (`ConfirmationListResult`). */
export interface ConfirmationRow {
  id: number
  code: string
  memberId: number | null
  familyName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  confirmationName: string | null
  confirmationDate: string
  sponsorName: string | null
  ministerName: string
}

/** One entry read whole (`ConfirmationResult`), with the member's baptism that the certificate prints (null for a non-member). */
export interface Confirmation extends ConfirmationRow {
  memberCode: string | null
  fatherName: string | null
  motherName: string | null
  place: string
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  notations: string | null
  remarks: string | null
  baptismName: string | null
  baptismDate: string | null
  baptismPlace: string | null
  baptismParishName: string | null
}

/** The defaults of the form (`GetConfirmationOptions`). */
export interface ConfirmationOptions {
  isAutomaticCode: boolean
  codePrefix: string | null
  parishName: string
  pastorName: string | null
}

/** One member of the picker (`PersonSearchResult`; the detail is the member code). */
export interface ConfirmationMemberOption {
  id: number
  name: string
  detail: string | null
}

/** The member a form is prefilled from (`SacramentMemberResult`): the names and the baptism (the parents of the baptism entry, the date of the entry or the profile). */
export interface ConfirmationMember {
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
export interface ConfirmationCertificateParish {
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

/** The data of a confirmation certificate (`SacramentCertificateResult<ConfirmationResult>`). */
export interface ConfirmationCertificate {
  entry: Confirmation
  parish: ConfirmationCertificateParish
  issuedOn: string
}

/** The values of the form: the member as text, the date `yyyy-MM-dd`. */
export interface ConfirmationFormValues {
  memberId: string
  code: string
  firstName: string
  middleName: string
  lastName: string
  fatherName: string
  motherName: string
  confirmationName: string
  confirmationDate: string
  sponsorName: string
  place: string
  ministerName: string
  bookNumber: string
  bookPage: string
  entryNumber: string
  notations: string
  remarks: string
}

/** The JSON body of `SaveConfirmation` (`ConfirmationDTO`); the parish comes from the token. */
export interface ConfirmationInput {
  memberId?: number
  code?: string
  firstName: string
  middleName?: string
  lastName: string
  fatherName?: string
  motherName?: string
  confirmationName?: string
  confirmationDate: string
  sponsorName?: string
  place: string
  ministerName: string
  bookNumber?: string
  bookPage?: string
  entryNumber?: string
  notations?: string
  remarks?: string
}

/** The JSON body of `UpdateConfirmation` (`ConfirmationUpdateDTO`); the code never changes. */
export interface ConfirmationUpdateInput extends ConfirmationInput {
  id: number
}
