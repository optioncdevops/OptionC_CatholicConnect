import { z } from 'zod'

/** Field sizes of Formation (the proposal note, reasons and the spiritual director's name); the API validator is authoritative. */
export const FORMATION_FIELD_LIMITS = Object.freeze({ note: 500, reason: 500, name: 150 } as const)

export const FORMATION_MESSAGES = Object.freeze({
  stageRequired: 'Proposed Stage Is Required.',
  yearLevelRequired: 'Year Level Is Required.',
  effectiveDateRequired: 'Effective Date Is Required.',
  reasonRequired: 'Reason Is Required.',
  formatorRequired: 'Formator Is Required.',
  directorRequired: 'Enter The Name Or Pick A Staff Member.',
  startRequired: 'Start Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  sponsorApprovalRequired: 'The Sponsor Approval Must Be Received.',
} as const)

export const proposeSchema = z.object({
  toStage: z.string().min(1, FORMATION_MESSAGES.stageRequired),
  yearLevel: z.string().min(1, FORMATION_MESSAGES.yearLevelRequired),
  effectiveDate: z.string().min(1, FORMATION_MESSAGES.effectiveDateRequired),
  note: z.string().trim().max(FORMATION_FIELD_LIMITS.note),
})

export const rejectSchema = z.object({ reason: z.string().trim().min(1, FORMATION_MESSAGES.reasonRequired).max(FORMATION_FIELD_LIMITS.reason) })

export const formatorSchema = z.object({ formatorId: z.string().min(1, FORMATION_MESSAGES.formatorRequired) })

export const yearLevelSchema = z.object({ yearLevel: z.string().min(1, FORMATION_MESSAGES.yearLevelRequired) })

export const spiritualDirectorSchema = z.object({
  staffId: z.string(),
  name: z.string().trim().max(FORMATION_FIELD_LIMITS.name),
  start: z.string().min(1, FORMATION_MESSAGES.startRequired),
  end: z.string(),
})
  .refine((values) => values.staffId !== '' || values.name !== '', { path: ['name'], message: FORMATION_MESSAGES.directorRequired })
  .refine((values) => values.end === '' || values.start === '' || values.end >= values.start, { path: ['end'], message: FORMATION_MESSAGES.endBeforeStart })

export const skipSchema = z.object({
  toStage: z.string().min(1, FORMATION_MESSAGES.stageRequired),
  yearLevel: z.string().min(1, FORMATION_MESSAGES.yearLevelRequired),
  effectiveDate: z.string().min(1, FORMATION_MESSAGES.effectiveDateRequired),
  reason: z.string().trim().min(1, FORMATION_MESSAGES.reasonRequired).max(FORMATION_FIELD_LIMITS.reason),
  sponsorApproval: z.boolean().refine((value) => value, FORMATION_MESSAGES.sponsorApprovalRequired),
})
