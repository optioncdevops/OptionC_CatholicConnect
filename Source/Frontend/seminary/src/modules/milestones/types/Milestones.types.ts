import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The columns a petition shows in the list and on its page. */
export interface PetitionBase {
  id: number
  seminarianId: number
  seminarianName: string
  sponsorName: string | null
  /** 1 Candidacy, 2 Lector, 3 Acolyte, 4 Diaconate, 5 Priesthood. */
  milestone: number
  petitionDate: string
  plannedDate: string | null
  /** 1 Petitioned, 2 Voting, 3 Sent To Sponsor, 4 Called, 5 Deferred, 6 Not Called, 7 Received. */
  status: number
  /** The last result of the canonical checks, or null when not checked since the last change. */
  checksPassed: boolean | null
  /** 1 Recommend, 2 Do Not Recommend. */
  adminRecommendation: number | null
  decisionDate: string | null
  ceremonyDate: string | null
}

/** One row of the petitions list (`GetPetitions`). */
export interface PetitionRow extends PetitionBase {
  votesCount: number
  locked: boolean
}

/** One petition with the caller's permissions. */
export interface Petition extends PetitionBase {
  /** 1 Diocese, 2 Congregation. */
  sponsorType: number
  isProfessedReligious: boolean
  petitionLetter: string | null
  declarationOfFreedomOn: string | null
  retreatDate: string | null
  retreatPlace: string | null
  certificatesReceivedOn: string | null
  scrutinyOn: string | null
  celibacyPromiseOn: string | null
  perpetualVowsOn: string | null
  recommendationNote: string | null
  sentToSponsorAt: string | null
  sponsorAuthorityName: string | null
  sponsorAuthorityOffice: number | null
  decisionNote: string | null
  dimissorialIssuedBy: string | null
  dimissorialDate: string | null
  ceremonyPlace: string | null
  ordainingBishopName: string | null
  ordainingBishopSee: string | null
  votersTotal: number
  myVote: number | null
  myVoteComment: string | null
  excludedAsDirector: boolean
  canDecide: boolean
  canVote: boolean
}

/** One canonical check: state 1 passed, 0 failed, 2 not applicable. */
export interface MilestoneCheck {
  checkType: number
  state: number
  on: string | null
  age: number | null
  label: string
  canon: string
}

/** One vote: 1 Recommend, 2 Do Not Recommend, 3 Abstain. */
export interface PetitionVote {
  staffName: string
  vote: number
  comment: string | null
  votedAt: string
}

export interface PetitionHistory {
  at: string
  by: string | null
  text: string | null
}

/** One petition page (`GetPetition`). */
export interface PetitionDetail {
  petition: Petition | null
  checks: MilestoneCheck[]
  votes: PetitionVote[]
  history: PetitionHistory[]
}

/** The list query: paging, search, sort and the milestone and status filters. */
export interface PetitionQuery extends PageQuery {
  milestone?: number
  status?: number
}

export interface PetitionFactsInput {
  id: number
  plannedDate: string | null
  petitionLetter: string | null
  declarationOfFreedomOn: string | null
  retreatDate: string | null
  retreatPlace: string | null
  certificatesReceivedOn: string | null
  scrutinyOn: string | null
  celibacyPromiseOn: string | null
  perpetualVowsOn: string | null
}

export interface VoteInput {
  id: number
  vote: number
  comment: string | null
}

export interface SendToSponsorInput {
  id: number
  recommendation: number
  note: string | null
}

export interface DecisionInput {
  id: number
  decision: number
  authorityName: string
  authorityOffice: number
  decisionDate: string
  note: string | null
}

export interface CeremonyInput {
  id: number
  ceremonyDate: string
  ceremonyPlace: string | null
  bishopName: string | null
  bishopSee: string | null
  otherBishop: boolean
  dimissorialIssuedBy: string | null
  dimissorialDate: string | null
}

/** The tab of the Milestones list: every petition, or one status (0 is All). */
export type MilestonesTab = number

export interface FactsValues {
  declarationOfFreedomOn: string
  retreatDate: string
  retreatPlace: string
  certificatesReceivedOn: string
  scrutinyOn: string
  vowsOrCelibacyOn: string
}

export interface VoteValues {
  vote: string
  comment: string
}

export interface RecommendationValues {
  recommendation: string
  note: string
}

export interface DecisionValues {
  decision: string
  authorityName: string
  authorityOffice: string
  decisionDate: string
  note: string
}

export interface CeremonyValues {
  date: string
  place: string
  minister: string
  otherBishop: boolean
  dimissorialIssuedBy: string
  dimissorialDate: string
}

/** The list filter besides the status tab. */
export interface MilestoneFilters {
  milestone: string | null
}
