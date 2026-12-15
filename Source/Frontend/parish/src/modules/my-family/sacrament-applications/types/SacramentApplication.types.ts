import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The sacrament an application is for (Parish API `SacramentApplicationKind`): 1 Baptism, 2 First Holy Communion, 3 Confirmation. */
export type SacramentApplicationKind = 1 | 2 | 3

/** The state of an application (Parish API `SacramentApplicationState`): 1 Pending, 2 Approved, 3 Rejected. */
export type SacramentApplicationStatus = 1 | 2 | 3

/** One application of the member's family (`GetMySacramentApplications`). */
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
  status: SacramentApplicationStatus
  requestedAt: string
  requestedByName: string | null
  decidedAt: string | null
  decidedByName: string | null
  decisionNote: string | null
  isReceived: boolean
}

/** One member the Head of Family may apply for: what the member received and has open (`GetMySacramentApplicationOptions`). */
export interface SacramentApplicationMember {
  id: number
  fullName: string
  relationshipName: string
  hasBaptism: boolean
  hasEucharist: boolean
  hasConfirmation: boolean
  openBaptism: boolean
  openEucharist: boolean
  openConfirmation: boolean
}

/** The New Application options: whether the signed-in member heads the family, and the members the head may apply for. */
export interface SacramentApplicationOptions {
  isHead: boolean
  members: SacramentApplicationMember[]
}

/** The query of the grid. */
export interface SacramentApplicationQuery extends PageQuery {
  kind?: SacramentApplicationKind
  status?: SacramentApplicationStatus
}

/** A new application (`AddMySacramentApplication`). */
export interface SacramentApplicationInput {
  memberId: number
  kind: SacramentApplicationKind
  preferredDate?: string
  notes?: string
}

/** The fields of the New Application form. */
export interface SacramentApplicationFormValues {
  memberId: string
  kind: string
  preferredDate: string
  notes: string
}
