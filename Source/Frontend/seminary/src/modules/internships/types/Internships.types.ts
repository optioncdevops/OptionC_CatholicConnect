export type { InternshipSite, Placement, PlacementStatus, SupervisorChannel, SupervisorEvaluation, WeeklyLog } from '@prototype'
export type { NewSiteInput, PlacementDetail, PlacementInput, PlacementLookups, PlacementRow } from '@prototype/api/internshipsApi'

/** The tab of the Internships list: every placement, or one status. */
export type InternshipsTab = 'All' | 'Proposed' | 'Sponsor Approved' | 'Running' | 'Final Submitted' | 'Reviewed'

/** The tab of Placement Details. */
export type PlacementTab = 'overview' | 'logs' | 'evaluations' | 'review'

/** New / Edit Placement. */
export interface PlacementFormValues {
  seminarianId: string
  siteId: string
  supervisorName: string
  supervisorEmail: string
  supervisorPhone: string
  channel: string
  term: string
  start: string
  end: string
  weeklyTarget?: number
  totalTarget?: number
  goals: string
}

/** The inline "Add New Site" mini-form. */
export interface NewSiteValues {
  name: string
  type: string
  address: string
}

export interface ReviewValues {
  comment: string
  attachToEvaluation: boolean
}

export interface AttachValues {
  attachment: string
}
