import { z } from 'zod'

/**
 * The one e-mail rule of the Donor app (owner decision 2026-11-25, the same pattern and texts as the Donor API's validators): a practical address
 * shape and at most 50 characters (the e-mail columns of `dbo.UserDetails`, `Donor.DonorGroupMembers`). The API validator is authoritative.
 */
export const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$/

/** The longest e-mail address the API accepts. */
export const EMAIL_MAX_LENGTH = 50

/** The texts of the e-mail rule: the API's own texts. */
export const EMAIL_MESSAGES = Object.freeze({
  required: 'Email Is Required.',
  tooLong: `Email Must Be At Most ${String(EMAIL_MAX_LENGTH)} Characters.`,
  invalid: 'Enter A Valid Email Address.',
} as const)

/** The problem with a typed e-mail address (required, length, shape), or `undefined` when it is acceptable. Spaces around it are ignored. */
export const emailProblem = (text: string): string | undefined => {
  const email = text.trim()
  if (email === '') return EMAIL_MESSAGES.required
  if (email.length > EMAIL_MAX_LENGTH) return EMAIL_MESSAGES.tooLong
  return EMAIL_PATTERN.test(email) ? undefined : EMAIL_MESSAGES.invalid
}

/** The zod rule of a required e-mail field: trimmed, then the first problem of `emailProblem` as its one message. */
export const emailField = () =>
  z.string().trim().superRefine((value, ctx) => {
    const problem = emailProblem(value)
    if (problem) ctx.addIssue({ code: 'custom', message: problem })
  })
