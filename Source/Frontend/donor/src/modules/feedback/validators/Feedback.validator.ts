import { z } from 'zod'
import { toPositiveInt } from '@app/utilities/valueConvert'

/** Column sizes of Donor.Feedback (Feedback and Response nvarchar(500)); the API validator (`FeedbackLimits`) is authoritative. */
export const FEEDBACK_FIELD_LIMITS = Object.freeze({
  feedback: 500,
  reply: 500,
} as const)

/** The feedback types the API accepts: 1 Appreciation, 2 Improvement, 3 Positive Notes. */
export const FEEDBACK_TYPE_IDS = Object.freeze({ appreciation: 1, improvement: 2, positiveNotes: 3 } as const)

/** The lowest and highest feedback type id. */
const FEEDBACK_TYPE_RANGE = Object.freeze({ min: FEEDBACK_TYPE_IDS.appreciation, max: FEEDBACK_TYPE_IDS.positiveNotes } as const)

/** The texts of the forms and the filter: the API's own texts, Title Case sentences that name the field. */
export const FEEDBACK_MESSAGES = Object.freeze({
  organizationRequired: 'Select An Organization.',
  eventInvalid: 'Select A Valid Event.',
  feedbackTypeInvalid: 'Select A Valid Feedback Type.',
  feedbackRequired: 'Feedback Is Required.',
  feedbackTooLong: `Feedback Must Be At Most ${String(FEEDBACK_FIELD_LIMITS.feedback)} Characters.`,
  feedbackIdRequired: 'Select A Feedback.',
  replyRequired: 'Reply Is Required.',
  replyTooLong: `Reply Must Be At Most ${String(FEEDBACK_FIELD_LIMITS.reply)} Characters.`,
  endDateBeforeStart: 'End Date Cannot Be Less Than Start Date.',
} as const)

/** True when the text is a feedback type id the API accepts. */
export const isFeedbackType = (text: string): boolean => {
  const id = toPositiveInt(text)
  return id !== undefined && id >= FEEDBACK_TYPE_RANGE.min && id <= FEEDBACK_TYPE_RANGE.max
}

/** True when the date range is empty on one side or the end is not before the start (dates `yyyy-MM-dd`). */
export const isValidDateRange = (start: string, end: string): boolean => start === '' || end === '' || end >= start

/** The schema of Add Feedback (legacy feedback.js): organisation required, event optional, a valid type, the text 1 to 500 characters. */
export const feedbackSchema = z.object({
  organizationId: z.string().refine((value) => toPositiveInt(value) !== undefined, FEEDBACK_MESSAGES.organizationRequired),
  eventId: z.string().refine((value) => value === '' || toPositiveInt(value) !== undefined, FEEDBACK_MESSAGES.eventInvalid),
  feedbackTypeId: z.string().refine(isFeedbackType, FEEDBACK_MESSAGES.feedbackTypeInvalid),
  feedback: z.string().trim().min(1, FEEDBACK_MESSAGES.feedbackRequired).max(FEEDBACK_FIELD_LIMITS.feedback, FEEDBACK_MESSAGES.feedbackTooLong),
})

/** The schema of the Admin reply: the text 1 to 500 characters. */
export const feedbackReplySchema = z.object({
  response: z.string().trim().min(1, FEEDBACK_MESSAGES.replyRequired).max(FEEDBACK_FIELD_LIMITS.reply, FEEDBACK_MESSAGES.replyTooLong),
})
