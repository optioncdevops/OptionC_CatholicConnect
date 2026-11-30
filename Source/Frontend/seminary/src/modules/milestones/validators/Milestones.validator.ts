import { z } from 'zod'

/** Field sizes of a petition's decisions (the milestone columns); the API validator is authoritative. */
export const MILESTONE_FIELD_LIMITS = Object.freeze({ comment: 500, recommendation: 1000, note: 500, place: 150, minister: 150, fileName: 150 } as const)

export const MILESTONE_MESSAGES = Object.freeze({
  voteRequired: 'Vote Is Required.',
  recommendationRequired: 'Recommendation Is Required.',
  resultRequired: 'Decision Is Required.',
  decidedOnRequired: 'Decision Date Is Required.',
  dateRequired: 'Ceremony Date Is Required.',
  placeRequired: 'Place Is Required.',
  ministerRequired: 'Ordaining Bishop Or Minister Is Required.',
  issuedByRequired: 'Dimissorial Letter Issued By Is Required.',
  issuedOnRequired: 'Dimissorial Letter Date Is Required.',
  fileRequired: 'Dimissorial Letter File Is Required.',
} as const)

export const voteSchema = z.object({
  vote: z.string().min(1, MILESTONE_MESSAGES.voteRequired),
  comment: z.string().trim().max(MILESTONE_FIELD_LIMITS.comment),
})

export const recommendationSchema = z.object({
  recommendation: z.string().trim().min(1, MILESTONE_MESSAGES.recommendationRequired).max(MILESTONE_FIELD_LIMITS.recommendation),
})

export const decisionSchema = z.object({
  result: z.string().min(1, MILESTONE_MESSAGES.resultRequired),
  on: z.string().min(1, MILESTONE_MESSAGES.decidedOnRequired),
  note: z.string().trim().max(MILESTONE_FIELD_LIMITS.note),
})

/** Record Ceremony; `dimissorialAlways` is true for a religious ordination (the letter is then required even without "Ordained By Another Bishop"). */
export const ceremonySchema = (dimissorialAlways: boolean, ordination: boolean) => z.object({
  date: z.string().min(1, MILESTONE_MESSAGES.dateRequired),
  place: z.string().trim().min(1, MILESTONE_MESSAGES.placeRequired).max(MILESTONE_FIELD_LIMITS.place),
  minister: z.string().trim().min(1, MILESTONE_MESSAGES.ministerRequired).max(MILESTONE_FIELD_LIMITS.minister),
  otherBishop: z.boolean(),
  dimissorialIssuedBy: z.string().trim().max(MILESTONE_FIELD_LIMITS.minister),
  dimissorialDate: z.string(),
  dimissorialFile: z.string().trim().max(MILESTONE_FIELD_LIMITS.fileName),
}).superRefine((values, context) => {
  if (!ordination || !(dimissorialAlways || values.otherBishop)) return
  if (values.dimissorialIssuedBy === '') context.addIssue({ code: 'custom', path: ['dimissorialIssuedBy'], message: MILESTONE_MESSAGES.issuedByRequired })
  if (values.dimissorialDate === '') context.addIssue({ code: 'custom', path: ['dimissorialDate'], message: MILESTONE_MESSAGES.issuedOnRequired })
  if (values.dimissorialFile === '') context.addIssue({ code: 'custom', path: ['dimissorialFile'], message: MILESTONE_MESSAGES.fileRequired })
})
