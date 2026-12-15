import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The date range (required by the API, `yyyy-MM-dd`, inclusive) and the optional customer type (1 diocese, 2 parish) and portal code the summary and the ratings list share. */
export interface AIFeedbackScopeQuery {
  dateFrom: string
  dateTo: string
  tenantType?: number
  portal?: string
}

/** The query of the summary (`AIFeedback/GetAIFeedbackSummary`). */
export type AIFeedbackSummaryQuery = AIFeedbackScopeQuery

/** The query of the ratings list (`AIFeedback/GetAIFeedbackList`): the paging fields, the scope and the optional filters; `rating` is 1 for a thumbs up and 2 for a thumbs down. */
export interface AIFeedbackListQuery extends PageQuery, AIFeedbackScopeQuery {
  rating?: number
  withComment?: boolean
}

/** The query of the learning list (`AIFeedback/GetAIFeedbackQuestionList`): the paging fields, the portal and the status (1 learned, 2 blocked, 3 waiting; omitted = every status). */
export interface AIFeedbackQuestionListQuery extends PageQuery {
  portal?: string
  status?: number
}

/** The ratings of one portal (the summary). */
export interface AIFeedbackPortalCount {
  portal: string
  thumbsUp: number
  thumbsDown: number
}

/** The figures above the tabs (`AIFeedback/GetAIFeedbackSummary`). `helpfulRatio` is between 0 and 1 and null when nobody rated. */
export interface AIFeedbackSummary {
  totalRatings: number
  thumbsUp: number
  thumbsDown: number
  helpfulRatio: number | null
  withCommentCount: number
  learnedFromFeedbackCount: number
  flaggedFaqCount: number
  byPortal: AIFeedbackPortalCount[]
}

/**
 * A rating of the list. `createdAt` is a UTC time; `rating` is 1 for a thumbs up and 2 for a thumbs down; `tenantType` is 1 for a diocese and 2 for a parish; `answerSource` is 1 for the model and
 * 2 for the FAQ (then `faqEntryId` names the entry). The list carries no question or answer text.
 */
export interface AIFeedbackRow {
  id: number
  createdAt: string
  rating: number
  comment: string | null
  portal: string
  routePath: string | null
  tenantType: number | null
  customerName: string | null
  userName: string | null
  answerSource: number
  faqEntryId: number | null
}

/**
 * A question of the learning list: a screened sample question that has no customer or user. `status` is 1 when it was learned as a FAQ answer, 2 when thumbs down blocked it and 3 while it waits for
 * enough thumbs up; `promotedFaqId` names the FAQ entry of a learned question.
 */
export interface AIFeedbackQuestionRow {
  id: number
  portal: string
  routePath: string | null
  language: string
  sampleQuestion: string | null
  sampleAnswer: string | null
  askCount: number
  thumbsUpCount: number
  thumbsDownCount: number
  status: number
  promotedFaqId: number | null
  lastAskedAt: string
}
