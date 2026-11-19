import { z } from 'zod'

/** The column sizes and ranges of Event.Invitation and Event.InvitationRecipient (`InvitationLimits` of the Event API); the API validator is authoritative. */
export const INVITATION_FIELD_LIMITS = Object.freeze({
  subject: 150,
  message: 2000,
  recipientsMax: 50,
  email: 255,
  /** The recipients box: 50 addresses of at most 255 characters and their separators. */
  recipientsText: 12800,
} as const)

/** The texts of the form rules: the same as the API validator (`InvitationDTOValidator`). */
export const INVITATION_MESSAGES = Object.freeze({
  subjectRequired: 'Subject Is Required.',
  subjectTooLong: 'Subject Must Be At Most 150 Characters.',
  messageTooLong: 'Message Must Be At Most 2000 Characters.',
  recipientsRequired: 'At Least One Recipient Is Required.',
  recipientsTooMany: 'At Most 50 Recipients Can Be Invited At Once.',
  recipientInvalid: 'Every Recipient Must Be A Valid Email Address Of At Most 255 Characters.',
  recipientDuplicate: 'A Recipient Is Listed More Than Once.',
} as const)

/** The form of a recipient address: the pattern of the API (`InvitationLimits.EmailPattern`). */
const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/

/** What separates the addresses of the recipients box: commas, semicolons and new lines. */
const RECIPIENT_SEPARATOR = /[,;\r\n]+/

/** The addresses of the recipients box, trimmed, blanks left out, in the order typed. */
export const splitRecipients = (text: string): string[] => text.split(RECIPIENT_SEPARATOR).map((part) => part.trim()).filter((part) => part !== '')

/** The addresses of the recipients box that are not valid (too long or not an address), for the live hint under the box; the rules are those of the schema below. */
export const invalidRecipients = (text: string): string[] =>
  splitRecipients(text).filter((email) => email.length > INVITATION_FIELD_LIMITS.email || !EMAIL_PATTERN.test(email))

/**
 * Form rules of the Send Invitation form, a preview of the API validator with the same texts: a subject, an optional message and 1 to 50 distinct
 * valid recipient addresses. The API also refuses an address already invited to the event (409).
 */
export const invitationSchema = z
  .object({
    subject: z.string().trim().min(1, INVITATION_MESSAGES.subjectRequired).max(INVITATION_FIELD_LIMITS.subject, INVITATION_MESSAGES.subjectTooLong),
    message: z.string().max(INVITATION_FIELD_LIMITS.message, INVITATION_MESSAGES.messageTooLong),
    recipients: z.string(),
  })
  .superRefine((v, ctx) => {
    const recipients = splitRecipients(v.recipients)
    const problem =
      recipients.length === 0 ? INVITATION_MESSAGES.recipientsRequired
      : recipients.length > INVITATION_FIELD_LIMITS.recipientsMax ? INVITATION_MESSAGES.recipientsTooMany
      : recipients.some((email) => email.length > INVITATION_FIELD_LIMITS.email || !EMAIL_PATTERN.test(email)) ? INVITATION_MESSAGES.recipientInvalid
      : new Set(recipients.map((email) => email.toLowerCase())).size !== recipients.length ? INVITATION_MESSAGES.recipientDuplicate
      : undefined
    if (problem) ctx.addIssue({ code: 'custom', path: ['recipients'], message: problem })
  })
