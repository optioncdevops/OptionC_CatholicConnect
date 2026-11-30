export type { MilestoneName, MilestoneVote, PetitionStatus } from '@prototype'
export type { MilestoneCheck } from '@prototype/derive'
export type { CeremonyInput, DecisionInput, PetitionDetail, PetitionRow } from '@prototype/api/milestonesApi'

/** The tab of the Milestones list: every petition, or one status. */
export type MilestonesTab = 'All' | 'Petitioned' | 'Voting' | 'Sent To Sponsor' | 'Called' | 'Deferred' | 'Not Called' | 'Received'

export interface VoteValues {
  vote: string
  comment: string
}

export interface RecommendationValues {
  recommendation: string
}

export interface DecisionValues {
  result: string
  on: string
  note: string
}

export interface CeremonyValues {
  date: string
  place: string
  minister: string
  otherBishop: boolean
  dimissorialIssuedBy: string
  dimissorialDate: string
  dimissorialFile: string
}

/** The list filters besides the status tab. */
export interface MilestoneFilters {
  milestone: string | null
  year: string | null
}
