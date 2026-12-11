import { z } from 'zod'

/**
 * The limits of `FormLimits` (Job Portal API, phase JP1b design section 2); the API validator and the SQL procedure are authoritative. The question rules are
 * the same as the job form's (`hiring/jobs`, `Job.validator.ts`): a module never imports another module, so they are kept in both.
 */
export const QUESTION_LIMITS = Object.freeze({
  questionsMax: 20,
  optionsMin: 2,
  optionsMax: 20,
  text: 300,
  helpText: 500,
  option: 150,
  templateName: 100,
} as const)

/** The kinds of a question (`QuestionKind`), as select values. */
export const QUESTION_KIND = Object.freeze({
  shortText: '1', longText: '2', yesNo: '3', singleChoice: '4', multipleChoice: '5', number: '6', date: '7', file: '8', link: '9',
} as const)

/** The Kind choices of a question. */
export const QUESTION_KIND_OPTIONS = Object.freeze([
  { value: QUESTION_KIND.shortText, label: 'Short Text' },
  { value: QUESTION_KIND.longText, label: 'Long Text' },
  { value: QUESTION_KIND.yesNo, label: 'Yes / No' },
  { value: QUESTION_KIND.singleChoice, label: 'Single Choice' },
  { value: QUESTION_KIND.multipleChoice, label: 'Multiple Choice' },
  { value: QUESTION_KIND.number, label: 'Number' },
  { value: QUESTION_KIND.date, label: 'Date' },
  { value: QUESTION_KIND.file, label: 'File' },
  { value: QUESTION_KIND.link, label: 'Link' },
] as const)

/** The mode of a part of the application form (résumé, cover letter): 1 Required, 2 Optional, 3 Hidden. */
export const FORM_FIELD_MODE_OPTIONS = Object.freeze([
  { value: '1', label: 'Required' },
  { value: '2', label: 'Optional' },
  { value: '3', label: 'Hidden' },
] as const)

/** The two options of a Yes / No question, in this order (the server stores these texts). */
export const YES_NO_OPTION_TEXTS = Object.freeze(['Yes', 'No'] as const)

/** True when the poster writes the options of a question of this kind (Single Choice, Multiple Choice). */
export const isChoiceKind = (kind: string): boolean => kind === QUESTION_KIND.singleChoice || kind === QUESTION_KIND.multipleChoice

/** True when a question of this kind has options (Yes / No, Single Choice, Multiple Choice). */
export const hasQuestionOptions = (kind: string): boolean => kind === QUESTION_KIND.yesNo || isChoiceKind(kind)

/** The help texts that state a limit, built from `QUESTION_LIMITS` (body text, sentence case). */
export const QUESTION_HINTS = Object.freeze({
  questions: `Seekers answer these questions when they apply in Job Portal: at most ${String(QUESTION_LIMITS.questionsMax)} questions, in the order shown.`,
  text: `At most ${String(QUESTION_LIMITS.text)} characters.`,
  helpText: `At most ${String(QUESTION_LIMITS.helpText)} characters, shown under the question.`,
  options: `${String(QUESTION_LIMITS.optionsMin)} to ${String(QUESTION_LIMITS.optionsMax)} options of at most ${String(QUESTION_LIMITS.option)} characters each. Tick Screen Out on an answer that does not qualify: the application is still sent, marked Not qualified.`,
  yesNo: 'Tick Screen Out on the answer that does not qualify: the application is still sent, marked Not qualified.',
  templateName: `At most ${String(QUESTION_LIMITS.templateName)} characters, unique among your templates.`,
} as const)

/** The texts of the rules: the texts of `JobPortalMessageCatalog`, copied exactly (sentence case, backend rule 0.27). */
export const FORM_TEMPLATE_MESSAGES = Object.freeze({
  templateNameRequired: `Template name is required and must be at most ${String(QUESTION_LIMITS.templateName)} characters.`,
  formModeInvalid: 'Choose Required, Optional or Hidden.',
  tooManyQuestions: `A form can have at most ${String(QUESTION_LIMITS.questionsMax)} questions.`,
  kindInvalid: 'Choose a question type from the list.',
  textRequired: `Question text is required and must be at most ${String(QUESTION_LIMITS.text)} characters.`,
  helpTextTooLong: `Help text must be at most ${String(QUESTION_LIMITS.helpText)} characters.`,
  optionsCount: `A choice question needs ${String(QUESTION_LIMITS.optionsMin)} to ${String(QUESTION_LIMITS.optionsMax)} options.`,
  optionTextRequired: `Each option text is required and must be at most ${String(QUESTION_LIMITS.option)} characters.`,
  optionsNotUnique: 'Option texts must be unique within a question.',
  yesNoOptions: 'A Yes / No question has exactly two options, Yes and No.',
  allScreenOut: 'At least one option of a question must not screen out the applicant.',
} as const)

/** A choice that must be one of the options. */
const oneOf = (options: readonly { value: string }[], message: string) => z.string().refine((value) => options.some((option) => option.value === value), message)

/** One option in the builder (its text is checked by the question, which knows the kind). */
const questionOptionSchema = z.object({ optionId: z.number().nullable(), text: z.string(), isScreenOut: z.boolean() })

/** One question: kind, text, help text, and the option rules of its kind. */
const questionSchema = z
  .object({
    questionId: z.number().nullable(),
    kind: oneOf(QUESTION_KIND_OPTIONS, FORM_TEMPLATE_MESSAGES.kindInvalid),
    text: z.string().trim().min(1, FORM_TEMPLATE_MESSAGES.textRequired).max(QUESTION_LIMITS.text, FORM_TEMPLATE_MESSAGES.textRequired),
    helpText: z.string().trim().max(QUESTION_LIMITS.helpText, FORM_TEMPLATE_MESSAGES.helpTextTooLong),
    isRequired: z.boolean(),
    options: z.array(questionOptionSchema),
  })
  .superRefine((q, ctx) => {
    if (!hasQuestionOptions(q.kind)) return
    const texts = q.options.map((option) => option.text.trim())
    if (q.kind === QUESTION_KIND.yesNo) {
      if (texts.length !== YES_NO_OPTION_TEXTS.length || texts.some((text, i) => text !== YES_NO_OPTION_TEXTS[i])) ctx.addIssue({ code: 'custom', path: ['options'], message: FORM_TEMPLATE_MESSAGES.yesNoOptions })
    } else {
      if (texts.length < QUESTION_LIMITS.optionsMin || texts.length > QUESTION_LIMITS.optionsMax) ctx.addIssue({ code: 'custom', path: ['options'], message: FORM_TEMPLATE_MESSAGES.optionsCount })
      texts.forEach((text, i) => {
        if (text.length === 0 || text.length > QUESTION_LIMITS.option) ctx.addIssue({ code: 'custom', path: ['options', i, 'text'], message: FORM_TEMPLATE_MESSAGES.optionTextRequired })
      })
      const filled = texts.filter((text) => text !== '').map((text) => text.toLowerCase())
      if (new Set(filled).size !== filled.length) ctx.addIssue({ code: 'custom', path: ['options'], message: FORM_TEMPLATE_MESSAGES.optionsNotUnique })
    }
    if (q.options.length > 0 && q.options.every((option) => option.isScreenOut)) ctx.addIssue({ code: 'custom', path: ['options'], message: FORM_TEMPLATE_MESSAGES.allScreenOut })
  })

/** The schema of the Add / Edit Form Template page: a preview of the API validator with the same texts. */
export const formTemplateSchema = z.object({
  name: z.string().trim().min(1, FORM_TEMPLATE_MESSAGES.templateNameRequired).max(QUESTION_LIMITS.templateName, FORM_TEMPLATE_MESSAGES.templateNameRequired),
  resumeMode: oneOf(FORM_FIELD_MODE_OPTIONS, FORM_TEMPLATE_MESSAGES.formModeInvalid),
  coverLetterMode: oneOf(FORM_FIELD_MODE_OPTIONS, FORM_TEMPLATE_MESSAGES.formModeInvalid),
  questions: z.array(questionSchema).max(QUESTION_LIMITS.questionsMax, FORM_TEMPLATE_MESSAGES.tooManyQuestions),
})
