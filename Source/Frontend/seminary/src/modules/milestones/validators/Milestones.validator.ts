import { z } from 'zod'

/** Field sizes of a petition (mirror `MilestoneLimits`: the columns of Seminary.Petition and Seminary.PetitionVote); the API validator is authoritative. */
export const MILESTONE_FIELD_LIMITS = Object.freeze({ comment: 2000, note: 1000, place: 200, name: 150 } as const)

export const MILESTONE_MESSAGES = Object.freeze({
  voteRequired: 'Vote Is Required.',
  recommendationRequired: 'Recommendation Is Required.',
  decisionRequired: 'Decision Is Required.',
  authorityNameRequired: 'Decided By Is Required.',
  authorityOfficeRequired: 'Office Is Required.',
  decisionDateRequired: 'Decision Date Is Required.',
  dateRequired: 'Ceremony Date Is Required.',
  placeRequired: 'Place Is Required.',
  ministerRequired: 'Ordaining Bishop Or Minister Is Required.',
  issuedByRequired: 'Dimissorial Letter Issued By Is Required.',
  issuedOnRequired: 'Dimissorial Letter Date Is Required.',
} as const)

export const factsSchema = z.object({
  declarationOfFreedomOn: z.string(),
  retreatDate: z.string(),
  retreatPlace: z.string().trim().max(MILESTONE_FIELD_LIMITS.place),
  certificatesReceivedOn: z.string(),
  scrutinyOn: z.string(),
  vowsOrCelibacyOn: z.string(),
})

export const voteSchema = z.object({
  vote: z.string().min(1, MILESTONE_MESSAGES.voteRequired),
  comment: z.string().trim().max(MILESTONE_FIELD_LIMITS.comment),
})

export const recommendationSchema = z.object({
  recommendation: z.string().min(1, MILESTONE_MESSAGES.recommendationRequired),
  note: z.string().trim().max(MILESTONE_FIELD_LIMITS.note),
})

export const decisionSchema = z.object({
  decision: z.string().min(1, MILESTONE_MESSAGES.decisionRequired),
  authorityName: z.string().trim().min(1, MILESTONE_MESSAGES.authorityNameRequired).max(MILESTONE_FIELD_LIMITS.name),
  authorityOffice: z.string().min(1, MILESTONE_MESSAGES.authorityOfficeRequired),
  decisionDate: z.string().min(1, MILESTONE_MESSAGES.decisionDateRequired),
  note: z.string().trim().max(MILESTONE_FIELD_LIMITS.note),
})

/** Record Ceremony; `dimissorialAlways` is true for a religious ordination (the letter is then required even without "Ordained By Another Bishop"). */
export const ceremonySchema = (dimissorialAlways: boolean, ordination: boolean) => z.object({
  date: z.string().min(1, MILESTONE_MESSAGES.dateRequired),
  place: z.string().trim().min(1, MILESTONE_MESSAGES.placeRequired).max(MILESTONE_FIELD_LIMITS.place),
  minister: z.string().trim().min(1, MILESTONE_MESSAGES.ministerRequired).max(MILESTONE_FIELD_LIMITS.name),
  otherBishop: z.boolean(),
  dimissorialIssuedBy: z.string().trim().max(MILESTONE_FIELD_LIMITS.name),
  dimissorialDate: z.string(),
}).superRefine((values, context) => {
  if (!ordination || !(dimissorialAlways || values.otherBishop)) return
  if (values.dimissorialIssuedBy === '') context.addIssue({ code: 'custom', path: ['dimissorialIssuedBy'], message: MILESTONE_MESSAGES.issuedByRequired })
  if (values.dimissorialDate === '') context.addIssue({ code: 'custom', path: ['dimissorialDate'], message: MILESTONE_MESSAGES.issuedOnRequired })
})
