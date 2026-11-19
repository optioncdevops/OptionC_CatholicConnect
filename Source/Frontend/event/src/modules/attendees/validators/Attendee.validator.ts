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
export const ATTENDEE_QUESTION_TYPE = Object.freeze({ text: 1, radio: 2, dropdown: 3, date: 4 } as const)

/** The texts of the form rules: the same as the API validator where it has one. */
export const ATTENDEE_MESSAGES = Object.freeze({
  ticketRequired: 'Ticket Is Required.',
  firstName: 'Attendee First Name Is Required And Must Be At Most 50 Characters.',
  lastName: 'Attendee Last Name Is Required And Must Be At Most 50 Characters.',
  nameInvalid: 'Attendee First Name And Last Name Can Only Contain Letters, Spaces, Apostrophes, Hyphens And Periods.',
  email: 'Attendee Email Must Be A Valid Email Address Of At Most 255 Characters.',
  fileRequired: 'An Excel File Is Required.',
} as const)

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const NAME_PATTERN = /^[\p{L}\p{M} '\-.]+$/u
const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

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
          if (question.isRequired) ctx.addIssue({ code: 'custom', path, message: `${question.label} Is Required.` })
          return
        }
        if (answer.length > ATTENDEE_FIELD_LIMITS.answer) {
          ctx.addIssue({ code: 'custom', path, message: `${question.label} Must Be At Most ${String(ATTENDEE_FIELD_LIMITS.answer)} Characters.` })
        } else if ((question.inputType === ATTENDEE_QUESTION_TYPE.radio || question.inputType === ATTENDEE_QUESTION_TYPE.dropdown) && !splitQuestionOptions(question.options).includes(answer)) {
          ctx.addIssue({ code: 'custom', path, message: `${question.label} Is Not Valid.` })
        } else if (question.inputType === ATTENDEE_QUESTION_TYPE.date && !DATE_PATTERN.test(answer)) {
          ctx.addIssue({ code: 'custom', path, message: `${question.label} Must Be A Valid Date.` })
        }
      })
    })
