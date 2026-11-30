export type { CycleType, DimensionEntry, EvaluationStatus, EvaluationTemplate, FacultyVote } from '@prototype'
export type {
  DraftInput, EvaluationDetail, EvaluationListAnswer, EvaluationPermissions, EvaluationRow, OpenCycleInput, OpenCycleLookups, ReleaseCheck,
} from '@prototype/api/evaluationsApi'

/** The tab of the Evaluations list: every evaluation, or one status. */
export type EvaluationsTab = 'All' | 'Draft' | 'Faculty Review' | 'Sent Back' | 'Admin Signed' | 'Seminarian Read' | 'Released' | 'Acknowledged'

/** One dimension of the draft form: a rating (as text, "1" to "5") per criterion and the two narratives. */
export interface DraftDimensionValues {
  name: string
  ratings: { criterion: string; rating: string }[]
  strengths: string
  growth: string
}

export interface DraftValues {
  dimensions: DraftDimensionValues[]
  goals: string
}

export interface OpenCycleValues {
  type: string
  year: string
  templateVersion: string
  selfDue: string
  draftDue: string
  reviewClose: string
  scope: string
  stage: string
  yearLevel: string
  seminarianIds: string[]
}

/** A dialog with one text (waive reason, send-back comments, a comment, a refusal response). */
export interface TextValues {
  text: string
}

export interface VoteValues {
  vote: string
  comment: string
}

export interface RecommendationValues {
  recommendation: string
}
