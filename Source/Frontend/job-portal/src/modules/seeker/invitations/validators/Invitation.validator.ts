import { z } from 'zod'
import type { DeclineFormValues } from '../types/Invitation.types'

/** The limits of My Invitations (PHASE.md JP7 D7-17): the page size within the API's maximum of 50. */
export const INVITATION_LIMITS = Object.freeze({ pageSizeMax: 50 } as const)

/** The shown statuses of an invitation (D7-6, D7-12; 4 Withdrawn is never listed for the person). */
export const INVITATION_STATUS = Object.freeze({ pending: 1, applied: 2, notInterested: 3, withdrawn: 4, closed: 5 } as const)

/** The status names. */
export const INVITATION_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Applied' },
  { value: '3', label: 'Not Interested' },
  { value: '4', label: 'Withdrawn' },
  { value: '5', label: 'Closed' },
] as const)

/** The Show filter (`pendingOnly`). */
export const SHOW_PENDING = 'pending'

/** The Show options. */
export const INVITATION_SHOW_OPTIONS = Object.freeze([
  { value: 'pending', label: 'Pending' },
  { value: 'all', label: 'All' },
] as const)

/** The tabs of the page. */
export const INVITATION_TAB = Object.freeze({ invitations: 'invitations', blocked: 'blocked' } as const)

/** Body texts of the page (sentence case). */
export const INVITATION_HINTS = Object.freeze({
  list: 'Employers in the places you live or would work can invite you to apply while Open To Work is on. Each note is one-way: the conversation starts when you apply.',
  block: 'This employer can no longer find you or invite you. You can undo this under Blocked Employers.',
  unblock: 'This employer can find you and invite you again while Open To Work is on.',
  blocked: 'Employers you blocked cannot find you or invite you. They are not told.',
} as const)

/** The schema of Not Interested: the optional block. */
export const declineSchema = z.object({ blockEmployer: z.boolean() }) satisfies z.ZodType<DeclineFormValues>
