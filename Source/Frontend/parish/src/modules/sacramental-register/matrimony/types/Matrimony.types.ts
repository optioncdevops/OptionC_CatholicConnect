import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the register (`GetMatrimonies`): the page, the search, the sort (`code`, `groomName`, `brideName`, `ministerName`, `marriageDate`) and the date range. */
export interface MatrimonyQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** The two sides of an entry. */
export type MatrimonySide = 'groom' | 'bride'

/** One row of the register (`MatrimonyListResult`). */
export interface MatrimonyRow {
  id: number
  code: string
  groomMemberId: number | null
  groomFirstName: string
  groomMiddleName: string | null
  groomLastName: string
  brideMemberId: number | null
  brideFirstName: string
  brideMiddleName: string | null
  brideLastName: string
  marriageDate: string
  firstWitnessName: string
  secondWitnessName: string
  ministerName: string
}

/** One entry read whole (`MatrimonyResult`). */
export interface Matrimony extends MatrimonyRow {
  groomMemberCode: string | null
  groomFamilyName: string | null
  groomDateOfBirth: string | null
  groomFatherName: string | null
  groomMotherName: string | null
  brideMemberCode: string | null
  brideFamilyName: string | null
  brideDateOfBirth: string | null
  brideFatherName: string | null
  brideMotherName: string | null
  place: string
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  notations: string | null
  remarks: string | null
}

/** The defaults of the form (`GetMatrimonyOptions`). */
export interface MatrimonyOptions {
  isAutomaticCode: boolean
  codePrefix: string | null
  parishName: string
  pastorName: string | null
}

/** One member of the picker (`PersonSearchResult`; the detail is the member code). */
export interface MatrimonyMemberOption {
  id: number
  name: string
  detail: string | null
}

/** The member a spouse is prefilled from (`SacramentMemberResult`): the names, the date of birth and the baptism (the parents of the entry, the date of the entry or the profile). */
export interface MatrimonyMember {
  id: number
  code: string
  firstName: string
  middleName: string | null
  lastName: string
  dateOfBirth: string
  familyName: string
  baptismId: number | null
  baptismDate: string | null
  fatherName: string | null
  motherName: string | null
}

/** The parish header of a certificate (`CertificateParishResult`; the logo is base64). */
export interface MatrimonyCertificateParish {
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

/** The data of a matrimony certificate (`SacramentCertificateResult<MatrimonyResult>`). */
export interface MatrimonyCertificate {
  entry: Matrimony
  parish: MatrimonyCertificateParish
  issuedOn: string
}

/** The values of the form: the members as text, the dates `yyyy-MM-dd`. */
export interface MatrimonyFormValues {
  code: string
  groomMemberId: string
  groomFirstName: string
  groomMiddleName: string
  groomLastName: string
  groomDateOfBirth: string
  groomFatherName: string
  groomMotherName: string
  brideMemberId: string
  brideFirstName: string
  brideMiddleName: string
  brideLastName: string
  brideDateOfBirth: string
  brideFatherName: string
  brideMotherName: string
  marriageDate: string
  firstWitnessName: string
  secondWitnessName: string
  place: string
  ministerName: string
  bookNumber: string
  bookPage: string
  entryNumber: string
  notations: string
  remarks: string
}

/** The JSON body of `SaveMatrimony` (`MatrimonyDTO`); the parish comes from the token. */
export interface MatrimonyInput {
  code?: string
  groomMemberId?: number
  groomFirstName: string
  groomMiddleName?: string
  groomLastName: string
  groomDateOfBirth?: string
  groomFatherName?: string
  groomMotherName?: string
  brideMemberId?: number
  brideFirstName: string
  brideMiddleName?: string
  brideLastName: string
  brideDateOfBirth?: string
  brideFatherName?: string
  brideMotherName?: string
  marriageDate: string
  firstWitnessName: string
  secondWitnessName: string
  place: string
  ministerName: string
  bookNumber?: string
  bookPage?: string
  entryNumber?: string
  notations?: string
  remarks?: string
}

/** The JSON body of `UpdateMatrimony` (`MatrimonyUpdateDTO`); the code never changes. */
export interface MatrimonyUpdateInput extends MatrimonyInput {
  id: number
}
