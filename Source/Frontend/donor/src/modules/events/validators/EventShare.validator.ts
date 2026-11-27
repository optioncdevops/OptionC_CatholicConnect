import { z } from 'zod'
import { EMAIL_MAX_LENGTH, EMAIL_MESSAGES, EMAIL_PATTERN } from '@app/utilities/email'

/** The limits of the API's share validators (phase 4 API contract: 1 to 10 addresses of at most 50 characters, content 1 to 100, 1 to 50 groups, description at most 500); the API validator is authoritative. */
export const EVENT_SHARE_LIMITS = Object.freeze({
  emailsMax: 10,
  email: EMAIL_MAX_LENGTH,
  content: 100,
  groupsMax: 50,
  description: 500,
} as const)

/** The limits of an Event Settings save (1 to 100 rows). */
export const EVENT_SETTING_LIMITS = Object.freeze({ rowsMax: 100 } as const)

/** The texts of the share forms and the settings save: the API's own texts. */
export const EVENT_SHARE_MESSAGES = Object.freeze({
  emailsRange: `Enter Between 1 And ${String(EVENT_SHARE_LIMITS.emailsMax)} Email Addresses.`,
  emailInvalid: EMAIL_MESSAGES.invalid,
  emailTooLong: EMAIL_MESSAGES.tooLong,
  emailsDuplicate: 'Each Email Address Can Be Entered Only Once.',
  contentRequired: 'Content Is Required.',
  contentTooLong: `Content Must Be At Most ${String(EVENT_SHARE_LIMITS.content)} Characters.`,
  groupsRange: `Select Between 1 And ${String(EVENT_SHARE_LIMITS.groupsMax)} Groups.`,
  descriptionTooLong: `Description Must Be At Most ${String(EVENT_SHARE_LIMITS.description)} Characters.`,
  settingsNone: 'Change At Least One Switch Before Saving.',
  settingsRange: `Select Between 1 And ${String(EVENT_SETTING_LIMITS.rowsMax)} Events To Save.`,
} as const)

/** The schema of the e-mail share (Share by e-mail and Invite Donors), a preview of the API validator with the same texts. */
export const shareEmailSchema = z
  .object({
    emails: z.array(z.string()),
    content: z.string().trim().min(1, EVENT_SHARE_MESSAGES.contentRequired).max(EVENT_SHARE_LIMITS.content, EVENT_SHARE_MESSAGES.contentTooLong),
  })
  .superRefine((values, ctx) => {
    const lower = values.emails.map((email) => email.trim().toLowerCase())
    if (values.emails.length === 0 || values.emails.length > EVENT_SHARE_LIMITS.emailsMax) ctx.addIssue({ code: 'custom', path: ['emails'], message: EVENT_SHARE_MESSAGES.emailsRange })
    else if (values.emails.some((email) => email.trim().length > EVENT_SHARE_LIMITS.email)) ctx.addIssue({ code: 'custom', path: ['emails'], message: EVENT_SHARE_MESSAGES.emailTooLong })
    else if (values.emails.some((email) => !EMAIL_PATTERN.test(email.trim()))) ctx.addIssue({ code: 'custom', path: ['emails'], message: EVENT_SHARE_MESSAGES.emailInvalid })
    else if (new Set(lower).size !== lower.length) ctx.addIssue({ code: 'custom', path: ['emails'], message: EVENT_SHARE_MESSAGES.emailsDuplicate })
  })

/** The schema of the group share: 1 to 50 groups, an optional description of at most 500 characters. */
export const shareGroupSchema = z.object({
  groupIds: z.array(z.string()).min(1, EVENT_SHARE_MESSAGES.groupsRange).max(EVENT_SHARE_LIMITS.groupsMax, EVENT_SHARE_MESSAGES.groupsRange),
  description: z.string().max(EVENT_SHARE_LIMITS.description, EVENT_SHARE_MESSAGES.descriptionTooLong),
})

/** The problem with a settings save of `count` changed rows, or `undefined` when it may be sent. */
export const settingsSaveError = (count: number): string | undefined => {
  if (count === 0) return EVENT_SHARE_MESSAGES.settingsNone
  if (count > EVENT_SETTING_LIMITS.rowsMax) return EVENT_SHARE_MESSAGES.settingsRange
  return undefined
}
