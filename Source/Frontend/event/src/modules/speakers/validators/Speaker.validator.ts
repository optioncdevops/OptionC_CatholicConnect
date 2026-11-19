import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes of Event.Speaker (`SpeakerLimits` of the Event API); the API validator is authoritative. */
export const SPEAKER_FIELD_LIMITS = Object.freeze({
  firstName: 100,
  lastName: 100,
  email: 255,
  jobTitle: 250,
  organization: 100,
  profile: 500,
} as const)

/** The logo rules of the API (`Speaker/UploadSpeakerLogo`): PNG, JPEG or GIF, at most 1 MB, a declared name of at most 100 characters. */
export const SPEAKER_FILE_LIMITS = Object.freeze({
  logoMaxSizeMb: 1,
  maxFileNameLength: 100,
  extensions: ['png', 'jpg', 'jpeg', 'gif'],
} as const)

/** The texts of the form rules: the same as the API validator. */
export const SPEAKER_MESSAGES = Object.freeze({
  userRequired: 'Existing User Is Invalid.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Must Be At Most 100 Characters.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Must Be At Most 100 Characters.',
  nameInvalid: 'First Name And Last Name Can Only Contain Letters, Spaces, Apostrophes, Hyphens And Periods.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  emailTooLong: 'Email Must Be At Most 255 Characters.',
  jobTitleTooLong: 'Job Title Must Be At Most 250 Characters.',
  organizationTooLong: 'Organization Must Be At Most 100 Characters.',
  profileTooLong: 'Profile Must Be At Most 500 Characters.',
  logoType: 'Only PNG, JPEG Or GIF Images Are Allowed.',
  logoSize: 'The Photo Must Be At Most 1 MB.',
  fileNameTooLong: 'The File Name Must Be At Most 100 Characters.',
} as const)

/** Letters (any language), spaces, apostrophes, hyphens and periods: the name rule of the API. */
const NAME_PATTERN = /^[\p{L}\p{M} '\-.]+$/u

/** A typed first or last name: required, at most the column size, the name characters only. */
const nameRule = (value: string, max: number, required: string, tooLong: string): string | undefined => {
  const trimmed = value.trim()
  if (trimmed === '') return required
  if (trimmed.length > max) return tooLong
  return NAME_PATTERN.test(trimmed) ? undefined : SPEAKER_MESSAGES.nameInvalid
}

/** The e-mail rule of a typed speaker: required, at most 255, a valid address. */
const emailRule = (value: string): string | undefined => {
  const trimmed = value.trim()
  if (trimmed === '') return SPEAKER_MESSAGES.emailRequired
  if (trimmed.length > SPEAKER_FIELD_LIMITS.email) return SPEAKER_MESSAGES.emailTooLong
  return z.email().safeParse(trimmed).success ? undefined : SPEAKER_MESSAGES.emailInvalid
}

/**
 * Form rules of the speaker form, a preview of the API validator with the same texts. A "New" speaker needs the names and the e-mail; an
 * "Existing User" needs the chosen user (the API copies the user's names and e-mail). The server stays authoritative: it also refuses an
 * e-mail or a user that is already a speaker of the event, a user who is not an active user of the parish and a locked event.
 */
export const speakerSchema = z
  .object({
    kind: z.enum(['new', 'existing'] as const),
    userId: z.string(),
    firstName: z.string(),
    lastName: z.string(),
    email: z.string(),
    jobTitle: z.string().trim().max(SPEAKER_FIELD_LIMITS.jobTitle, SPEAKER_MESSAGES.jobTitleTooLong),
    organization: z.string().trim().max(SPEAKER_FIELD_LIMITS.organization, SPEAKER_MESSAGES.organizationTooLong),
    profile: z.string().trim().max(SPEAKER_FIELD_LIMITS.profile, SPEAKER_MESSAGES.profileTooLong),
  })
  .superRefine((v, ctx) => {
    if (v.kind === 'existing') {
      if (v.userId.trim() === '') ctx.addIssue({ code: 'custom', path: ['userId'], message: SPEAKER_MESSAGES.userRequired })
      return
    }
    const first = nameRule(v.firstName, SPEAKER_FIELD_LIMITS.firstName, SPEAKER_MESSAGES.firstNameRequired, SPEAKER_MESSAGES.firstNameTooLong)
    if (first) ctx.addIssue({ code: 'custom', path: ['firstName'], message: first })
    const last = nameRule(v.lastName, SPEAKER_FIELD_LIMITS.lastName, SPEAKER_MESSAGES.lastNameRequired, SPEAKER_MESSAGES.lastNameTooLong)
    if (last) ctx.addIssue({ code: 'custom', path: ['lastName'], message: last })
    const email = emailRule(v.email)
    if (email) ctx.addIssue({ code: 'custom', path: ['email'], message: email })
  })

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a speaker logo file (type, size, name length), or `undefined` when it is acceptable. The upload control uses the same limits. */
export const validateSpeakerLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = SPEAKER_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return SPEAKER_MESSAGES.logoType
  if (file.size > megabytesToBytes(SPEAKER_FILE_LIMITS.logoMaxSizeMb)) return SPEAKER_MESSAGES.logoSize
  if (file.name.length > SPEAKER_FILE_LIMITS.maxFileNameLength) return SPEAKER_MESSAGES.fileNameTooLong
  return undefined
}
