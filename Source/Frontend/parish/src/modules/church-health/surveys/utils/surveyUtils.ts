import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Survey,
  SurveyFieldType,
  SurveyFormValues,
  SurveyInput,
  SurveyQuery,
  SurveyQuestion,
  SurveyQuestionFormValues,
  SurveyQuestionInput,
  SurveyQuestionResults,
  SurveyQuestionUpdateInput,
  SurveyTextAnswerQuery,
  SurveyUpdateInput,
} from '../types/Survey.types'
import { SURVEY_FIELD_TYPE, isChoiceFieldType } from '../validators/Survey.validator'

/** The choices of the Field Type control (the legacy Survey_FieldTypes). */
export const SURVEY_FIELD_TYPE_OPTIONS = [
  { value: SURVEY_FIELD_TYPE.text, label: 'Text' },
  { value: SURVEY_FIELD_TYPE.single, label: 'Single Choice' },
  { value: SURVEY_FIELD_TYPE.multiple, label: 'Multiple Choice' },
] as const

/** The name of a field type for the grid. */
export const surveyFieldTypeText = (fieldType: SurveyFieldType): string =>
  SURVEY_FIELD_TYPE_OPTIONS.find((option) => option.value === idToText(fieldType))?.label ?? ''

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined`. */
export const surveyIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state. */
export const toSurveyQuery = (state: TableState): SurveyQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A new survey form: nothing typed, open for answers. */
export const emptySurvey = (): SurveyFormValues => ({ name: '', description: '', isActive: true })

/** Fills the edit form from the API row. */
export const toSurveyFormValues = (survey: Survey): SurveyFormValues => ({ name: survey.name, description: survey.description ?? '', isActive: survey.isActive })

/** The JSON body of an add. */
export const toSurveyInput = (v: SurveyFormValues): SurveyInput => ({ name: v.name.trim(), description: emptyToUndefined(v.description), isActive: v.isActive })

/** The JSON body of an update. */
export const toSurveyUpdateInput = (id: number, v: SurveyFormValues): SurveyUpdateInput => ({ ...toSurveyInput(v), id })

/** A new question: a text question, not required, the next order, two empty option rows ready for a choice question. */
export const emptySurveyQuestion = (): SurveyQuestionFormValues => ({
  questionText: '',
  fieldType: SURVEY_FIELD_TYPE.text,
  isRequired: false,
  sortOrder: '',
  options: [{ text: '' }, { text: '' }],
})

/** Fills the dialog from the API row: the options in their order (a text question keeps two empty rows for a change of type). */
export const toSurveyQuestionFormValues = (question: SurveyQuestion): SurveyQuestionFormValues => ({
  questionText: question.questionText,
  fieldType: idToText(question.fieldType),
  isRequired: question.isRequired,
  sortOrder: idToText(question.sortOrder),
  options: question.options.length > 0 ? question.options.map((option) => ({ text: option.optionText })) : emptySurveyQuestion().options,
})

/** The field type of the dialog as the API value (a text question when nothing valid is chosen; the validator refuses an empty one). */
const toFieldType = (fieldType: string): SurveyFieldType => {
  const value = toPositiveInt(fieldType)
  return value === 2 || value === 3 ? value : 1
}

/** The JSON body of an add: the options of a choice question only, trimmed, in their order. */
export const toSurveyQuestionInput = (surveyId: number, v: SurveyQuestionFormValues): SurveyQuestionInput => ({
  surveyId,
  questionText: v.questionText.trim(),
  fieldType: toFieldType(v.fieldType),
  isRequired: v.isRequired,
  sortOrder: toPositiveInt(v.sortOrder),
  options: isChoiceFieldType(v.fieldType) ? v.options.map((option) => option.text.trim()) : [],
})

/** The JSON body of an update. */
export const toSurveyQuestionUpdateInput = (id: number, surveyId: number, v: SurveyQuestionFormValues): SurveyQuestionUpdateInput => ({ ...toSurveyQuestionInput(surveyId, v), id })

/** The bars of a choice question on the results page: each option with the times it was chosen; a removed option is named as such. */
export const toOptionBars = (question: SurveyQuestionResults) =>
  question.options.map((option) => ({ name: option.isRemoved ? `${option.optionText} (Removed)` : option.optionText, value: option.answerCount }))

/** The query of the text answers of one question from the table state (the latest first; no search or sort). */
export const toTextAnswerQuery = (questionId: number, state: TableState): SurveyTextAnswerQuery => ({
  questionId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
})

/** Tells whether a question of the results is a text question (its answers are listed, not charted). */
export const isTextFieldType = (fieldType: SurveyFieldType): boolean => idToText(fieldType) === SURVEY_FIELD_TYPE.text

/** The title of a question card on the results page: its number and its text. */
export const resultQuestionTitle = (question: SurveyQuestionResults, index: number): string => `${intToText(index + 1)}. ${question.questionText}`

/** The description of a question card on the results page: the field type and how many responses answered it. */
export const resultQuestionDescription = (question: SurveyQuestionResults, responses: number): string =>
  `${surveyFieldTypeText(question.fieldType)}${question.isRequired ? ', required' : ''}; answered in ${intToText(question.answerCount)} of ${intToText(responses)} responses`
