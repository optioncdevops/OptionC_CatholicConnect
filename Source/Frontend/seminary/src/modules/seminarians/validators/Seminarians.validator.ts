import { z } from 'zod'

/** Field sizes of a status change (the seminarian history columns); the API validator is authoritative. */
export const SEMINARIANS_FIELD_LIMITS = Object.freeze({ summary: 500, recommendation: 500, reason: 500 } as const)

export const SEMINARIANS_MESSAGES = Object.freeze({
  actionRequired: 'Change Is Required.',
  effectiveDateRequired: 'Effective Date Is Required.',
  reasonRequired: 'Reason Category Is Required.',
  summaryRequired: 'Short Summary Is Required.',
  summaryTooLong: `Short Summary Can Be At Most ${String(SEMINARIANS_FIELD_LIMITS.summary)} Characters.`,
  expectedReturnRequired: 'Expected Return Date Is Required.',
  expectedReturnBefore: 'Expected Return Date Cannot Be Before The Effective Date.',
  toSeminaryRequired: 'To Seminary Is Required.',
  newPathRequired: 'New Path Is Required.',
  recommendationRequired: 'Recommendation Is Required.',
  notContinuingReasonRequired: 'A Reason Is Required When He Is Not Continuing.',
} as const)

/** The changes that need a reason category (Settings > Reason Categories). */
const NEEDS_REASON = ['Leave Of Absence', 'Withdrawal', 'Dismissal']

export const changeStatusSchema = z.object({
  action: z.string().min(1, SEMINARIANS_MESSAGES.actionRequired),
  effectiveDate: z.string().min(1, SEMINARIANS_MESSAGES.effectiveDateRequired),
  reasonCategory: z.string(),
  summary: z.string().trim().min(1, SEMINARIANS_MESSAGES.summaryRequired).max(SEMINARIANS_FIELD_LIMITS.summary, SEMINARIANS_MESSAGES.summaryTooLong),
  expectedReturn: z.string(),
  fromSeminary: z.string(),
  toSeminary: z.string(),
  completed: z.boolean(),
  recommendation: z.string().trim().max(SEMINARIANS_FIELD_LIMITS.recommendation),
  newPath: z.string(),
  notContinuing: z.boolean(),
  notContinuingReason: z.string().trim().max(SEMINARIANS_FIELD_LIMITS.reason),
}).superRefine((values, context) => {
  const issue = (path: string, message: string) => { context.addIssue({ code: 'custom', path: [path], message }) }
  if (NEEDS_REASON.includes(values.action) && values.reasonCategory === '') issue('reasonCategory', SEMINARIANS_MESSAGES.reasonRequired)
  if (values.action === 'Leave Of Absence') {
    if (values.expectedReturn === '') issue('expectedReturn', SEMINARIANS_MESSAGES.expectedReturnRequired)
    else if (values.effectiveDate !== '' && values.expectedReturn < values.effectiveDate) issue('expectedReturn', SEMINARIANS_MESSAGES.expectedReturnBefore)
  }
  if (values.action === 'Minor Seminary Transition') {
    if (values.notContinuing) {
      if (values.notContinuingReason === '') issue('notContinuingReason', SEMINARIANS_MESSAGES.notContinuingReasonRequired)
    } else {
      if (values.toSeminary === '') issue('toSeminary', SEMINARIANS_MESSAGES.toSeminaryRequired)
      if (values.newPath === '') issue('newPath', SEMINARIANS_MESSAGES.newPathRequired)
      if (values.recommendation === '') issue('recommendation', SEMINARIANS_MESSAGES.recommendationRequired)
    }
  }
})
