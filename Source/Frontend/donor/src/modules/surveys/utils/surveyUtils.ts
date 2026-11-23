import type { FieldErrors } from 'react-hook-form'
import type { Option } from '@app/components/form'
import type { TableState } from '@app/components/dataTable'
import { formatAmount } from '@app/utilities/format'
import { idToText, intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AnswerQuestion, ReportEvent, ReportOption, ReportQuestion, ReportSurvey, SurveyAnswerFormValues, SurveyAnswerSaveInput, SurveyAnswersState, SurveyCreateInput,
  SurveyDetail, SurveyEditorState, SurveyEventOption, SurveyFormValues, SurveyLinkReturnState, SurveyQuestionFormValues, SurveyQuestionInput, SurveyReportFilter,
  SurveyRespondent, SurveyRespondentQuery, SurveyResponseState, SurveyShareInput, SurveySharePickerQuery, SurveyToAnswer, SurveyTokenInput, SurveyUpdateInput,
} from '../types/Survey.types'
import { SURVEY_FIELD_LIMITS, SURVEY_QUESTION_TYPES, isAnswered, isChoiceType } from '../validators/Survey.validator'

/** The survey paths: the list by role (Admin 212, Donor 308), the editors, the answer page, the answered details, the settings (Admin 224), the reports, the dashboard. */
export const SURVEY_PATHS = Object.freeze({
  list: '/surveys',
  editor: '/survey-editor',
  defaultSurvey: '/default-survey',
  response: '/survey-response',
  answers: '/survey-answers',
  settings: '/survey-settings',
  dashboard: '/dashboard',
  /** Survey Report (Admin, menu 222). */
  report: '/survey-report',
  /** Default Survey Report (SuperAdmin, menu 108). */
  defaultReport: '/default-survey-report',
  /** The pages a survey link leads to before sign-in. */
  signIn: '/login',
  signUp: '/sign-up',
} as const)

/** The roles of the Donor app (`Donor.Role`): the SuperAdmin, the Admin of an organisation and a Donor. */
export const SURVEY_ROLES = Object.freeze({ superAdmin: 1, admin: 2, donor: 3 } as const)

/** The question types of the Question Type select (legacy order). */
export const QUESTION_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: idToText(SURVEY_QUESTION_TYPES.textbox), label: 'Textbox' },
  { value: idToText(SURVEY_QUESTION_TYPES.singleChoice), label: 'Single Choice' },
  { value: idToText(SURVEY_QUESTION_TYPES.multipleChoice), label: 'Multiple Choice' },
])

/** The events as options. */
export const eventOptions = (events: readonly SurveyEventOption[]): Option[] => events.map((event) => ({ value: idToText(event.eventId), label: event.eventName }))

/** Two empty option slots: the two required inputs of a choice question. */
const emptyOptions = () => Array.from({ length: SURVEY_FIELD_LIMITS.optionsMin }, () => ({ optionText: '' }))

/** A new question (Textbox, two empty option slots); `sequence` makes its row key unique on the page. */
export const emptyQuestion = (sequence: number): SurveyQuestionFormValues => ({
  rowKey: `New${String(sequence)}`,
  questionId: 0,
  hasAnswers: false,
  questionText: '',
  questionType: idToText(SURVEY_QUESTION_TYPES.textbox),
  options: emptyOptions(),
})

/** A new survey: no title, no event, one empty question. */
export const emptySurvey = (): SurveyFormValues => ({ surveyTitle: '', eventId: '', questions: [emptyQuestion(1)] })

/** The editor values of a saved survey (a Textbox question keeps two empty option slots). */
export const toSurveyFormValues = (survey: SurveyDetail): SurveyFormValues => ({
  surveyTitle: survey.surveyTitle,
  eventId: idToText(survey.eventId),
  questions: survey.questions.map((question) => ({
    rowKey: `Question${String(question.questionId)}`,
    questionId: question.questionId,
    hasAnswers: question.hasAnswers,
    questionText: question.questionText,
    questionType: idToText(question.questionType),
    options: question.options.length > 0 ? question.options.map((option) => ({ optionText: option.optionText })) : emptyOptions(),
  })),
})

/** The questions of a Create or Update body, in display order; a Textbox sends no option. */
const toQuestionInputs = (values: SurveyFormValues): SurveyQuestionInput[] => values.questions.map((question) => {
  const questionType = toPositiveInt(question.questionType) ?? 0
  return {
    questionId: question.questionId,
    questionText: question.questionText.trim(),
    questionType,
    options: isChoiceType(questionType) ? question.options.map((option) => ({ optionText: option.optionText.trim() })) : [],
  }
})

/** The body of `Survey/Create` (the default survey has no event). */
export const toCreateInput = (values: SurveyFormValues, isDefault: boolean): SurveyCreateInput => ({
  eventId: isDefault ? undefined : toPositiveInt(values.eventId),
  surveyTitle: values.surveyTitle.trim(),
  questions: toQuestionInputs(values),
})

/** The body of `Survey/Update`. */
export const toUpdateInput = (surveyId: number, values: SurveyFormValues): SurveyUpdateInput => ({
  surveyId,
  surveyTitle: values.surveyTitle.trim(),
  questions: toQuestionInputs(values),
})

/** The survey an edit was opened for, from `location.state`; `undefined` for a create. */
export const surveyIdFromState = (state: unknown): number | undefined => {
  const surveyId = (state as SurveyEditorState | null)?.surveyId
  return typeof surveyId === 'number' && surveyId > 0 ? surveyId : undefined
}

/** The survey and event of `/survey-response`, from `location.state`; `undefined` when the state is missing. */
export const responseFromState = (state: unknown): SurveyResponseState | undefined => {
  const value = state as Partial<SurveyResponseState> | null
  if (typeof value?.surveyId !== 'number' || typeof value.eventId !== 'number' || value.surveyId <= 0 || value.eventId <= 0) return undefined
  return { surveyId: value.surveyId, eventId: value.eventId, readOnly: value.readOnly === true }
}

/** The text of the question header: "Question 1". */
export const questionLabel = (index: number): string => `Question ${String(index + 1)}`

/** The label of an option input: "Option 1". */
export const optionLabel = (index: number): string => `Option ${String(index + 1)}`

/** The options of a question to answer as choices (the value is the option id). */
export const answerOptions = (question: AnswerQuestion, disabled: boolean): Option[] =>
  question.options.map((option) => ({ value: idToText(option.optionId), label: option.optionText, disabled }))

/** The answer form of a survey: empty to answer, or filled from the donor's saved answers to read. */
export const toAnswerFormValues = (survey: SurveyToAnswer): SurveyAnswerFormValues => ({
  answers: survey.questions.map((question) => {
    const given = survey.answers.find((answer) => answer.questionId === question.questionId)
    const optionIds = (given?.optionIds ?? []).map(intToText)
    return { questionId: question.questionId, questionType: question.questionType, answerText: given?.answerText ?? '', optionId: optionIds[0] ?? '', optionIds }
  }),
})

/** The body of `SurveyAnswer/Save`: only the answered questions, the text for a Textbox and the options for a choice. */
export const toAnswerSaveInput = (survey: SurveyToAnswer, values: SurveyAnswerFormValues): SurveyAnswerSaveInput => ({
  surveyId: survey.surveyId,
  eventId: survey.eventId,
  answers: values.answers.filter(isAnswered).map((line) => {
    if (line.questionType === SURVEY_QUESTION_TYPES.singleChoice) return { questionId: line.questionId, optionIds: [toPositiveInt(line.optionId) ?? 0] }
    if (line.questionType === SURVEY_QUESTION_TYPES.multipleChoice) return { questionId: line.questionId, optionIds: line.optionIds.map((id) => toPositiveInt(id) ?? 0) }
    return { questionId: line.questionId, answerText: line.answerText.trim() }
  }),
})

/** The questions a donor may answer: the live ones only. */
export const liveSurvey = (survey: SurveyToAnswer): SurveyToAnswer => ({ ...survey, questions: survey.questions.filter((question) => !question.isRemoved) })

/** The message of the option count of question `index` (the `questions.{index}.options` error), if any. */
export const optionsErrorOf = (errors: FieldErrors<SurveyFormValues>, index: number): string | undefined => {
  const options = errors.questions?.[index]?.options
  return options?.message ?? options?.root?.message
}

/** The state text beside a Survey Settings switch (legacy Enable / Disable labels). */
export const switchStateText = (enabled: boolean): string => (enabled ? 'Enabled' : 'Disabled')

//#region Reports

/** The name of the report workbook (`SurveyReport/Export`; the API sends the same name). */
export const SURVEY_REPORT_FILE_NAME = 'SurveyReport.xlsx'

/** The value of the "All" choice of the report filters. */
export const ALL_VALUE = ''

/** The page title of the report by its path: Default Survey Report (SuperAdmin) or Survey Report (Admin). */
export const reportTitleOf = (pathname: string): string => (pathname === SURVEY_PATHS.defaultReport ? 'Default Survey Report' : 'Survey Report')

/** The survey and event of `/survey-answers`, from `location.state`; `undefined` when the state is missing. */
export const answersFromState = (state: unknown): SurveyAnswersState | undefined => {
  const value = state as Partial<SurveyAnswersState> | null
  if (typeof value?.surveyId !== 'number' || value.surveyId <= 0) return undefined
  return { surveyId: value.surveyId, eventId: typeof value.eventId === 'number' && value.eventId > 0 ? value.eventId : undefined }
}

/** The surveys as options of the Survey Name select. */
export const reportSurveyOptions = (surveys: readonly ReportSurvey[]): Option[] =>
  surveys.map((survey) => ({ value: idToText(survey.surveyId), label: survey.surveyTitle }))

/** All, then the questions of the survey (the Question Name select). */
export const reportQuestionOptions = (questions: readonly ReportQuestion[]): Option[] =>
  [{ value: ALL_VALUE, label: 'All' }, ...questions.map((question, index) => ({ value: idToText(question.questionId), label: `${String(index + 1)}. ${question.questionText}` }))]

/** All, then the events that answered the survey (the Event select). */
export const reportEventOptions = (events: readonly ReportEvent[]): Option[] =>
  [{ value: ALL_VALUE, label: 'All' }, ...events.map((event) => ({ value: idToText(event.eventId), label: event.eventName }))]

/** All, then the options of a choice question (the Options filter of a question). */
export const reportOptionOptions = (question: ReportQuestion): Option[] =>
  [{ value: ALL_VALUE, label: 'All' }, ...question.options.map((option) => ({ value: idToText(option.optionId), label: option.optionText }))]

/** The filter of `GetSummary` and `Export` from the select values (an empty value means all). */
export const toReportFilter = (surveyId: number, eventId: string, questionId = ALL_VALUE): SurveyReportFilter => ({
  surveyId,
  eventId: toPositiveInt(eventId),
  questionId: toPositiveInt(questionId),
})

/** One option of the summary table: "Good - 2 (50.00%)". */
export const optionSummaryText = (option: ReportOption): string =>
  `${option.optionText} - ${intToText(option.answeredCount)} (${formatAmount(option.percentage)}%)`

/** The question number and text of a report heading: "Question 1". */
export const reportQuestionTitle = (index: number): string => `Question ${String(index + 1)}`

/** The answer of a respondent to one question: the text, or the chosen option texts joined by ", " (`-` when none). */
export const answerTextOf = (respondent: SurveyRespondent, question: ReportQuestion): string => {
  const answer = respondent.answers.find((item) => item.questionId === question.questionId)
  if (!answer) return '-'
  if (!isChoiceType(question.questionType)) return joinFilled([answer.answerText])
  return joinFilled(answer.optionIds.map((optionId) => question.options.find((option) => option.optionId === optionId)?.optionText))
}

/** The query of `GetRespondents` from the table state and the filters (an option only with a question). */
export const toRespondentQuery = (state: TableState, filter: SurveyReportFilter, optionId?: number): SurveyRespondentQuery => ({
  ...filter,
  optionId: filter.questionId === undefined ? undefined : optionId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search.trim() || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

//#endregion

//#region Sharing

/** The query of a Send Survey picker from its table state. */
export const toPickerQuery = (surveyId: number, state: TableState): SurveySharePickerQuery => ({
  surveyId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search.trim() || undefined,
})

/** The ids with `id` added when `checked`, or removed. */
export const toggleId = (ids: readonly number[], id: number, checked: boolean): number[] =>
  checked ? (ids.includes(id) ? [...ids] : [...ids, id]) : ids.filter((item) => item !== id)

/** The body of `SurveyShare/Share`. */
export const toShareInput = (surveyId: number, donorIds: readonly number[], groupIds: readonly number[]): SurveyShareInput => ({
  surveyId,
  donorIds: [...donorIds],
  groupIds: [...groupIds],
})

/** The body of `SurveyShare/Resolve` and `SurveyShare/Open`. */
export const toSurveyTokenInput = (token: string): SurveyTokenInput => ({ token })

/** The state that brings the visitor back to this survey link after the sign-in (or the sign-up and then the sign-in). */
export const linkReturnStateOf = (pathname: string): SurveyLinkReturnState => ({ from: pathname })

//#endregion

/** The position of a question in the whole survey (its number stays the same when the Question Name filter shows only it); `fallback` when it is not there. */
export const questionNumberOf = (questions: readonly ReportQuestion[], question: ReportQuestion, fallback: number): number => {
  const position = questions.findIndex((item) => item.questionId === question.questionId)
  return position >= 0 ? position : fallback
}
