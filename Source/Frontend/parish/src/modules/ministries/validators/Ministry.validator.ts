import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Ministry (script 083) and the rules of the API validators (`MinistryLimits`, `MinistryDTOValidator`); the API is authoritative. */
export const MINISTRY_FIELD_LIMITS = Object.freeze({ name: 100, text: 500 } as const)

/** The page size of the person picker (one search returns at most this many people). */
export const MINISTRY_PERSON_PAGE_SIZE = 20

/** The member statuses of the API (`MinistryMemberStatus`): an exit date is given exactly with Exit. */
export const MINISTRY_MEMBER_STATUS = Object.freeze({ active: '1', inactive: '2', exit: '3' } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const MINISTRY_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be 100 Characters Or Fewer.',
  establishmentDateRequired: 'Establishment Date Is Required.',
  establishmentDateInFuture: 'Establishment Date Cannot Be In The Future.',
  visionTooLong: 'Vision Must Be 500 Characters Or Fewer.',
  missionTooLong: 'Mission Must Be 500 Characters Or Fewer.',
  descriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
  personTypeRequired: 'The Selected Member Type Is Not Valid.',
  personRequired: 'Member Is Required.',
  roleRequired: 'Role Is Required.',
  statusInvalid: 'The Status Is Not Valid.',
  joiningDateRequired: 'Date Of Joining Is Required.',
  joiningDateInFuture: 'Date Of Joining Cannot Be In The Future.',
  joiningBeforeEstablishment: 'Date Of Joining Cannot Be Before The Establishment Date.',
  exitDateRequired: 'Date Of Exit Is Required When The Status Is Exit.',
  exitDateInFuture: 'Date Of Exit Cannot Be In The Future.',
  exitBeforeJoining: 'Date Of Exit Cannot Be Before The Date Of Joining.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

const STATUSES: readonly string[] = Object.values(MINISTRY_MEMBER_STATUS)

/** The schema of the ministry form: a preview of the API validator with the same texts. The server checks again, and also that the name is free for the kind. */
export const ministrySchema = z
  .object({
    name: text(MINISTRY_FIELD_LIMITS.name, MINISTRY_MESSAGES.nameTooLong).min(1, MINISTRY_MESSAGES.nameRequired),
    establishedOn: z.string().min(1, MINISTRY_MESSAGES.establishmentDateRequired),
    isActive: z.boolean(),
    vision: text(MINISTRY_FIELD_LIMITS.text, MINISTRY_MESSAGES.visionTooLong),
    mission: text(MINISTRY_FIELD_LIMITS.text, MINISTRY_MESSAGES.missionTooLong),
    description: text(MINISTRY_FIELD_LIMITS.text, MINISTRY_MESSAGES.descriptionTooLong),
  })
  .superRefine((v, ctx) => {
    if (isFutureIsoDate(v.establishedOn)) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: MINISTRY_MESSAGES.establishmentDateInFuture })
  })

/**
 * The schema of the member dialog: a member type, a person, a role, the date of joining (required, not before the establishment date of the ministry, not in
 * the future), the status, and the date of exit (required with Exit, not in the future, not before the joining; ignored with another status, which the form
 * sends without it). The server checks again that the person is of the type in the parish and the role is free.
 */
export const ministryMemberSchema = (establishedOn: string) =>
  z
    .object({
      personType: z.string().min(1, MINISTRY_MESSAGES.personTypeRequired),
      personId: z.string().min(1, MINISTRY_MESSAGES.personRequired),
      managementRoleId: z.string().min(1, MINISTRY_MESSAGES.roleRequired),
      dateFrom: z.string().min(1, MINISTRY_MESSAGES.joiningDateRequired),
      dateTo: z.string(),
      status: z.string().refine((value) => STATUSES.includes(value), MINISTRY_MESSAGES.statusInvalid),
    })
    .superRefine((v, ctx) => {
      if (isFutureIsoDate(v.dateFrom)) ctx.addIssue({ code: 'custom', path: ['dateFrom'], message: MINISTRY_MESSAGES.joiningDateInFuture })
      else if (establishedOn !== '' && v.dateFrom !== '' && v.dateFrom < establishedOn) ctx.addIssue({ code: 'custom', path: ['dateFrom'], message: MINISTRY_MESSAGES.joiningBeforeEstablishment })
      if (v.status !== MINISTRY_MEMBER_STATUS.exit) return
      if (v.dateTo === '') ctx.addIssue({ code: 'custom', path: ['dateTo'], message: MINISTRY_MESSAGES.exitDateRequired })
      else if (isFutureIsoDate(v.dateTo)) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: MINISTRY_MESSAGES.exitDateInFuture })
      else if (v.dateFrom !== '' && v.dateTo < v.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: MINISTRY_MESSAGES.exitBeforeJoining })
    })
