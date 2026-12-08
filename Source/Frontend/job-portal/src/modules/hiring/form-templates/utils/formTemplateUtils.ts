import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  FormQuestion, FormTemplateDetail, FormTemplateFormValues, FormTemplateInput, FormTemplateUpdateInput, QuestionFormValues, QuestionOptionFormValues,
} from '../types/FormTemplate.types'
import { QUESTION_KIND, YES_NO_OPTION_TEXTS, hasQuestionOptions, isChoiceKind } from '../validators/FormTemplate.validator'

/** The routes of the module: Form Templates, Add Form Template and Edit Form Template (the id in `location.state`, rule F-22). */
export const FORM_TEMPLATE_PATHS = Object.freeze({ list: '/form-templates', add: '/add-form-template', edit: '/edit-form-template' } as const)

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined`. */
export const formTemplateIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

//#region List
/** The sort column the API whitelists for each sortable column of the table (`Name`, `UpdatedAt`). */
const SORT_COLUMNS: Readonly<Record<string, string>> = Object.freeze({ name: 'Name', updatedAt: 'UpdatedAt' })

/** The query of the table. */
export const toFormTemplateQuery = (state: TableState): PageQuery => {
  const sort = state.sorting[0]
  return {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: emptyToUndefined(state.search),
    sortBy: sort ? SORT_COLUMNS[sort.id] : undefined,
    sortDescending: sort?.desc,
  }
}
//#endregion

//#region Questions
/** A new question of the builder: Short Text, optional, no options. */
export const emptyQuestion = (): QuestionFormValues => ({ questionId: null, kind: QUESTION_KIND.shortText, text: '', helpText: '', isRequired: false, options: [] })

/** A new option of a choice question. */
export const emptyQuestionOption = (): QuestionOptionFormValues => ({ optionId: null, text: '', isScreenOut: false })

/** The options a question gets when its kind changes: Yes and No for Yes / No, the typed options (or two empty ones) for a choice, none for the other kinds. */
export const optionsForKind = (kind: string, previousKind: string, current: readonly QuestionOptionFormValues[]): QuestionOptionFormValues[] => {
  if (kind === QUESTION_KIND.yesNo) return YES_NO_OPTION_TEXTS.map((text) => ({ optionId: null, text, isScreenOut: false }))
  if (isChoiceKind(kind)) return isChoiceKind(previousKind) ? [...current] : [emptyQuestionOption(), emptyQuestionOption()]
  return []
}

/** The builder's questions from the API's. */
const toQuestionFormValues = (questions: readonly FormQuestion[]): QuestionFormValues[] =>
  questions.map((q) => ({
    questionId: q.id ?? null,
    kind: idToText(q.kind),
    text: q.text,
    helpText: q.helpText ?? '',
    isRequired: q.isRequired,
    options: q.options.map((option) => ({ optionId: option.id ?? null, text: option.text, isScreenOut: option.isScreenOut })),
  }))

/** The API's questions from the builder's: trimmed texts, help text `null` when blank, options only for the kinds that have them (Yes / No as Yes and No). */
const toFormQuestions = (questions: readonly QuestionFormValues[]): FormQuestion[] =>
  questions.map((q) => ({
    id: q.questionId,
    kind: toPositiveInt(q.kind) ?? 0,
    text: q.text.trim(),
    helpText: emptyToUndefined(q.helpText.trim()) ?? null,
    isRequired: q.isRequired,
    options: hasQuestionOptions(q.kind)
      ? q.options.map((option, i) => ({
        id: option.optionId,
        text: q.kind === QUESTION_KIND.yesNo ? YES_NO_OPTION_TEXTS[i] ?? option.text : option.text.trim(),
        isScreenOut: option.isScreenOut,
      }))
      : [],
  }))

/** The message of a field-array error: its own, or the one react-hook-form keeps under `root` when the array also holds field errors. */
export const arrayErrorMessage = (error: unknown): string | undefined => {
  if (typeof error !== 'object' || error === null) return undefined
  if ('message' in error && typeof error.message === 'string' && error.message !== '') return error.message
  if (!('root' in error) || typeof error.root !== 'object' || error.root === null || !('message' in error.root)) return undefined
  return typeof error.root.message === 'string' ? error.root.message : undefined
}
//#endregion

//#region Form
/** A new template: résumé required, cover letter optional (as a new job), no questions. */
export const emptyFormTemplate = (): FormTemplateFormValues => ({ name: '', resumeMode: '1', coverLetterMode: '2', questions: [] })

/** Fills the edit form from the API answer. */
export const toFormTemplateFormValues = (template: FormTemplateDetail): FormTemplateFormValues => ({
  name: template.name,
  resumeMode: idToText(template.resumeMode),
  coverLetterMode: idToText(template.coverLetterMode),
  questions: toQuestionFormValues(template.questions),
})

/** The JSON body of an add. */
export const toFormTemplateInput = (v: FormTemplateFormValues): FormTemplateInput => ({
  name: v.name.trim(),
  resumeMode: toPositiveInt(v.resumeMode) ?? 0,
  coverLetterMode: toPositiveInt(v.coverLetterMode) ?? 0,
  questions: toFormQuestions(v.questions),
})

/** The JSON body of a change. */
export const toFormTemplateUpdateInput = (id: number, v: FormTemplateFormValues): FormTemplateUpdateInput => ({ ...toFormTemplateInput(v), id })
//#endregion
