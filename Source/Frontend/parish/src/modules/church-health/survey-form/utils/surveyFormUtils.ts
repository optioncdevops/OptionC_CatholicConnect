import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { OpenSurveyQuery, SurveyAnswerFormValues, SurveyAnswerInput, SurveyFormOption, SurveyFormQuestion, SurveyResponseInput } from '../types/SurveyForm.types'
import { SURVEY_FORM_FIELD_TYPE } from '../validators/SurveyForm.validator'

/** The survey id the answer screen received in `location.state` (`{ id }`), or `undefined`. */
export const surveyFormIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the open surveys from the table state (the API sorts by name). */
export const toOpenSurveyQuery = (state: TableState): OpenSurveyQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
})

/** The key of a question in the form values (its id as text). */
export const questionKey = (question: SurveyFormQuestion): string => idToText(question.id)

/** The choices of a choice question for a radio or checkbox group. */
export const optionChoices = (options: SurveyFormOption[]) => options.map((option) => ({ value: idToText(option.id), label: option.optionText }))

/** An empty form for the questions: no text, no choice. */
export const emptyAnswers = (questions: SurveyFormQuestion[]): SurveyAnswerFormValues => ({
  text: Object.fromEntries(questions.filter((q) => q.fieldType === SURVEY_FORM_FIELD_TYPE.text).map((q) => [questionKey(q), ''])),
  single: Object.fromEntries(questions.filter((q) => q.fieldType === SURVEY_FORM_FIELD_TYPE.single).map((q) => [questionKey(q), ''])),
  multiple: Object.fromEntries(questions.filter((q) => q.fieldType === SURVEY_FORM_FIELD_TYPE.multiple).map((q) => [questionKey(q), [] as string[]])),
})

/** The answers of one question as rows of the JSON body: a trimmed text, the chosen option, or one row per chosen option; none when unanswered. */
const toAnswerRows = (question: SurveyFormQuestion, v: SurveyAnswerFormValues): SurveyAnswerInput[] => {
  const key = questionKey(question)
  if (question.fieldType === SURVEY_FORM_FIELD_TYPE.text) {
    const text = emptyToUndefined(v.text[key])
    return text === undefined ? [] : [{ questionId: question.id, answerText: text }]
  }
  const chosen = question.fieldType === SURVEY_FORM_FIELD_TYPE.single ? [v.single[key] ?? ''] : (v.multiple[key] ?? [])
  return chosen.map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined).map((optionId) => ({ questionId: question.id, optionId }))
}

/** The JSON body of the save: the answered questions only. */
export const toSurveyResponseInput = (surveyId: number, questions: SurveyFormQuestion[], v: SurveyAnswerFormValues): SurveyResponseInput => ({
  surveyId,
  answers: questions.flatMap((question) => toAnswerRows(question, v)),
})
