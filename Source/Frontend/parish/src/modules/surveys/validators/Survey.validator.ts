import { z } from 'zod'

/**
 * The column sizes of Parish.Survey, Parish.SurveyQuestion and Parish.SurveyQuestionOption (script 102) and the rules of the API validators (`SurveyLimits`,
 * `SurveyQuestionDTOValidator`); the API is authoritative. A choice question has 2 to 20 options; the order is a whole number of at most 6 digits.
 */
export const SURVEY_FIELD_LIMITS = Object.freeze({ name: 100, description: 500, question: 200, option: 50, optionsMin: 2, optionsMax: 20, sortOrderDigits: 6 } as const)

/** The field types of a question as the texts of the dialog's choice (the API's `SurveyFieldType`). */
export const SURVEY_FIELD_TYPE = Object.freeze({ text: '1', single: '2', multiple: '3' } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const SURVEY_MESSAGES = Object.freeze({
  nameRequired: 'Survey Name Is Required.',
  nameTooLong: 'Survey Name Must Be 100 Characters Or Fewer.',
  descriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
  questionRequired: 'Question Is Required.',
  questionTooLong: 'Question Must Be 200 Characters Or Fewer.',
  fieldTypeRequired: 'Field Type Is Required.',
  sortOrderInvalid: 'Order Must Be A Positive Number.',
  optionsMisfit: 'The Options Do Not Fit The Field Type.',
  optionsTooMany: 'A Question Can Have At Most 20 Options.',
  optionRequired: 'Option Is Required.',
  optionTooLong: 'Option Must Be 50 Characters Or Fewer.',
} as const)

const ORDER = /^\d{1,6}$/

const text = (max: number, message: string) => z.string().trim().max(max, message)

/** The schema of the survey form: a preview of the API validator with the same texts; the server also checks that the name is free in the parish. */
export const surveySchema = z.object({
  name: text(SURVEY_FIELD_LIMITS.name, SURVEY_MESSAGES.nameTooLong).min(1, SURVEY_MESSAGES.nameRequired),
  description: text(SURVEY_FIELD_LIMITS.description, SURVEY_MESSAGES.descriptionTooLong),
  isActive: z.boolean(),
})

/** Tells whether a field type (as the dialog's text) asks for options. */
export const isChoiceFieldType = (fieldType: string): boolean => fieldType === SURVEY_FIELD_TYPE.single || fieldType === SURVEY_FIELD_TYPE.multiple

/**
 * The schema of the question dialog: the text, the field type, the order (empty for the next one) and, for a choice question only, 2 to 20 options, each
 * required, within its column and different from the others (ignoring case and outer spaces, as the database compares them). The options of a text question
 * are not checked (they are not sent). The server checks again, and also that the text is free in the survey.
 */
export const surveyQuestionSchema = z
  .object({
    questionText: text(SURVEY_FIELD_LIMITS.question, SURVEY_MESSAGES.questionTooLong).min(1, SURVEY_MESSAGES.questionRequired),
    fieldType: z.string().min(1, SURVEY_MESSAGES.fieldTypeRequired),
    isRequired: z.boolean(),
    sortOrder: z.string().trim().refine((value) => value === '' || (ORDER.test(value) && /[1-9]/.test(value)), SURVEY_MESSAGES.sortOrderInvalid),
    options: z.array(z.object({ text: z.string() })),
  })
  .superRefine((v, ctx) => {
    if (!isChoiceFieldType(v.fieldType)) return
    if (v.options.length < SURVEY_FIELD_LIMITS.optionsMin) {
      ctx.addIssue({ code: 'custom', path: ['options'], message: SURVEY_MESSAGES.optionsMisfit })
    }
    if (v.options.length > SURVEY_FIELD_LIMITS.optionsMax) {
      ctx.addIssue({ code: 'custom', path: ['options'], message: SURVEY_MESSAGES.optionsTooMany })
    }
    const seen = new Set<string>()
    v.options.forEach((option, index) => {
      const value = option.text.trim()
      if (value === '') ctx.addIssue({ code: 'custom', path: ['options', index, 'text'], message: SURVEY_MESSAGES.optionRequired })
      else if (value.length > SURVEY_FIELD_LIMITS.option) ctx.addIssue({ code: 'custom', path: ['options', index, 'text'], message: SURVEY_MESSAGES.optionTooLong })
      else if (seen.has(value.toLowerCase())) ctx.addIssue({ code: 'custom', path: ['options', index, 'text'], message: SURVEY_MESSAGES.optionsMisfit })
      seen.add(value.toLowerCase())
    })
  })
