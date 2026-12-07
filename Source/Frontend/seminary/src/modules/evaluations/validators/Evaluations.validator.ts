import { z } from 'zod'

/** Field sizes of an evaluation; they mirror `EvaluationLimits` of the Seminary API, whose validator is authoritative. */
export const EVALUATION_FIELD_LIMITS = Object.freeze({ cycleName: 150, narrative: 8000, goals: 8000, reason: 500, note: 1000, conditions: 1000, comment: 2000, pickMax: 500 } as const)

/** Recommendation 2 Advance With Conditions needs the conditions. */
export const RECOMMENDATION_WITH_CONDITIONS = '2'

export const EVALUATION_MESSAGES = Object.freeze({
  nameRequired: 'Cycle Name Is Required.',
  yearRequired: 'Academic Year Is Required.',
  typeRequired: 'Cycle Type Is Required.',
  templateRequired: 'Form Template Is Required.',
  selfDueRequired: 'Self-Evaluation Due Date Is Required.',
  draftDueRequired: 'Draft Due Date Is Required.',
  reviewCloseRequired: 'Faculty Review Close Date Is Required.',
  draftBeforeSelf: 'Draft Due Date Cannot Be Before The Self-Evaluation Due Date.',
  reviewBeforeDraft: 'Faculty Review Close Date Cannot Be Before The Draft Due Date.',
  scopeRequired: 'Seminarians Are Required.',
  stageRequired: 'Stage Is Required.',
  yearLevelRequired: 'Year Level Is Required.',
  pickRequired: 'Choose At Least One Seminarian.',
  pickTooMany: 'Choose At Most 500 Seminarians.',
  reasonRequired: 'Reason Is Required.',
  noteRequired: 'Note Is Required.',
  voteRequired: 'Vote Is Required.',
  recommendationRequired: 'Recommendation Is Required.',
  conditionsRequired: 'Conditions Are Required.',
} as const)

export const openCycleSchema = z.object({
  name: z.string().trim().min(1, EVALUATION_MESSAGES.nameRequired).max(EVALUATION_FIELD_LIMITS.cycleName),
  academicYearId: z.string().min(1, EVALUATION_MESSAGES.yearRequired),
  cycleType: z.string().min(1, EVALUATION_MESSAGES.typeRequired),
  templateId: z.string().min(1, EVALUATION_MESSAGES.templateRequired),
  selfTemplateId: z.string(),
  selfDue: z.string().min(1, EVALUATION_MESSAGES.selfDueRequired),
  draftDue: z.string().min(1, EVALUATION_MESSAGES.draftDueRequired),
  reviewClose: z.string().min(1, EVALUATION_MESSAGES.reviewCloseRequired),
  scope: z.string().min(1, EVALUATION_MESSAGES.scopeRequired),
  stageId: z.string(),
  yearLevelId: z.string(),
  seminarianIds: z.array(z.string()).max(EVALUATION_FIELD_LIMITS.pickMax, EVALUATION_MESSAGES.pickTooMany),
}).superRefine((values, context) => {
  if (values.selfDue && values.draftDue && values.draftDue < values.selfDue) context.addIssue({ code: 'custom', path: ['draftDue'], message: EVALUATION_MESSAGES.draftBeforeSelf })
  if (values.draftDue && values.reviewClose && values.reviewClose < values.draftDue) context.addIssue({ code: 'custom', path: ['reviewClose'], message: EVALUATION_MESSAGES.reviewBeforeDraft })
  if (values.scope === '2' && values.stageId === '') context.addIssue({ code: 'custom', path: ['stageId'], message: EVALUATION_MESSAGES.stageRequired })
  if (values.scope === '3' && values.yearLevelId === '') context.addIssue({ code: 'custom', path: ['yearLevelId'], message: EVALUATION_MESSAGES.yearLevelRequired })
  if (values.scope === '4' && values.seminarianIds.length === 0) context.addIssue({ code: 'custom', path: ['seminarianIds'], message: EVALUATION_MESSAGES.pickRequired })
})

const dimensionSchema = z.object({
  dimension: z.number(),
  ratings: z.array(z.object({ criterionId: z.number(), rating: z.string(), answerText: z.string().max(EVALUATION_FIELD_LIMITS.narrative) })),
  strengths: z.string().max(EVALUATION_FIELD_LIMITS.narrative),
  growth: z.string().max(EVALUATION_FIELD_LIMITS.narrative),
})

export const draftSchema = z.object({ dimensions: z.array(dimensionSchema), goals: z.string().max(EVALUATION_FIELD_LIMITS.goals) })

/** A dialog with one required text of `limit` characters; `message` names the field. */
export const textSchema = (limit: number, message: string) => z.object({ text: z.string().trim().min(1, message).max(limit) })

export const voteSchema = z.object({ vote: z.string().min(1, EVALUATION_MESSAGES.voteRequired), comment: z.string().trim().max(EVALUATION_FIELD_LIMITS.comment) })

export const recommendationSchema = z.object({
  recommendation: z.string().min(1, EVALUATION_MESSAGES.recommendationRequired),
  conditions: z.string().trim().max(EVALUATION_FIELD_LIMITS.conditions),
}).superRefine((values, context) => {
  if (values.recommendation === RECOMMENDATION_WITH_CONDITIONS && values.conditions.trim() === '') context.addIssue({ code: 'custom', path: ['conditions'], message: EVALUATION_MESSAGES.conditionsRequired })
})
