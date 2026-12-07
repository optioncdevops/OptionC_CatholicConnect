import { z } from 'zod'

/** Field sizes of a status change (`SeminarianLimits`); the API validator is authoritative. */
export const SEMINARIANS_FIELD_LIMITS = Object.freeze({ summary: 1000, recommendation: 1000, reason: 500 } as const)

/** Change types of `ChangeStatusDTO.ChangeType` (`SeminarianLimits.Change*`). */
export const CHANGE_TYPE = Object.freeze({ leave: 1, returnFromLeave: 2, withdrawal: 3, dismissal: 4, readmission: 5, transition: 6 } as const)

/** New path of a Minor Seminary transition (`SeminarianLimits.Path*`). */
export const NEW_PATH = Object.freeze({ college: 2, preTheology: 3 } as const)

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
  notContinuingReasonRequired: 'A Reason Is Required When He Is Not Continuing.',
} as const)

/** The changes that need a reason category (Settings > Reason Categories). */
const NEEDS_REASON: readonly string[] = [CHANGE_TYPE.leave, CHANGE_TYPE.withdrawal, CHANGE_TYPE.dismissal].map(String)

export const changeStatusSchema = z.object({
  changeType: z.string().min(1, SEMINARIANS_MESSAGES.actionRequired),
  effectiveDate: z.string().min(1, SEMINARIANS_MESSAGES.effectiveDateRequired),
  reasonId: z.string(),
  summary: z.string().trim().min(1, SEMINARIANS_MESSAGES.summaryRequired).max(SEMINARIANS_FIELD_LIMITS.summary, SEMINARIANS_MESSAGES.summaryTooLong),
  expectedReturn: z.string(),
  toSeminaryId: z.string(),
  completed: z.boolean(),
  recommendation: z.string().trim().max(SEMINARIANS_FIELD_LIMITS.recommendation),
  newPath: z.string(),
  notContinuing: z.boolean(),
  notContinuingReason: z.string().trim().max(SEMINARIANS_FIELD_LIMITS.reason),
}).superRefine((values, context) => {
  const issue = (path: string, message: string) => { context.addIssue({ code: 'custom', path: [path], message }) }
  if (NEEDS_REASON.includes(values.changeType) && values.reasonId === '') issue('reasonId', SEMINARIANS_MESSAGES.reasonRequired)
  if (values.changeType === String(CHANGE_TYPE.leave)) {
    if (values.expectedReturn === '') issue('expectedReturn', SEMINARIANS_MESSAGES.expectedReturnRequired)
    else if (values.effectiveDate !== '' && values.expectedReturn < values.effectiveDate) issue('expectedReturn', SEMINARIANS_MESSAGES.expectedReturnBefore)
  }
  if (values.changeType === String(CHANGE_TYPE.transition)) {
    if (values.notContinuing) {
      if (values.notContinuingReason === '') issue('notContinuingReason', SEMINARIANS_MESSAGES.notContinuingReasonRequired)
    } else {
      if (values.toSeminaryId === '') issue('toSeminaryId', SEMINARIANS_MESSAGES.toSeminaryRequired)
      if (values.newPath === '') issue('newPath', SEMINARIANS_MESSAGES.newPathRequired)
    }
  }
})
