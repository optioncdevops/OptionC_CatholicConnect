import { z } from 'zod'
import type { InviteFormValues } from '../types/Talent.types'

/**
 * The limits of Talent Search and invitations (PHASE.md JP7 D7-4, D7-6, D7-17; `InvitationLimits` and the validators of the API, the `Invitation.Message`
 * column of nvarchar(500)); the API is authoritative. Search 100, skills 5, employment types 6, workplace types 3, page size 50, note 500.
 */
export const TALENT_LIMITS = Object.freeze({
  search: 100,
  skillsMax: 5,
  employmentTypesMax: 6,
  workplaceTypesMax: 3,
  pageSizeMax: 50,
  message: 500,
  pickerSize: 20,
} as const)

/** How a person is in reach (`reach`, D7-2). */
export const TALENT_REACH = Object.freeze({ livesHere: 1, wouldWorkHere: 2 } as const)

/** The sort of Talent Search (`sortBy` "1" to "3", D7-4). */
export const TALENT_SORT_OPTIONS = Object.freeze([
  { value: '1', label: 'Best Match' },
  { value: '2', label: 'Recently Updated' },
  { value: '3', label: 'Name' },
] as const)

/** The default sort: best match. */
export const DEFAULT_TALENT_SORT = '1'

/** The place types of the Where filter (1 Diocese, 2 Deanery (vicariate), 3 Parish). */
export const PLACE_KIND_OPTIONS = Object.freeze([
  { value: '1', label: 'Diocese' },
  { value: '2', label: 'Deanery' },
  { value: '3', label: 'Parish' },
] as const)

/** The shown statuses of an invitation (D7-6, D7-12). */
export const INVITATION_STATUS = Object.freeze({ pending: 1, applied: 2, notInterested: 3, withdrawn: 4, closed: 5 } as const)

/** The status names (the Status filter of Sent Invitations). */
export const INVITATION_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Applied' },
  { value: '3', label: 'Not Interested' },
  { value: '4', label: 'Withdrawn' },
  { value: '5', label: 'Closed' },
] as const)

/** The sort of Sent Invitations (`sortBy` "1" to "3", D7-12). */
export const SENT_SORT_OPTIONS = Object.freeze([
  { value: '1', label: 'Newest First' },
  { value: '2', label: 'Oldest First' },
  { value: '3', label: 'Name A To Z' },
] as const)

/** The default sort: newest first. */
export const DEFAULT_SENT_SORT = '1'

/** Why a job of the invite form cannot be chosen (`reason` 1 to 4; 0 can invite; 4 since JP8: a job shown only to chosen groups is never offered, D8-11). */
export const INVITE_REASON_OPTIONS = Object.freeze([
  { value: '1', label: 'Already Invited' },
  { value: '2', label: 'Already Applied' },
  { value: '3', label: 'Cannot See This Job' },
  { value: '4', label: 'Shown Only To Chosen Groups' },
] as const)

/** The texts of the invite form (sentence case, the server's wording; the server decides). */
export const TALENT_MESSAGES = Object.freeze({
  jobRequired: 'Job is required.',
  messageTooLong: `Message must be at most ${String(TALENT_LIMITS.message)} characters.`,
  messageInvalid: 'Message holds characters that are not allowed.',
} as const)

/** Body texts of the pages that state a rule (sentence case). */
export const TALENT_HINTS = Object.freeze({
  emptyReach: 'Only people who turned on Open To Work and live in, or would work in, the places you may choose for a job are listed here. Nobody matches this search yet.',
  profile: 'Their profile as it is now. Their e-mail and résumés are shared with you only when they apply.',
  inviteMessage: `Optional, up to ${String(TALENT_LIMITS.message)} characters. Sent as plain text.`,
  inviteJobs: 'Only your open jobs are listed. A job this person cannot see cannot be chosen: change who can see it first.',
  withdraw: 'The invitation is withdrawn and the person no longer sees it. You cannot invite this person to this job again.',
  skills: `Any skill, up to ${String(TALENT_LIMITS.skillsMax)}`,
  noPlaces: 'No places named.',
  noInvitations: 'No invitations from your team yet.',
} as const)

/** The character codes of tab, line feed and carriage return: the only control characters the API takes in a note. */
const ALLOWED_CONTROL_CODES: ReadonlySet<number> = new Set([9, 10, 13])

/** True when the text holds a control character other than tab, line feed and carriage return (refused by the API, D7-6). */
const hasControlCharacter = (text: string): boolean =>
  Array.from(text).some((character) => {
    const code = character.codePointAt(0) ?? 0
    return (code < 32 || code === 127) && !ALLOWED_CONTROL_CODES.has(code)
  })

/** The schema of Invite To Apply: a job, and an optional note of at most 500 characters after trimming with no control character. */
export const inviteSchema = z.object({
  jobId: z.string().min(1, TALENT_MESSAGES.jobRequired),
  message: z.string().trim().max(TALENT_LIMITS.message, TALENT_MESSAGES.messageTooLong).refine((text) => !hasControlCharacter(text), TALENT_MESSAGES.messageInvalid),
}) satisfies z.ZodType<InviteFormValues>
