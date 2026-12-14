import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the FAQ list (`AIFaq/GetAIFaqList`): the shared paging fields and the optional filters (omitted = no filter). */
export interface AIFaqListQuery extends PageQuery {
  portalCode?: string
  routePath?: string
  language?: string
  status?: number
  needsReview?: boolean
}

/** A row of the FAQ list (`AIFaq/GetAIFaqList`). Dates are UTC times without `Z`. */
export interface AIFaqRow {
  id: number
  portalCode: string
  routePath: string | null
  language: string
  questionText: string
  status: number
  hitCount: number
  lastHitAt: string | null
  knowledgeVersionNumber: number | null
  currentKnowledgeVersionNumber: number | null
  needsReview: boolean
  estimatedTokensSaved: number | null
  savedTokensTotal: number
  updatedAt: string | null
  phraseCount: number
}

/** One phrasing of an entry (`AIFaq/GetAIFaqById`); the canonical one is the question itself. */
export interface AIFaqPhrase {
  id: number
  phraseText: string
  isCanonical: boolean
}

/** One FAQ entry (`AIFaq/GetAIFaqById`): the list fields, the answer and the phrasings. */
export interface AIFaq extends Omit<AIFaqRow, 'phraseCount'> {
  answerText: string
  createdBy: number | null
  createdAt: string
  updatedBy: number | null
  phrases: AIFaqPhrase[]
}

/** The fields an add and an update of an entry share (`AIFaqBaseDTO`); `phrases` are the other phrasings (the question is always one too). */
export interface AIFaqBaseInput {
  routePath: string | null
  language: string
  questionText: string
  answerText: string
  estimatedTokensSaved: number | null
  phrases: string[]
}

/** The body of an add (`AIFaq/AddAIFaq`); the entry starts as a Draft. */
export interface AIFaqCreateInput extends AIFaqBaseInput {
  portalCode: string
}

/** The body of an update (`AIFaq/UpdateAIFaq`); the portal never changes and the phrasings are replaced. */
export interface AIFaqUpdateInput extends AIFaqBaseInput {
  id: number
}

/** The body of a status change (`AIFaq/UpdateAIFaqStatus`): 1 Draft, 2 Active, 3 Needs Review, 4 Retired. */
export interface AIFaqStatusInput {
  id: number
  status: number
}

/** One phrasing in the form (a field array needs an object, not a bare text). */
export interface AIFaqPhraseFormValue {
  text: string
}

/** The values of the FAQ form; the estimate is a number or `undefined` when empty, every other field keeps text. */
export interface AIFaqFormValues {
  portalCode: string
  routePath: string
  language: string
  questionText: string
  answerText: string
  estimatedTokensSaved?: number | undefined
  phrases: AIFaqPhraseFormValue[]
}

/** The query of the top questions list (`AIQuestion/GetAIQuestionList`). */
export interface AIQuestionListQuery extends PageQuery {
  portalCode?: string
  routePath?: string
  language?: string
  notPromoted?: boolean
  includeDismissed?: boolean
}

/** A row of the top questions list (`AIQuestion/GetAIQuestionList`). Dates are UTC times without `Z`. */
export interface AIQuestionRow {
  id: number
  portalCode: string
  routePath: string | null
  language: string
  sampleQuestion: string | null
  hasSampleAnswer: boolean
  askCount: number
  modelAnswerCount: number
  faqHitCount: number
  firstAskedAt: string
  lastAskedAt: string
  promotedFaqId: number | null
  isDismissed: boolean
}

/** One asked question with its sample answer (`AIQuestion/GetAIQuestionById`). */
export interface AIQuestion extends Omit<AIQuestionRow, 'hasSampleAnswer'> {
  sampleAnswer: string | null
  dismissedBy: number | null
  dismissedAt: string | null
}

/** The body of a make-FAQ call (`AIQuestion/PromoteAIQuestion`); the answer's data is the new FAQ entry id. */
export interface AIQuestionIdInput {
  id: number
}

/** The body of a dismiss or restore (`AIQuestion/DismissAIQuestion`): `isDismissed` false shows the question again. */
export interface AIQuestionDismissInput {
  id: number
  isDismissed: boolean
}
