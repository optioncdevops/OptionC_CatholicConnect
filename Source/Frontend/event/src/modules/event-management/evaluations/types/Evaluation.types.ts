import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An event of the evaluation list (`Evaluation/GetEvaluations`) with the number of staff evaluations and the signed-in user's own. */
export interface EvaluationRow {
  eventId: number
  eventName: string
  /** The start of the event, local to its time zone. */
  startsAt: string
  evaluationCount: number
  /** When the signed-in user last evaluated the event (UTC, no zone suffix); `null` when not yet. */
  myEvaluationAt: string | null
}

/** The tabs of the event list the empty state counts: Ongoing and Upcoming events (the tab values of `Event/GetEvents`). */
export type EvaluationCountTab = 1 | 2

/** How many events are happening now and how many are still to come, for the empty state of the list. */
export interface EvaluationEventCounts {
  ongoing: number
  upcoming: number
}

/** The query of the evaluation list: the page, sort (`start` newest first by default, `name`) and search (start of the event name). */
export type EvaluationQuery = PageQuery

/** One option of a choice question of the evaluation form. */
export interface EvaluationOption {
  id: number
  text: string
}

/** One question of the evaluation form: `questionType` 1 Text, 2 Single Choice, 3 Multiple Choice. */
export interface EvaluationQuestion {
  id: number
  text: string
  questionType: number
  isRequired: boolean
  options: EvaluationOption[]
}

/** The evaluation form (a Published staff survey) with its questions. */
export interface EvaluationSurvey {
  id: number
  title: string
  questions: EvaluationQuestion[]
}

/** The answer of the signed-in user to one question: the chosen options (a choice question) or the text. */
export interface EvaluationAnswer {
  questionId: number
  optionIds: number[]
  answerText: string | null
}

/** The answer of `Evaluation/GetEvaluationForm`: the event, the form and the user's own answers (empty before the first save). */
export interface EvaluationForm {
  eventName: string
  survey: EvaluationSurvey
  answers: EvaluationAnswer[]
}

/** The body of `Evaluation/SaveEvaluation`: the form that was shown and the answers; the event travels in the query string. */
export interface EvaluationInput {
  surveyId: number
  answers: EvaluationAnswer[]
}

/** The values of one question of the answer form: the single choice and the multiple choices as texts, and the text answer. */
export interface EvaluationAnswerValues {
  questionId: number
  single: string
  multiple: string[]
  text: string
}

/** The values of the answer form, one entry per question in the order of the form. */
export interface EvaluationFormValues {
  answers: EvaluationAnswerValues[]
}

/** The router state of `/evaluate-event` and `/event-evaluation-results`: the event. */
export interface EvaluationState {
  eventId: number
}

/** The count of one option in the results. */
export interface EvaluationReportOption {
  id: number
  text: string
  count: number
}

/** One question in the results: the responses that answered it and the option counts (empty for a text question). */
export interface EvaluationReportQuestion {
  id: number
  text: string
  questionType: number
  answerCount: number
  options: EvaluationReportOption[]
}

/** One user who evaluated the event. */
export interface EvaluationRespondent {
  name: string
  submittedAt: string
}

/** The answer of `Evaluation/GetEventEvaluation`: the results of the event's evaluation form and the staff who answered. */
export interface EvaluationReport {
  surveyId: number
  title: string
  eventId: number | null
  responseCount: number
  questions: EvaluationReportQuestion[]
  respondents: EvaluationRespondent[]
}
