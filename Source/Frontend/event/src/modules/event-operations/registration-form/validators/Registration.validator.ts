import { z } from 'zod'

/** The column sizes and ranges of Event.RegistrationSetting, Event.RegistrationForm and Event.RegistrationQuestion (`RegistrationLimits` of the Event API); the API validator is authoritative. */
export const REGISTRATION_FIELD_LIMITS = Object.freeze({
  title: 100,
  description: 150,
  questions: 30,
  label: 100,
  options: 1000,
  optionCountMin: 2,
  optionCountMax: 20,
  optionValue: 50,
  maxRegistrationsMin: 0,
  maxRegistrationsOpenMin: 1,
  maxRegistrationsMax: 99999,
  maxRegistrationsStep: 1,
} as const)

/** The input types of the API as the form holds them (text): 1 Text, 2 Radio Button, 3 Dropdown, 4 Date, 5 Email, 6 Phone, 7 Number. */
export const REGISTRATION_INPUT_TYPES = Object.freeze({
  text: '1',
  radio: '2',
  dropdown: '3',
  date: '4',
  email: '5',
  phone: '6',
  number: '7',
} as const)

/** The fields every attendee already fills in (First Name, Last Name, Email): a question may not repeat them (the API refuses it too). */
const BUILT_IN_FIELD_LABELS: readonly string[] = ['first name', 'last name', 'email', 'email address']

/** The separator of the input values of a radio button or a dropdown. */
export const REGISTRATION_OPTION_SEPARATOR = ','

/** The texts of the form rules: the same as the API validators (`RegistrationSettingDTOValidator`, `RegistrationFormDTOValidator`, `RegistrationQuestionDTOValidator`). */
export const REGISTRATION_MESSAGES = Object.freeze({
  startDateRequired: 'Registration start date is required.',
  endDateRequired: 'Registration end date is required.',
  startDateInvalid: 'Registration start date is not a valid date.',
  endDateInvalid: 'Registration end date is not a valid date.',
  endBeforeStart: 'Registration end date cannot be before the start date.',
  endAfterEvent: 'The registration period must end no later than the start date of the event.',
  startAfterEvent: 'The registration period must start no later than the start date of the event.',
  maxRegistrationsRequired: 'Max registration count is required.',
  maxRegistrationsRange: 'Max registration count must be between 0 and 99,999.',
  maxRegistrationsMinOpen: 'Max registration count must be at least 1 when registration is open.',
  maxRegistrationsAboveCapacity: 'Max registration count cannot exceed the number of participants of the event.',
  titleRequired: 'Form title is required.',
  titleTooLong: 'Form title must be at most 100 characters.',
  descriptionTooLong: 'Form description must be at most 150 characters.',
  questionsTooMany: 'A registration form can have at most 30 questions.',
  labelDuplicate: 'Each field name can be used only once in the form.',
  labelRequired: 'Field name is required.',
  labelTooLong: 'Field name must be at most 100 characters.',
  inputTypeRequired: 'Input type is required.',
  inputTypeInvalid: 'Input type must be text, radio button, dropdown, date, email, phone or number.',
  labelBuiltIn: 'First name, last name and email are asked automatically. Add only extra questions.',
  optionsRequired: 'Input values are required for a radio button or dropdown.',
  optionsInvalid: 'Input values must be 2 to 20 comma separated values of at most 50 characters each.',
  optionsDuplicate: 'Each input value can be used only once in a question.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

/** True for a radio button or a dropdown: the input types that need input values. */
export const needsOptions = (inputType: string): boolean => inputType === REGISTRATION_INPUT_TYPES.radio || inputType === REGISTRATION_INPUT_TYPES.dropdown

/** True when the input values are 2 to 20 comma separated values of 1 to 50 characters and at most 1000 characters in all (the API rule). */
const areValidOptions = (text: string): boolean => {
  if (text.length > REGISTRATION_FIELD_LIMITS.options) return false
  const values = text.split(REGISTRATION_OPTION_SEPARATOR).map((value) => value.trim())
  return values.length >= REGISTRATION_FIELD_LIMITS.optionCountMin
    && values.length <= REGISTRATION_FIELD_LIMITS.optionCountMax
    && values.every((value) => value.length > 0 && value.length <= REGISTRATION_FIELD_LIMITS.optionValue)
}

/** True when one input value is listed more than once, ignoring letter case (the API rule). */
const hasDuplicateOptions = (text: string): boolean => {
  const values = text.split(REGISTRATION_OPTION_SEPARATOR).map((value) => value.trim().toLowerCase())
  return new Set(values).size !== values.length
}

export const questionSchema = z
  .object({
    questionId: z.number(),
    label: z.string().trim().min(1, REGISTRATION_MESSAGES.labelRequired).max(REGISTRATION_FIELD_LIMITS.label, REGISTRATION_MESSAGES.labelTooLong).refine((value) => !BUILT_IN_FIELD_LABELS.includes(value.toLowerCase()), REGISTRATION_MESSAGES.labelBuiltIn),
    inputType: z.string().min(1, REGISTRATION_MESSAGES.inputTypeRequired).refine((value) => Object.values(REGISTRATION_INPUT_TYPES).some((code) => code === value), REGISTRATION_MESSAGES.inputTypeInvalid),
    options: z.string().trim(),
    isRequired: z.boolean(),
  })
  .superRefine((v, ctx) => {
    if (!needsOptions(v.inputType)) return
    if (v.options === '') ctx.addIssue({ code: 'custom', path: ['options'], message: REGISTRATION_MESSAGES.optionsRequired })
    else if (!areValidOptions(v.options)) ctx.addIssue({ code: 'custom', path: ['options'], message: REGISTRATION_MESSAGES.optionsInvalid })
    else if (hasDuplicateOptions(v.options)) ctx.addIssue({ code: 'custom', path: ['options'], message: REGISTRATION_MESSAGES.optionsDuplicate })
  })

/**
 * Form rules of the registration form editor, a preview of the API validator with the same texts: the title and the description, at most 30
 * questions with field names unique in the form (any letter case), each with a field name, an input type and, for a radio button or a dropdown,
 * its input values.
 */
export const registrationFormSchema = z
  .object({
    title: z.string().trim().min(1, REGISTRATION_MESSAGES.titleRequired).max(REGISTRATION_FIELD_LIMITS.title, REGISTRATION_MESSAGES.titleTooLong),
    description: z.string().trim().max(REGISTRATION_FIELD_LIMITS.description, REGISTRATION_MESSAGES.descriptionTooLong),
    questions: z.array(questionSchema).max(REGISTRATION_FIELD_LIMITS.questions, REGISTRATION_MESSAGES.questionsTooMany),
  })
  .superRefine((v, ctx) => {
    const seen = new Set<string>()
    v.questions.forEach((question, index) => {
      const key = question.label.trim().toLowerCase()
      if (key === '') return
      if (seen.has(key)) ctx.addIssue({ code: 'custom', path: ['questions', index, 'label'], message: REGISTRATION_MESSAGES.labelDuplicate })
      seen.add(key)
    })
  })

/**
 * Form rules of the registration settings, a preview of the API validator with the same texts. When registration is on, both dates are required,
 * the end not before the start and neither after the start date of the event (`eventStartDate`, `yyyy-MM-dd`: registration happens before the event); when it is off the dates are not checked
 * (the API clears them). The max registration count is 0 (no limit) to 99,999.
 */
export const registrationSettingsSchema = (eventStartDate: string, eventCapacity = 0) =>
  z
    .object({
      isRegistrationEnabled: z.boolean(),
      startDate: z.string(),
      endDate: z.string(),
      maxRegistrations: z.number().optional(),
    })
    .superRefine((v, ctx) => {
      const max = v.maxRegistrations
      if (max === undefined) {
        ctx.addIssue({ code: 'custom', path: ['maxRegistrations'], message: REGISTRATION_MESSAGES.maxRegistrationsRequired })
      } else if (!Number.isInteger(max) || max < REGISTRATION_FIELD_LIMITS.maxRegistrationsMin || max > REGISTRATION_FIELD_LIMITS.maxRegistrationsMax) {
        ctx.addIssue({ code: 'custom', path: ['maxRegistrations'], message: REGISTRATION_MESSAGES.maxRegistrationsRange })
      } else if (v.isRegistrationEnabled && max === 0) {
        ctx.addIssue({ code: 'custom', path: ['maxRegistrations'], message: REGISTRATION_MESSAGES.maxRegistrationsMinOpen })
      } else if (v.isRegistrationEnabled && eventCapacity > 0 && max > eventCapacity) {
        ctx.addIssue({ code: 'custom', path: ['maxRegistrations'], message: REGISTRATION_MESSAGES.maxRegistrationsAboveCapacity })
      }
      if (!v.isRegistrationEnabled) return
      const startOk = DATE_PATTERN.test(v.startDate)
      const endOk = DATE_PATTERN.test(v.endDate)
      if (v.startDate === '') ctx.addIssue({ code: 'custom', path: ['startDate'], message: REGISTRATION_MESSAGES.startDateRequired })
      else if (!startOk) ctx.addIssue({ code: 'custom', path: ['startDate'], message: REGISTRATION_MESSAGES.startDateInvalid })
      if (v.endDate === '') ctx.addIssue({ code: 'custom', path: ['endDate'], message: REGISTRATION_MESSAGES.endDateRequired })
      else if (!endOk) ctx.addIssue({ code: 'custom', path: ['endDate'], message: REGISTRATION_MESSAGES.endDateInvalid })
      if (startOk && DATE_PATTERN.test(eventStartDate) && v.startDate > eventStartDate) ctx.addIssue({ code: 'custom', path: ['startDate'], message: REGISTRATION_MESSAGES.startAfterEvent })
      if (startOk && endOk && v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: REGISTRATION_MESSAGES.endBeforeStart })
      else if (endOk && DATE_PATTERN.test(eventStartDate) && v.endDate > eventStartDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: REGISTRATION_MESSAGES.endAfterEvent })
    })
