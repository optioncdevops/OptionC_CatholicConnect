import { z } from 'zod'

/** Field sizes of Formation (mirror `FormationLimits`: the proposal note, reasons, names and the batch size); the API validator is authoritative. */
export const FORMATION_FIELD_LIMITS = Object.freeze({ note: 1000, reason: 500, name: 150, batch: 100 } as const)

export const FORMATION_MESSAGES = Object.freeze({
  stageRequired: 'Stage Is Required.',
  yearLevelRequired: 'Year Level Is Required.',
  effectiveDateRequired: 'Effective Date Is Required.',
  reasonRequired: 'Reason Is Required.',
  formatorRequired: 'Formator Is Required.',
  fromDateRequired: 'From Date Is Required.',
  directorRequired: 'Enter The Name Or Pick A Staff Member.',
  startRequired: 'Start Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  approvedByRequired: 'Sponsor Approved By Is Required.',
  approvedOnRequired: 'Sponsor Approved On Is Required.',
} as const)

export const proposeSchema = z.object({
  yearLevelId: z.string(),
  effectiveDate: z.string().min(1, FORMATION_MESSAGES.effectiveDateRequired),
  note: z.string().trim().max(FORMATION_FIELD_LIMITS.note),
})

export const rejectSchema = z.object({ reason: z.string().trim().min(1, FORMATION_MESSAGES.reasonRequired).max(FORMATION_FIELD_LIMITS.reason) })

export const formatorSchema = z.object({
  formatorId: z.string().min(1, FORMATION_MESSAGES.formatorRequired),
  fromDate: z.string().min(1, FORMATION_MESSAGES.fromDateRequired),
})

export const yearLevelSchema = z.object({ yearLevelId: z.string().min(1, FORMATION_MESSAGES.yearLevelRequired) })

export const spiritualDirectorSchema = z.object({
  staffId: z.string(),
  name: z.string().trim().max(FORMATION_FIELD_LIMITS.name),
  start: z.string().min(1, FORMATION_MESSAGES.startRequired),
  end: z.string(),
})
  .refine((values) => values.staffId !== '' || values.name !== '', { path: ['name'], message: FORMATION_MESSAGES.directorRequired })
  .refine((values) => values.end === '' || values.start === '' || values.end >= values.start, { path: ['end'], message: FORMATION_MESSAGES.endBeforeStart })

export const skipSchema = z.object({
  stageId: z.string().min(1, FORMATION_MESSAGES.stageRequired),
  yearLevelId: z.string(),
  effectiveDate: z.string().min(1, FORMATION_MESSAGES.effectiveDateRequired),
  reason: z.string().trim().min(1, FORMATION_MESSAGES.reasonRequired).max(FORMATION_FIELD_LIMITS.reason),
  sponsorApprovedBy: z.string().trim().min(1, FORMATION_MESSAGES.approvedByRequired).max(FORMATION_FIELD_LIMITS.name),
  sponsorApprovedOn: z.string().min(1, FORMATION_MESSAGES.approvedOnRequired),
})
