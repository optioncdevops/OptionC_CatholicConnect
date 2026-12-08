/** One row of Form Templates (`FormTemplate/GetFormTemplates`); `updatedAt` is a UTC instant without `Z`. */
export interface FormTemplateRow {
  id: number
  name: string
  questionCount: number
  updatedAt: string
}

/** An answer option of a question as the API sends and takes it; `id` is null (or left out) for a new option. */
export interface FormQuestionOption {
  id?: number | null
  text: string
  isScreenOut: boolean
}

/**
 * A question of a form as the API sends and takes it (`Question` of the contract). `kind`: 1 Short Text, 2 Long Text, 3 Yes / No, 4 Single Choice, 5 Multiple
 * Choice, 6 Number, 7 Date, 8 File, 9 Link; only 3, 4 and 5 have options. The array order is the order. A template's ids are its own.
 */
export interface FormQuestion {
  id?: number | null
  kind: number
  text: string
  helpText?: string | null
  isRequired: boolean
  options: FormQuestionOption[]
}

/** One form template (`FormTemplate/GetFormTemplate`): the résumé and cover-letter modes (1 Required, 2 Optional, 3 Hidden) and the questions. */
export interface FormTemplateDetail {
  id: number
  name: string
  resumeMode: number
  coverLetterMode: number
  questions: FormQuestion[]
}

/** The JSON body of `FormTemplate/SaveFormTemplate`. */
export interface FormTemplateInput {
  name: string
  resumeMode: number
  coverLetterMode: number
  questions: FormQuestion[]
}

/** The JSON body of `FormTemplate/UpdateFormTemplate` (the set of questions is replaced; ids of existing questions and options sent back). */
export interface FormTemplateUpdateInput extends FormTemplateInput {
  id: number
}

/** An option of a question in the builder (`optionId` null for a new option). */
export interface QuestionOptionFormValues {
  optionId: number | null
  text: string
  isScreenOut: boolean
}

/** A question in the builder: the kind as text (a select value), `questionId` null for a new question. */
export interface QuestionFormValues {
  questionId: number | null
  kind: string
  text: string
  helpText: string
  isRequired: boolean
  options: QuestionOptionFormValues[]
}

/** The values of the Add / Edit Form Template page; the modes are kept as text (`'1'` Required, `'2'` Optional, `'3'` Hidden). */
export interface FormTemplateFormValues {
  name: string
  resumeMode: string
  coverLetterMode: string
  questions: QuestionFormValues[]
}
