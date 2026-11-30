import { z } from 'zod'

/** Field sizes of an evaluation (narratives, goals, reasons, comments); the API validator is authoritative. */
export const EVALUATION_FIELD_LIMITS = Object.freeze({ narrative: 2000, goals: 2000, reason: 500, comment: 1000, year: 9 } as const)

const YEAR_PATTERN = /^\d{4}-\d{4}$/

export const EVALUATION_MESSAGES = Object.freeze({
  typeRequired: 'Cycle Type Is Required.',
  yearRequired: 'Academic Year Is Required.',
  yearInvalid: 'Enter The Academic Year As 2026-2027.',
  versionRequired: 'Form Template Version Is Required.',
  selfDueRequired: 'Self-Evaluation Due Date Is Required.',
  draftDueRequired: 'Draft Due Date Is Required.',
  reviewCloseRequired: 'Faculty Review Close Date Is Required.',
  draftBeforeSelf: 'Draft Due Date Cannot Be Before The Self-Evaluation Due Date.',
  reviewBeforeDraft: 'Faculty Review Close Date Cannot Be Before The Draft Due Date.',
  scopeRequired: 'Seminarians Are Required.',
  stageRequired: 'Stage Is Required.',
  yearLevelRequired: 'Year Level Is Required.',
  pickRequired: 'Choose At Least One Seminarian.',
  textRequired: 'This Field Is Required.',
  reasonRequired: 'Reason Is Required.',
  commentsRequired: 'Comments Are Required.',
  commentRequired: 'Comment Is Required.',
  responseRequired: 'Response Is Required.',
  voteRequired: 'Vote Is Required.',
  recommendationRequired: 'Recommendation Is Required.',
} as const)

export const openCycleSchema = z.object({
  type: z.string().min(1, EVALUATION_MESSAGES.typeRequired),
  year: z.string().trim().min(1, EVALUATION_MESSAGES.yearRequired).refine((value) => value === '' || YEAR_PATTERN.test(value), EVALUATION_MESSAGES.yearInvalid),
  templateVersion: z.string().min(1, EVALUATION_MESSAGES.versionRequired),
  selfDue: z.string().min(1, EVALUATION_MESSAGES.selfDueRequired),
  draftDue: z.string().min(1, EVALUATION_MESSAGES.draftDueRequired),
  reviewClose: z.string().min(1, EVALUATION_MESSAGES.reviewCloseRequired),
  scope: z.string().min(1, EVALUATION_MESSAGES.scopeRequired),
  stage: z.string(),
  yearLevel: z.string(),
  seminarianIds: z.array(z.string()),
}).superRefine((values, context) => {
  if (values.selfDue && values.draftDue && values.draftDue < values.selfDue) context.addIssue({ code: 'custom', path: ['draftDue'], message: EVALUATION_MESSAGES.draftBeforeSelf })
  if (values.draftDue && values.reviewClose && values.reviewClose < values.draftDue) context.addIssue({ code: 'custom', path: ['reviewClose'], message: EVALUATION_MESSAGES.reviewBeforeDraft })
  if (values.scope === 'stage' && values.stage === '') context.addIssue({ code: 'custom', path: ['stage'], message: EVALUATION_MESSAGES.stageRequired })
  if (values.scope === 'yearLevel' && values.yearLevel === '') context.addIssue({ code: 'custom', path: ['yearLevel'], message: EVALUATION_MESSAGES.yearLevelRequired })
  if (values.scope === 'pick' && values.seminarianIds.length === 0) context.addIssue({ code: 'custom', path: ['seminarianIds'], message: EVALUATION_MESSAGES.pickRequired })
})

const dimensionSchema = z.object({
  name: z.string(),
  ratings: z.array(z.object({ criterion: z.string(), rating: z.string() })),
  strengths: z.string().max(EVALUATION_FIELD_LIMITS.narrative),
  growth: z.string().max(EVALUATION_FIELD_LIMITS.narrative),
})

export const draftSchema = z.object({ dimensions: z.array(dimensionSchema), goals: z.string().max(EVALUATION_FIELD_LIMITS.goals) })

/** A dialog with one required text of `limit` characters; `message` names the field. */
export const textSchema = (limit: number, message: string) => z.object({ text: z.string().trim().min(1, message).max(limit) })

export const voteSchema = z.object({ vote: z.string().min(1, EVALUATION_MESSAGES.voteRequired), comment: z.string().trim().max(EVALUATION_FIELD_LIMITS.comment) })

export const recommendationSchema = z.object({ recommendation: z.string().min(1, EVALUATION_MESSAGES.recommendationRequired) })
