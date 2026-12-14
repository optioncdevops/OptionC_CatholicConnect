import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The register a request is about (1 baptism, 2 eucharist, 3 confirmation, 4 matrimony, 5 funeral; `SacramentRequestKind` of the API). */
export type SacramentRequestKind = 1 | 2 | 3 | 4 | 5

/** One register request of the parish (`SacramentRequest/GetSacramentRequests`). */
export interface SacramentRequestRow {
  id: number
  kind: SacramentRequestKind
  entryId: number
  /** The code of the entry, or null when the entry was deleted. */
  entryCode: string | null
  /** The person of the entry (the couple for matrimony), or null when the entry was deleted. */
  personName: string | null
  /** 1 certificate, 2 correction. */
  requestFor: number
  reason: string
  /** 1 requested, 2 approved, 3 rejected. */
  status: number
  requestedAt: string
  requestedByName: string | null
  decidedAt: string | null
  decidedByName: string | null
  decisionNote: string | null
}

/**
 * One of the signed-in user's own requests (`MySacramentRequest/GetMySacramentRequests`, decision P60): the request and, for an approved one, the entry's current
 * values (the corrected entry); every entry value is null for a pending or rejected request or a deleted entry.
 */
export interface MySacramentRequestRow extends SacramentRequestRow {
  /** The date of the entry (baptism, eucharist, confirmation, marriage or burial date). */
  entryDate: string | null
  entryPlace: string | null
  entryMinister: string | null
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  notations: string | null
  /** When the entry was last changed (UTC). */
  entryUpdatedAt: string | null
  /** True when the entry was changed after the request was made. */
  entryChanged: boolean
}

/** The query of the grid: the shared paging, the search (prefix of the entry code or of the requester's name), the sort (`requestedAt`) and the optional register and status. */
export interface SacramentRequestQuery extends PageQuery {
  kind?: number
  status?: number
}

/** The body of a request about one register entry (the register is the action's). */
export interface SacramentRequestInput {
  entryId: number
  requestFor: number
  reason: string
}

/** The values of the request form. */
export interface SacramentRequestFormValues {
  /** `'1'` certificate, `'2'` correction. */
  requestFor: string
  reason: string
}

/** What a register list sends to the request form in `location.state`: the register, the entry and what to show of it. */
export interface SacramentRequestTarget {
  kind: SacramentRequestKind
  entryId: number
  code: string
  name: string
}

/** The body of an approval (the note is optional) and of a rejection (the note is the reason, required). */
export interface SacramentRequestDecisionInput {
  id: number
  note?: string
}

/** The values of the approve and reject dialogs. */
export interface SacramentRequestDecisionFormValues {
  note: string
}

/** The kind of an online registration: 1 a family, 2 one member. */
export type RegistrationKind = 1 | 2

/** One row of the registrations grid (`Registration/GetRegistrations`). */
export interface RegistrationRow {
  id: number
  kind: RegistrationKind
  /** 1 submitted, 2 approved, 3 rejected. */
  status: number
  /** The family name, or the member's "Last, First". */
  name: string
  email: string | null
  homePhone: string | null
  memberCount: number
  headName: string | null
  submittedAt: string
  decidedAt: string | null
  decidedByName: string | null
  reason: string | null
  familyId: number | null
  familyCode: string | null
  /**
   * Where the registration came from (script 884): true when it was sent from inside the application (a Head of Family's request for a new family member, whose
   * family is fixed), false when it came from the public registration link.
   */
  isFromApplication: boolean
}

/** The query of the registrations grid: the shared paging, search (the text anywhere in a shown column, or the words of a status or source), sort (`submittedAt`, `name`) and the kind and status. */
export interface RegistrationQuery extends PageQuery {
  kind?: number
  status?: number
}

/** One registration of the View dialog (`Registration/GetRegistration`, `registration`). */
export interface RegistrationRecord extends Omit<RegistrationRow, 'memberCount' | 'headName'> {
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateName: string | null
  zipCode: string | null
  countryName: string | null
  isMailingSameAsPhysical: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateName: string | null
  mailingZipCode: string | null
  mailingCountryName: string | null
  familyName: string | null
  /** The name of the account that sent a request from the application, or null (the public link). */
  submittedByName: string | null
}

/** One person of a registration with the names of the lookups and the member created. */
export interface RegistrationPerson {
  rowNo: number
  isHead: boolean
  prefixName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  dateOfBirth: string
  gender: number
  isHispanic: boolean | null
  ethnicityName: string | null
  relationshipName: string | null
  email: string | null
  mobile: string
  bloodGroupCode: string | null
  maritalStatus: number | null
  memberId: number | null
  memberCode: string | null
  /** The profile of a member registration (P62); null for a family registration's people. */
  studyLevelName: string | null
  programName: string | null
  occupationName: string | null
  annualIncome: number | null
}

/** The answer of `Registration/GetRegistration`. */
export interface RegistrationDetail {
  registration: RegistrationRecord
  members: RegistrationPerson[]
}

/** The registration key of the parish and its switch (`Registration/GetRegistrationLink`). */
export interface RegistrationLink {
  registrationKey: string
  isOpen: boolean
}

/** The body of `Registration/SetRegistrationLink`: the Enable Registration Link switch, saved on every toggle. The API knows the parish. */
export interface RegistrationLinkInput {
  isOpen: boolean
}

/** One family of the picker of a member registration (`Registration/SearchRegistrationFamilies`). */
export interface RegistrationFamilyOption {
  id: number
  code: string
  name: string
  isActive: boolean
}

/** The body of an approval (the family only for a member registration). */
export interface RegistrationApproveInput {
  id: number
  familyId?: number
}

/** The body of a rejection (the reason is required). */
export interface RegistrationRejectInput {
  id: number
  reason: string
}

/** The values of the approve and reject forms of the View dialog. */
export interface RegistrationDecisionFormValues {
  familyId: string
  reason: string
}

/** The sacrament of an application (Parish API `SacramentApplicationKind`): 1 Baptism, 2 First Holy Communion, 3 Confirmation. */
export type SacramentApplicationKind = 1 | 2 | 3

/** One sacrament application of a Head of Family (`SacramentApplicationController.GetSacramentApplications`, script 877); status 1 Pending, 2 Approved, 3 Rejected. */
export interface SacramentApplicationRow {
  id: number
  kind: SacramentApplicationKind
  memberId: number
  memberName: string
  memberCode: string | null
  familyCode: string | null
  familyName: string
  preferredDate: string | null
  notes: string | null
  status: number
  requestedAt: string
  requestedByName: string | null
  decidedAt: string | null
  decidedByName: string | null
  decisionNote: string | null
  isReceived: boolean
}

/** The query of the Sacrament Applications grid. */
export interface SacramentApplicationQuery extends PageQuery {
  kind?: number
  status?: number
}
