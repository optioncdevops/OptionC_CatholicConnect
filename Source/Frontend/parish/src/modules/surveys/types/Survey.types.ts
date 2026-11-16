import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the grid (`GetSurveys`); the sort keys the API whitelists are `name` (default), `status` and `createdAt`. */
export type SurveyQuery = PageQuery

/** One survey (`SurveyResult`): a row of the grid and the record of the form. */
export interface Survey {
  id: number
  name: string
  description: string | null
  isActive: boolean
  /** When the survey was added (UTC ISO). */
  createdAt: string
  /** The number of live questions. */
  questionCount: number
  /** The number of responses. */
  responseCount: number
}

/** The values of the survey form. */
export interface SurveyFormValues {
  name: string
  description: string
  isActive: boolean
}

/** The JSON body of `SaveSurvey` (`SurveyDTO`); the parish is the token's. */
export interface SurveyInput {
  name: string
  description?: string
  isActive: boolean
}

/** The JSON body of `UpdateSurvey` (`SurveyUpdateDTO`). */
export interface SurveyUpdateInput extends SurveyInput {
  id: number
}

/** The field type of a question: 1 Text, 2 Single Choice, 3 Multiple Choice (the legacy Survey_FieldTypes). */
export type SurveyFieldType = 1 | 2 | 3

/** The columns every read of a question shares. */
interface SurveyQuestionBase {
  id: number
  surveyId: number
  questionText: string
  fieldType: SurveyFieldType
  isRequired: boolean
  sortOrder: number
}

/** One row of the question list of a survey (`SurveyQuestionListResult`): the option texts joined by ", ", or null for a text question. */
export interface SurveyQuestionRow extends SurveyQuestionBase {
  options: string | null
}

/** One option of a choice question (`SurveyQuestionOptionResult`). */
export interface SurveyOption {
  id: number
  optionText: string
  sortOrder: number
}

/** One question of the dialog (`SurveyQuestionResult`) with its live options in their order. */
export interface SurveyQuestion extends SurveyQuestionBase {
  options: SurveyOption[]
}

/** The JSON body of `SaveSurveyQuestion` (`SurveyQuestionDTO`): no options for a text question, 2 to 20 different texts for a choice question. */
export interface SurveyQuestionInput {
  surveyId: number
  questionText: string
  fieldType: SurveyFieldType
  isRequired: boolean
  /** The order within the survey; omitted for the next one. */
  sortOrder?: number
  options: string[]
}

/** The JSON body of `UpdateSurveyQuestion` (`SurveyQuestionUpdateDTO`); the survey is taken from the stored row. */
export interface SurveyQuestionUpdateInput extends SurveyQuestionInput {
  id: number
}

/** One option row of the question dialog (react-hook-form's field arrays hold objects). */
export interface SurveyOptionFormRow {
  text: string
}

/** The values of the question dialog: the field type and the order as texts. */
export interface SurveyQuestionFormValues {
  questionText: string
  fieldType: string
  isRequired: boolean
  sortOrder: string
  options: SurveyOptionFormRow[]
}

/** One option of the results with the times it was chosen (`SurveyOptionCountResult`); a removed option that was chosen is kept. */
export interface SurveyOptionCount {
  id: number
  questionId: number
  optionText: string
  sortOrder: number
  isRemoved: boolean
  answerCount: number
}

/** One question of the results (`SurveyQuestionResultsResult`): the number of responses that answered it and its options with their counts. */
export interface SurveyQuestionResults {
  id: number
  questionText: string
  fieldType: SurveyFieldType
  isRequired: boolean
  sortOrder: number
  answerCount: number
  options: SurveyOptionCount[]
}

/** The results of one survey (`SurveyResultsResult`); no name of a person. */
export interface SurveyResults {
  id: number
  name: string
  description: string | null
  isActive: boolean
  responseCount: number
  questions: SurveyQuestionResults[]
}

/** The query of the text answers of one question (`GetSurveyTextAnswers`), the latest first. */
export interface SurveyTextAnswerQuery extends PageQuery {
  questionId: number
}

/** One text answer (`SurveyTextAnswerResult`). */
export interface SurveyTextAnswer {
  id: number
  answerText: string
  /** When the answers were sent (UTC ISO). */
  submittedAt: string
}
