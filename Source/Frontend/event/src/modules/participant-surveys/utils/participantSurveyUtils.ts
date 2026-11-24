import type { Option } from '@app/components/form'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { AnswerSurveyState, MySurvey, MySurveyItem, MySurveysState, SurveyAnswer, SurveyAnswerValues, SurveyAnswersInput, SurveyFormValues, SurveyOption } from '../types/ParticipantSurvey.types'
import { SURVEY_QUESTION_TYPE } from '../validators/ParticipantSurvey.validator'

/** The router state of `/my-surveys` when it holds a booking, else `undefined`. */
export const toMySurveysState = (state: unknown): MySurveysState | undefined => {
  const bookingId = toPositiveInt(idToText((state as Partial<MySurveysState> | null | undefined)?.bookingId))
  return bookingId === undefined ? undefined : { bookingId }
}

/** The router state of `/answer-survey` when it holds a booking and a survey, else `undefined`. */
export const toAnswerSurveyState = (state: unknown): AnswerSurveyState | undefined => {
  const value = state as Partial<AnswerSurveyState> | null | undefined
  const bookingId = toPositiveInt(idToText(value?.bookingId))
  const surveyId = toPositiveInt(idToText(value?.surveyId))
  if (bookingId === undefined || surveyId === undefined) return undefined
  return { bookingId, surveyId, isAnswered: value?.isAnswered === true }
}

/** Whether the participant answered the survey, as the list shows it. */
export const answeredLabel = (item: Pick<MySurveyItem, 'isAnswered'>): string => (item.isAnswered ? 'Answered' : 'Not Answered')

/** When the participant answered the survey, or `-` while not yet. */
export const answeredAtText = (item: Pick<MySurveyItem, 'answeredAt'>): string => formatUtcDateTime(item.answeredAt)

/** The options of a choice question as the options of a radio or checkbox group (the id as text); all disabled when the form is read only. */
export const toAnswerOptions = (options: readonly SurveyOption[], disabled: boolean): Option[] => options.map((option) => ({ value: idToText(option.id), label: option.text, disabled }))

/** True when the participant's answers exist: the survey was answered and is shown read only. */
export const hasAnswers = (survey: Pick<MySurvey, 'answers'>): boolean => survey.answers.length > 0

/** The answer form from the survey: one entry per question, filled from the participant's own answers once they exist. */
export const toFormValues = (survey: MySurvey): SurveyFormValues => ({
  answers: survey.survey.questions.map((question): SurveyAnswerValues => {
    const answer = survey.answers.find((candidate) => candidate.questionId === question.id)
    const optionIds = (answer?.optionIds ?? []).map((optionId) => idToText(optionId))
    return { questionId: question.id, single: optionIds[0] ?? '', multiple: optionIds, text: answer?.answerText ?? '' }
  }),
})

/** The body of the save: one answer per answered question (an unanswered optional question is left out). */
export const toInput = (survey: MySurvey, values: SurveyFormValues): SurveyAnswersInput => {
  const answers: SurveyAnswer[] = []
  survey.survey.questions.forEach((question, index) => {
    const value = values.answers[index]
    if (!value) return
    if (question.questionType === SURVEY_QUESTION_TYPE.text) {
      const text = emptyToUndefined(value.text)
      if (text !== undefined) answers.push({ questionId: question.id, optionIds: [], answerText: text })
    } else {
      const chosen = question.questionType === SURVEY_QUESTION_TYPE.single ? (value.single === '' ? [] : [value.single]) : value.multiple
      const optionIds = chosen.map((optionId) => toPositiveInt(optionId) ?? 0)
      if (optionIds.length > 0) answers.push({ questionId: question.id, optionIds, answerText: null })
    }
  })
  return { answers }
}
