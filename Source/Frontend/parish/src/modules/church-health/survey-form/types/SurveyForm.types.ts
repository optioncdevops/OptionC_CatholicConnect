import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the open surveys (`GetOpenSurveys`): paging and a prefix search of the name; sorted by name. */
export type OpenSurveyQuery = PageQuery

/** The caller's state of a survey. */
interface SurveyAnswered {
  id: number
  name: string
  description: string | null
  answered: boolean
  /** When the caller sent the answers (UTC ISO), or null. */
  submittedAt: string | null
}

/** One open survey (`OpenSurveyResult`). */
export interface OpenSurvey extends SurveyAnswered {
  questionCount: number
}

/** One option of a choice question (`SurveyFormOptionResult`). */
export interface SurveyFormOption {
  id: number
  questionId: number
  optionText: string
  sortOrder: number
}

/** The field type of a question: 1 Text, 2 Single Choice, 3 Multiple Choice. */
export type SurveyFormFieldType = 1 | 2 | 3

/** One question of the form (`SurveyFormQuestionResult`). */
export interface SurveyFormQuestion {
  id: number
  questionText: string
  fieldType: SurveyFormFieldType
  isRequired: boolean
  sortOrder: number
  options: SurveyFormOption[]
}

/** The form of one open survey (`SurveyFormResult`). */
export interface SurveyFormData extends SurveyAnswered {
  questions: SurveyFormQuestion[]
}

/** One answer of the JSON body: a chosen option, or the text of a text question. */
export interface SurveyAnswerInput {
  questionId: number
  optionId?: number
  answerText?: string
}

/** The JSON body of `SaveSurveyResponse` (`SurveyResponseDTO`); the person answering is the token's. */
export interface SurveyResponseInput {
  surveyId: number
  answers: SurveyAnswerInput[]
}

/** The values of the form, keyed by the question id as text: the text answers, the single choices (an option id) and the multiple choices (option ids). */
export interface SurveyAnswerFormValues {
  text: Record<string, string>
  single: Record<string, string>
  multiple: Record<string, string[]>
}
