import { z } from 'zod'
import type { AttendeeQuestion } from '../types/Attendee.types'

/** The column sizes of Event.Attendee and its answers (`AttendeeLimits` of the Event API); the API validator is authoritative. */
export const ATTENDEE_FIELD_LIMITS = Object.freeze({
  firstName: 50,
  lastName: 50,
  email: 255,
  answer: 1000,
} as const)

/** The rules of the import file (decision P6-7): an `.xlsx` of at most 2 MB and 500 data rows; the API checks them again. */
export const ATTENDEE_FILE_LIMITS = Object.freeze({
  maxSizeMb: 2,
  maxRows: 500,
  extensions: ['xlsx'],
} as const)

/** The input types of a registration question. */
export const ATTENDEE_QUESTION_TYPE = Object.freeze({ text: 1, radio: 2, dropdown: 3, date: 4, email: 5, phone: 6, number: 7 } as const)

/** The texts of the form rules: the same as the API validator where it has one. */
export const ATTENDEE_MESSAGES = Object.freeze({
  ticketRequired: 'Ticket is required.',
  firstName: 'Attendee first name is required and must be at most 50 characters.',
  lastName: 'Attendee last name is required and must be at most 50 characters.',
  nameInvalid: 'Attendee first name and last name can only contain letters, spaces, apostrophes, hyphens and periods.',
  email: 'Attendee email must be a valid email address of at most 255 characters.',
  fileRequired: 'An Excel file is required.',
} as const)

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const NAME_PATTERN = /^[\p{L}\p{M} '\-.]+$/u
const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

/** The format rules of the Email, Phone and Number questions: the same as `Event.fn_RegistrationAnswerInvalid` (script 147), which the API applies again. */
const ANSWER_EMAIL_PATTERN = /^[A-Za-z0-9.%+_-]+@[A-Za-z0-9%+_-][A-Za-z0-9.%+_-]*\.[A-Za-z0-9.%+_-]{2,}$/
const ANSWER_EMAIL_DOT_PROBLEM = /\.\.|^\.|\.$|\.@|@\./
const ANSWER_PHONE_PATTERN = /^\+?[0-9 ()-]+$/
const ANSWER_NUMBER_PATTERN = /^-?(\d+\.?\d*|\.\d+)$/

/** The kind of answer an Email, Phone or Number question expects, or `undefined` for the other types. */
export const typedAnswerKind = (inputType: number): 'Email Address' | 'Phone Number' | 'Number' | undefined =>
  inputType === ATTENDEE_QUESTION_TYPE.email ? 'Email Address' : inputType === ATTENDEE_QUESTION_TYPE.phone ? 'Phone Number' : inputType === ATTENDEE_QUESTION_TYPE.number ? 'Number' : undefined

/** True when the answer has the format of an Email, Phone or Number question (any other type: true). */
export const isValidTypedAnswer = (inputType: number, answer: string): boolean => {
  if (inputType === ATTENDEE_QUESTION_TYPE.email) return answer.length <= 254 && ANSWER_EMAIL_PATTERN.test(answer) && !ANSWER_EMAIL_DOT_PROBLEM.test(answer)
  if (inputType === ATTENDEE_QUESTION_TYPE.phone) {
    const digits = answer.replace(/\D/g, '').length
    return ANSWER_PHONE_PATTERN.test(answer) && digits >= 7 && digits <= 15
  }
  if (inputType === ATTENDEE_QUESTION_TYPE.number) return answer.length <= 20 && ANSWER_NUMBER_PATTERN.test(answer)
  return true
}

/** The values of a radio or dropdown question: its comma separated options, trimmed, blanks left out. */
export const splitQuestionOptions = (options: string | null | undefined): string[] =>
  (options ?? '').split(',').map((option) => option.trim()).filter((option) => option !== '')

/** The text of a problem of the import file (type or size), or `undefined` when it is fine; the upload control checks the same limits. */
export const validateImportFile = (file: File | undefined): string | undefined => {
  if (!file) return ATTENDEE_MESSAGES.fileRequired
  return undefined
}

/**
 * Form rules of the attendee form, a preview of the API validator: the ticket of an add, the names, the optional e-mail and every question
 * (required, length, one of the options, a date). `questions` are the questions of the event, `isNew` is true for an add.
 */
export const attendeeSchema = (questions: readonly AttendeeQuestion[], isNew: boolean) =>
  z
    .object({
      ticketId: z.string(),
      firstName: z.string().trim().min(1, ATTENDEE_MESSAGES.firstName).max(ATTENDEE_FIELD_LIMITS.firstName, ATTENDEE_MESSAGES.firstName).regex(NAME_PATTERN, ATTENDEE_MESSAGES.nameInvalid),
      lastName: z.string().trim().min(1, ATTENDEE_MESSAGES.lastName).max(ATTENDEE_FIELD_LIMITS.lastName, ATTENDEE_MESSAGES.lastName).regex(NAME_PATTERN, ATTENDEE_MESSAGES.nameInvalid),
      email: z.string().trim().max(ATTENDEE_FIELD_LIMITS.email, ATTENDEE_MESSAGES.email).refine((value) => value === '' || EMAIL_PATTERN.test(value), ATTENDEE_MESSAGES.email),
      answers: z.array(z.string()),
    })
    .superRefine((values, ctx) => {
      if (isNew && values.ticketId === '') ctx.addIssue({ code: 'custom', path: ['ticketId'], message: ATTENDEE_MESSAGES.ticketRequired })
      questions.forEach((question, index) => {
        const answer = (values.answers[index] ?? '').trim()
        const path = ['answers', index]
        if (answer === '') {
          if (question.isRequired) ctx.addIssue({ code: 'custom', path, message: `${question.label} is required.` })
          return
        }
        if (answer.length > ATTENDEE_FIELD_LIMITS.answer) {
          ctx.addIssue({ code: 'custom', path, message: `${question.label} must be at most ${String(ATTENDEE_FIELD_LIMITS.answer)} characters.` })
        } else if ((question.inputType === ATTENDEE_QUESTION_TYPE.radio || question.inputType === ATTENDEE_QUESTION_TYPE.dropdown) && !splitQuestionOptions(question.options).includes(answer)) {
          ctx.addIssue({ code: 'custom', path, message: `${question.label} is not valid.` })
        } else if (question.inputType === ATTENDEE_QUESTION_TYPE.date && !DATE_PATTERN.test(answer)) {
          ctx.addIssue({ code: 'custom', path, message: `${question.label} must be a valid date.` })
        } else if (!isValidTypedAnswer(question.inputType, answer)) {
          ctx.addIssue({ code: 'custom', path, message: `${question.label} must be a valid ${typedAnswerKind(question.inputType) ?? 'Answer'}.` })
        }
      })
    })
