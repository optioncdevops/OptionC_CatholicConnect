import type { PageQuery } from '@app/api/unwrapEnvelope'

/** Evaluation status (byte): 1 Draft, 2 Faculty Review, 3 Sent Back, 4 Admin Signed, 5 Seminarian Read, 6 Released, 7 Acknowledged. */
export type EvaluationStatus = 1 | 2 | 3 | 4 | 5 | 6 | 7

/** Query of the Evaluations list (`GetEvaluations`): the page, search and sort (DueDate, Seminarian, Status) and the status of the tab. */
export interface EvaluationQuery extends PageQuery {
  status?: number
}

/** The columns every evaluation row carries (`EvaluationBaseResult`). */
export interface EvaluationBase {
  id: number
  seminarianId: number
  seminarianName: string
  sponsorName: string | null
  stageName: string | null
  cycleId: number
  cycleName: string
  cycleType: number
  formatorName: string | null
  selfEvaluationStatus: number
  status: EvaluationStatus
  versionNumber: number
  votersTotal: number
  releasedAt: string | null
  acknowledgedByName: string | null
  acknowledgedAt: string | null
}

/** One row of the Evaluations list (`EvaluationListResult`). */
export interface EvaluationRow extends EvaluationBase {
  votesCount: number
  dueDate: string | null
  overdue: boolean
  hasReply: boolean
  locked: boolean
}

/** The evaluation with the caller's permissions (`EvaluationResult`). */
export interface Evaluation extends EvaluationBase {
  selfEvaluationDue: string | null
  draftDue: string | null
  facultyReviewDue: string | null
  releaseDue: string | null
  yearLevel: string | null
  draftAuthorName: string | null
  previousEvaluationId: number | null
  selfWaiveReason: string | null
  selfSubmittedAt: string | null
  developmentGoals: string | null
  lastGoals: string | null
  submittedAt: string | null
  reviewClosedAt: string | null
  sendBackNote: string | null
  recommendation: number | null
  conditions: string | null
  adminSignedName: string | null
  adminSignedAt: string | null
  seminarianReadAt: string | null
  seminarianRefused: boolean
  seminarianResponse: string | null
  sponsorReply: string | null
  consentStatus: number
  myVote: number | null
  myVoteComment: string | null
  canEditDraft: boolean
  canSubmit: boolean
  canWaive: boolean
  canVote: boolean
  canCloseReview: boolean
  canSendBack: boolean
  canSign: boolean
  signBlocked: boolean
  canRelease: boolean
  canCorrect: boolean
}

/** A criterion of the cycle's templates (TemplateKind 1 Formator, 2 Self-Evaluation). */
export interface Criterion {
  id: number
  templateId: number
  templateKind: number
  dimension: number
  prompt: string
}

/** The narratives of one dimension (AuthorKind 1 Seminarian, 2 Formator). */
export interface DimensionEntry {
  authorKind: number
  dimension: number
  strengths: string | null
  growthAreas: string | null
}

/** The rating and answer of one criterion (AuthorKind 1 Seminarian, 2 Formator). */
export interface AnswerEntry {
  authorKind: number
  criterionId: number
  ratingId: number | null
  ratingName: string | null
  answerText: string | null
}

export interface VoteEntry {
  staffName: string
  vote: number
  comment: string | null
  votedAt: string
}

export interface EvaluationVersion {
  id: number
  versionNumber: number
  status: EvaluationStatus
  releasedAt: string | null
}

/** One audit row of the evaluation. */
export interface HistoryEntry {
  at: string
  by: string | null
  text: string | null
}

/** A completed course (CreditCategory 1 Philosophy, 2 Undergraduate Theology). */
export interface CompletedCourse {
  courseCode: string
  title: string
  areaName: string
  creditCategory: number | null
  creditsEarned: number
  grade: string | null
  passFail: string | null
}

/** An attached supervisor evaluation (EvaluationType 1 Mid-Point, 2 Final). */
export interface PastoralEntry {
  id: number
  siteName: string
  evaluationType: number
  overallComment: string | null
  submittedByName: string | null
  submittedAt: string | null
  reviewedAt: string | null
}

/** Everything `GetEvaluation` answers for one evaluation. */
export interface EvaluationDetail {
  evaluation: Evaluation
  criteria: Criterion[]
  dimensions: DimensionEntry[]
  answers: AnswerEntry[]
  votes: VoteEntry[]
  versions: EvaluationVersion[]
  history: HistoryEntry[]
  courses: CompletedCourse[]
  pastoral: PastoralEntry[]
}

/** An option of a lookup list. */
export interface LookupOption {
  id: number
  name: string
}

export interface CycleOption extends LookupOption {
  cycleType: number
  academicYearId: number
  status: number
  draftDue: string | null
}

export interface TemplateOption extends LookupOption {
  templateKind: number
}

export interface AcademicYearOption extends LookupOption {
  isCurrent: boolean
}

export interface YearLevelOption extends LookupOption {
  stageId: number
}

export interface SeminarianOption extends LookupOption {
  stageId: number | null
  yearLevelId: number | null
}

/** The lists of the pages (`GetEvaluationLookups`); `missing` holds the Active seminarians with no evaluation in the newest open cycle. */
export interface EvaluationLookups {
  caller: { isAdmin: boolean; canDecide: boolean }
  cycles: CycleOption[]
  templates: TemplateOption[]
  ratingScale: LookupOption[]
  academicYears: AcademicYearOption[]
  stages: LookupOption[]
  yearLevels: YearLevelOption[]
  seminarians: SeminarianOption[]
  missing: LookupOption[]
}

/** Body of `OpenEvaluationCycle` (`OpenCycleDTO`). */
export interface OpenCycleInput {
  name: string
  academicYearId: number
  cycleType: number
  templateId: number
  selfTemplateId?: number
  selfEvaluationDue?: string
  draftDue?: string
  facultyReviewDue?: string
  scope: number
  stageId?: number
  yearLevelId?: number
  seminarianIds: number[]
}

/** Body of `SaveEvaluationDraft` and `SubmitEvaluation` (`EvaluationDraftDTO`). */
export interface DraftInput {
  id: number
  dimensions: { dimension: number; strengths?: string; growthAreas?: string }[]
  answers: { criterionId: number; ratingId?: number; answerText?: string }[]
  goals?: string
}

export interface VoteInput {
  id: number
  vote: number
  comment?: string
}

export interface SignInput {
  id: number
  recommendation: number
  conditions?: string
}

/** The tab of the Evaluations list: every evaluation, or one status. */
export type EvaluationsTab = 'All' | 'Draft' | 'Faculty Review' | 'Sent Back' | 'Admin Signed' | 'Seminarian Read' | 'Released' | 'Acknowledged'

/** One dimension of the draft form: a rating (the rating id as text) per criterion, the answer text kept as saved, and the two narratives. */
export interface DraftDimensionValues {
  dimension: number
  ratings: { criterionId: number; rating: string; answerText: string }[]
  strengths: string
  growth: string
}

export interface DraftValues {
  dimensions: DraftDimensionValues[]
  goals: string
}

export interface OpenCycleValues {
  name: string
  academicYearId: string
  cycleType: string
  templateId: string
  selfTemplateId: string
  selfDue: string
  draftDue: string
  reviewClose: string
  scope: string
  stageId: string
  yearLevelId: string
  seminarianIds: string[]
}

/** A dialog with one text (waive reason, send-back note). */
export interface TextValues {
  text: string
}

export interface VoteValues {
  vote: string
  comment: string
}

export interface RecommendationValues {
  recommendation: string
  conditions: string
}
