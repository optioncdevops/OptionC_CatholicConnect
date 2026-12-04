import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { formatDateTime, formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  EvaluationAnswer,
  EvaluationAnswerValues,
  EvaluationEventCounts,
  EvaluationForm,
  EvaluationFormValues,
  EvaluationInput,
  EvaluationOption,
  EvaluationQuery,
  EvaluationReportOption,
  EvaluationRow,
  EvaluationState,
} from '../types/Evaluation.types'
import { EVALUATION_QUESTION_TYPE } from '../validators/Evaluation.validator'

/** The router state of `/evaluate-event` and `/event-evaluation-results` when it holds an event, else `undefined`. */
export const toEvaluationState = (state: unknown): EvaluationState | undefined => {
  const eventId = toPositiveInt(idToText((state as Partial<EvaluationState> | null | undefined)?.eventId))
  return eventId === undefined ? undefined : { eventId }
}

/** The query of the evaluation list from the table state (sort keys `start`, `name`). */
export const toEvaluationQuery = (state: TableState): EvaluationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The start of an event as the list shows it. */
export const startsAtText = (row: Pick<EvaluationRow, 'startsAt'>): string => formatDateTime(row.startsAt)

/** The empty-list help: how many events are happening now and how many are still to come (page copy; nothing the API says). */
export const emptyEvaluationText = (counts: EvaluationEventCounts | undefined): string =>
  counts === undefined ? 'Only completed events are listed here: an event is completed once its end date has passed (the same Completed shown on the Events page); a cancelled event is not listed.' : `You have ${counts.ongoing} ongoing and ${counts.upcoming} upcoming events. Only completed events are listed here: an event is completed once its end date has passed (the same completed shown on the events page); a cancelled event is not listed.`

/** When the signed-in user evaluated the event, or that they have not yet. */
export const myEvaluationText = (row: Pick<EvaluationRow, 'myEvaluationAt'>): string => (row.myEvaluationAt === null ? 'Not Yet' : formatUtcDateTime(row.myEvaluationAt))

/** The moment a staff user evaluated the event, as a table shows it. */
export const submittedText = (value: string): string => formatUtcDateTime(value)

/** The options of a choice question as the options of a radio or checkbox group (the id as text); all disabled when the form is read only. */
export const toAnswerOptions = (options: readonly EvaluationOption[], disabled: boolean): Option[] => options.map((option) => ({ value: idToText(option.id), label: option.text, disabled }))

/** The label of one option of the results: its text and how many answers chose it (`Yes (12)`). */
export const optionCountLabel = (option: EvaluationReportOption): string => `${option.text} (${idToText(option.count) || '0'})`

/** True for a question that offers options (single or multiple choice). */
export const isChoiceQuestion = (questionType: number): boolean => questionType === EVALUATION_QUESTION_TYPE.single || questionType === EVALUATION_QUESTION_TYPE.multiple

/** The answer form from the evaluation form: one entry per question, filled from the user's own earlier answers. */
export const toFormValues = (form: EvaluationForm): EvaluationFormValues => ({
  answers: form.survey.questions.map((question): EvaluationAnswerValues => {
    const answer = form.answers.find((candidate) => candidate.questionId === question.id)
    const optionIds = (answer?.optionIds ?? []).map((optionId) => idToText(optionId))
    return { questionId: question.id, single: optionIds[0] ?? '', multiple: optionIds, text: answer?.answerText ?? '' }
  }),
})

/** The body of the save: the form that was shown and one answer per answered question (an unanswered optional question is left out). */
export const toInput = (form: EvaluationForm, values: EvaluationFormValues): EvaluationInput => {
  const answers: EvaluationAnswer[] = []
  form.survey.questions.forEach((question, index) => {
    const value = values.answers[index]
    if (!value) return
    if (question.questionType === EVALUATION_QUESTION_TYPE.text) {
      const text = emptyToUndefined(value.text)
      if (text !== undefined) answers.push({ questionId: question.id, optionIds: [], answerText: text })
    } else {
      const chosen = question.questionType === EVALUATION_QUESTION_TYPE.single ? (value.single === '' ? [] : [value.single]) : value.multiple
      const optionIds = chosen.map((optionId) => toPositiveInt(optionId) ?? 0)
      if (optionIds.length > 0) answers.push({ questionId: question.id, optionIds, answerText: null })
    }
  })
  return { surveyId: form.survey.id, answers }
}
