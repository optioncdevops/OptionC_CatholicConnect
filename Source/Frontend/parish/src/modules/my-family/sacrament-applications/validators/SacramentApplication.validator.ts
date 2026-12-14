import { z } from 'zod'
import { isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'

/** The column size of Parish.SacramentApplication.Notes and the preferred date window (`SacramentApplicationLimits`); the API validator is authoritative. */
export const SACRAMENT_APPLICATION_LIMITS = Object.freeze({ notes: 500, preferredDateMaxYears: 5 } as const)

/** The texts of the form rules (the same as the API validator, `ParishMessages`, where it has one). */
export const SACRAMENT_APPLICATION_MESSAGES = Object.freeze({
  memberRequired: 'Member Is Required.',
  kindRequired: 'Sacrament Is Required.',
  datePast: 'Preferred Date Cannot Be In The Past.',
  dateTooFar: 'Preferred Date Must Be Within 5 Years.',
  notesTooLong: 'Notes Must Be 500 Characters Or Fewer.',
} as const)

/** The schema of the New Application form: a member, a sacrament, an optional preferred date from today to five years ahead and the notes. The server checks again what the member may apply for. */
export const sacramentApplicationSchema = () =>
  z.object({
    memberId: z.string().min(1, SACRAMENT_APPLICATION_MESSAGES.memberRequired),
    kind: z.string().min(1, SACRAMENT_APPLICATION_MESSAGES.kindRequired),
    preferredDate: z.string()
      .refine((value) => value === '' || isoDatePart(value) >= todayIsoDate(), SACRAMENT_APPLICATION_MESSAGES.datePast)
      .refine((value) => value === '' || isoDatePart(value) <= shiftIsoDate(todayIsoDate(), SACRAMENT_APPLICATION_LIMITS.preferredDateMaxYears * 12), SACRAMENT_APPLICATION_MESSAGES.dateTooFar),
    notes: z.string().max(SACRAMENT_APPLICATION_LIMITS.notes, SACRAMENT_APPLICATION_MESSAGES.notesTooLong),
  })
