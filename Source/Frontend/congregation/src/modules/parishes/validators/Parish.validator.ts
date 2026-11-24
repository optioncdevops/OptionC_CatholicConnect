import { z } from 'zod'

/*
 * The Propose Parish dialog: a preview of the DPCommon `CongregationParishDTOValidator` (authoritative). Whether the parish is in the diocese, already linked or
 * entrusted to another congregation, and whether Entrusted is allowed (a men's congregation only, RC13) is decided by the server.
 */

/** Column size of dbo.CongregationParish.Notes (script 149). */
export const PARISH_FIELD_LIMITS = Object.freeze({ notes: 1000 } as const)

/** The texts of the rules, the same as the server's. */
export const PARISH_MESSAGES = Object.freeze({
  dioceseRequired: 'Diocese Is Required.',
  parishRequired: 'Parish Is Required.',
  linkKindInvalid: 'Select A Valid Link.',
  startedOnRequired: 'Started On Is Required.',
  notesTooLong: 'Notes Must Be 1000 Characters Or Fewer.',
} as const)

/** The link kinds (1 Serves In, 2 Entrusted). */
const LINK_KINDS = ['1', '2']

/** The Propose Parish dialog. */
export const parishProposalSchema = z.object({
  presenceId: z.string().min(1, PARISH_MESSAGES.dioceseRequired),
  parishId: z.string().min(1, PARISH_MESSAGES.parishRequired),
  linkKind: z.string().refine((value) => LINK_KINDS.includes(value), PARISH_MESSAGES.linkKindInvalid),
  startedOn: z.string().min(1, PARISH_MESSAGES.startedOnRequired),
  notes: z.string().trim().max(PARISH_FIELD_LIMITS.notes, PARISH_MESSAGES.notesTooLong),
})
