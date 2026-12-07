import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One id and name of a lookup list. */
export interface InternshipOption {
  id: number
  name: string
}

/** The supervisor columns of a site or a placement. */
interface Supervisor {
  supervisorName: string | null
  supervisorEmail: string | null
  supervisorPhone: string | null
}

/** An active internship site (`SiteOptionResult`). */
export interface SiteOption extends Supervisor {
  id: number
  name: string
  placementTypeId: number
}

/** The lists of the Internships pages and what the caller may do (`InternshipLookupsResult`). */
export interface PlacementLookups {
  caller: { isAdmin: boolean; canManage: boolean }
  seminarians: InternshipOption[]
  sites: SiteOption[]
  placementTypes: InternshipOption[]
  ratingScale: InternshipOption[]
}

/**
 * One row of the placements list (`PlacementListResult`): Status 1 Proposed, 2 Sponsor Approved, 3 Running, 4 Final Submitted, 5 Reviewed; EvaluationMethod
 * 1 Parish Portal, 2 Emailed Link, 3 External Evaluation; Term 1 Fall, 2 January Term, 3 Spring, 4 Summer.
 */
export interface PlacementRow extends Supervisor {
  id: number
  seminarianId: number
  seminarianName: string
  siteName: string
  typeName: string
  evaluationMethod: number
  term: number | null
  startDate: string
  endDate: string
  hoursPerWeek: number | null
  status: number
  hoursLogged: number
  hoursConfirmed: number
}

/** One placement with the caller's permissions (`PlacementResult`). */
export interface Placement extends PlacementRow {
  sponsorName: string | null
  siteId: number
  placementTypeId: number
  goals: string | null
  sponsorApprovedBy: string | null
  sponsorApprovedOn: string | null
  reviewComment: string | null
  canManage: boolean
}

export interface WeeklyLog {
  id: number
  weekStarting: string
  hours: number
  activities: string | null
  isConfirmed: boolean
  confirmedAt: string | null
  confirmedByAdmin: boolean
}

/** A supervisor evaluation: EvaluationType 1 Mid-Point, 2 Final. */
export interface SupervisorEvaluation {
  id: number
  evaluationType: number
  channel: number
  overallComment: string | null
  submittedByName: string | null
  submittedAt: string | null
  reviewedAt: string | null
  attachedEvaluationId: number | null
  linkSent: boolean
}

export interface SupervisorItem {
  supervisorEvaluationId: number
  skill: string
  ratingId: number | null
  ratingName: string | null
  comment: string | null
}

export interface PlacementHistory {
  at: string
  by: string | null
  text: string | null
}

export interface PlacementDetail {
  placement: Placement | null
  logs: WeeklyLog[]
  evaluations: SupervisorEvaluation[]
  items: SupervisorItem[]
  history: PlacementHistory[]
}

export interface PlacementQuery extends PageQuery {
  status?: number
}

export interface SiteInput {
  name: string
  placementTypeId: number
  addressLine1: string | null
}

export interface PlacementInput {
  seminarianId: number
  siteId: number
  evaluationMethod: number
  startDate: string
  endDate: string
  term: number | null
  hoursPerWeek: number | null
  goals: string | null
  supervisorName: string | null
  supervisorEmail: string | null
  supervisorPhone: string | null
}

export interface SupervisorEvaluationInput {
  evaluationType: number
  submittedByName: string
  overallComment: string | null
  items: { skill: string; ratingId: number | null; comment: string | null }[]
}

/** The tab of the Internships list: every placement ('0'), or one status code. */
export type InternshipsTab = string

/** The tab of Placement Details. */
export type PlacementTab = 'overview' | 'logs' | 'evaluations' | 'review'

/** New / Edit Placement. */
export interface PlacementFormValues {
  seminarianId: string
  siteId: string
  supervisorName: string
  supervisorEmail: string
  supervisorPhone: string
  evaluationMethod: string
  term: string
  start: string
  end: string
  hoursPerWeek?: number
  goals: string
}

/** The inline "Add New Site" mini-form. */
export interface NewSiteValues {
  name: string
  placementTypeId: string
  address: string
}

export interface SponsorApprovalValues {
  approvedBy: string
  approvedOn: string
}

export interface SupervisorEvaluationValues {
  submittedByName: string
  overallComment: string
  ratings: string[]
}

export interface ReviewValues {
  comment: string
  attachToEvaluation: boolean
}
