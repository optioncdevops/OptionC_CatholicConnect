/** One survey of the booking's event (`ParticipantSurvey/GetMySurveys`): a Published survey of the event or a default one of its parish. */
export interface MySurveyItem {
  surveyId: number
  title: string
  hasImage: boolean
  questionCount: number
  isAnswered: boolean
  /** When the participant answered (UTC, no zone suffix); `null` when not yet. */
  answeredAt: string | null
}

/** The answer of `ParticipantSurvey/GetMySurveys`: the event of the booking and its surveys (at most 200). */
export interface MySurveyList {
  eventName: string
  items: MySurveyItem[]
}

/** One option of a choice question. */
export interface SurveyOption {
  id: number
  text: string
}

/** One question of the survey: `questionType` 1 Text, 2 Single Choice, 3 Multiple Choice. */
export interface SurveyQuestion {
  id: number
  text: string
  questionType: number
  isRequired: boolean
  options: SurveyOption[]
}

/** The survey with its questions (the answer form). */
export interface SurveyDetail {
  id: number
  title: string
  hasImage: boolean
  questions: SurveyQuestion[]
}

/** The participant's answer to one question: the chosen options (a choice question) or the text. */
export interface SurveyAnswer {
  questionId: number
  optionIds: number[]
  answerText: string | null
}

/** The answer of `ParticipantSurvey/GetMySurvey`: the survey and the participant's own answers (filled once answered). */
export interface MySurvey {
  survey: SurveyDetail
  answers: SurveyAnswer[]
}

/** The body of `ParticipantSurvey/SaveMySurvey`: one answer per answered question; the booking and the survey travel in the query string. */
export interface SurveyAnswersInput {
  answers: SurveyAnswer[]
}

/** The values of one question of the answer form: the single choice and the multiple choices as texts, and the text answer. */
export interface SurveyAnswerValues {
  questionId: number
  single: string
  multiple: string[]
  text: string
}

/** The values of the answer form, one entry per question in the order of the survey. */
export interface SurveyFormValues {
  answers: SurveyAnswerValues[]
}

/** The router state of `/my-surveys`: the booking whose surveys are listed. */
export interface MySurveysState {
  bookingId: number
}

/** The router state of `/answer-survey`: the booking, the survey and whether the list showed it as answered (read only). */
export interface AnswerSurveyState {
  bookingId: number
  surveyId: number
  isAnswered: boolean
}
