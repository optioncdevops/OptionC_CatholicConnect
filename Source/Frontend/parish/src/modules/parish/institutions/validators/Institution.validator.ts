import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/*
 * Form rules of the Institutions screens of the Parish portal (phase IN1): a preview of the DPCommon validators (`InstitutionDTOValidator`, `InstitutionUpdateDTOValidator`,
 * `InstitutionCloseDTOValidator`, `InstitutionParishDTOValidator`, `InstitutionParishEndDTOValidator`, all authoritative). Whether the owner is the parish or one of its missions, the
 * type is active, the parish of the diocese and the name free is decided by the server.
 */

/** Column sizes of dbo.Institution, dbo.InstitutionParish and dbo.InstitutionStaff (scripts 620 and 622; `InstitutionRegisterLimits` on the server). */
export const INSTITUTION_FIELD_LIMITS = Object.freeze({ name: 200, code: 20, closedReason: 500, notes: 500, personName: 100, email: 255 } as const)

/** The shortest name the similar-name check is asked for. */
export const INSTITUTION_SIMILAR_MIN_LENGTH = 3

/** The owner kind the parish writes (decisions IN3, IN24): Parish, owned by the parish itself (the Parish app offers no mission parish as owner). */
export const OWNER_PARISH = 2

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const INSTITUTION_MESSAGES = Object.freeze({
  ownerRequired: 'Owned By Is Required.',
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be 200 Characters Or Fewer.',
  codeTooLong: 'Code Must Be 20 Characters Or Fewer.',
  typeRequired: 'Type Is Required.',
  establishedOnInFuture: 'Established On Cannot Be In The Future.',
  adminNameRequired: 'Admin First Name And Last Name Are Required When An Admin Email Is Given.',
  adminEmailRequired: 'Admin Email Is Required When An Admin Name Is Given.',
  adminNameTooLong: 'Admin Name Must Be 100 Characters Or Fewer.',
  emailInvalid: 'Enter A Valid Email Address.',
  closedOnRequired: 'Closed On Is Required.',
  closedOnInFuture: 'Closed On Cannot Be In The Future.',
  closedBeforeEstablished: 'Closed On Cannot Be Before Established On.',
  closedReasonTooLong: 'Reason Must Be 500 Characters Or Fewer.',
  parishRequired: 'Parish Is Required.',
  startedOnRequired: 'Started On Is Required.',
  startedOnInFuture: 'Started On Cannot Be In The Future.',
  endedOnRequired: 'Ended On Is Required.',
  endedOnInFuture: 'Ended On Cannot Be In The Future.',
  endedBeforeStarted: 'Ended On Cannot Be Before Started On.',
  notesTooLong: 'Notes Must Be 500 Characters Or Fewer.',
} as const)

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const notFuture = (message: string) => z.string().refine((value) => value === '' || !isFutureIsoDate(value), message)
const inOrder = (earlier: string, later: string) => earlier === '' || later === '' || later >= earlier

/**
 * The Add Institution (`isNew` true) and Edit Institution page: the owner (one of `ownerIds`: the parish itself, or the stored owner of an edit), the owner fields and,
 * on add, the optional first Admin (both names when an e-mail is given).
 */
export const institutionSchema = (isNew: boolean, ownerIds: readonly string[]) => z
  .object({
    sponsorParishId: z.string().min(1, INSTITUTION_MESSAGES.ownerRequired).refine((value) => ownerIds.length === 0 || ownerIds.includes(value), INSTITUTION_MESSAGES.ownerRequired),
    name: z.string().trim().min(1, INSTITUTION_MESSAGES.nameRequired).max(INSTITUTION_FIELD_LIMITS.name, INSTITUTION_MESSAGES.nameTooLong),
    code: z.string().trim().max(INSTITUTION_FIELD_LIMITS.code, INSTITUTION_MESSAGES.codeTooLong),
    institutionTypeId: z.string().min(1, INSTITUTION_MESSAGES.typeRequired),
    locatedInParishId: z.string(),
    establishedOn: notFuture(INSTITUTION_MESSAGES.establishedOnInFuture),
    adminFirstName: z.string().trim().max(INSTITUTION_FIELD_LIMITS.personName, INSTITUTION_MESSAGES.adminNameTooLong),
    adminLastName: z.string().trim().max(INSTITUTION_FIELD_LIMITS.personName, INSTITUTION_MESSAGES.adminNameTooLong),
    adminEmail: z.string().trim().max(INSTITUTION_FIELD_LIMITS.email, INSTITUTION_MESSAGES.emailInvalid).refine((value) => value === '' || EMAIL_PATTERN.test(value), INSTITUTION_MESSAGES.emailInvalid),
  })
  .superRefine((values, ctx) => {
    if (isNew && values.adminEmail.trim() !== '') {
      if (values.adminFirstName.trim() === '') ctx.addIssue({ code: 'custom', path: ['adminFirstName'], message: INSTITUTION_MESSAGES.adminNameRequired })
      if (values.adminLastName.trim() === '') ctx.addIssue({ code: 'custom', path: ['adminLastName'], message: INSTITUTION_MESSAGES.adminNameRequired })
    }
    if (isNew && values.adminEmail.trim() === '' && (values.adminFirstName.trim() !== '' || values.adminLastName.trim() !== '')) {
      ctx.addIssue({ code: 'custom', path: ['adminEmail'], message: INSTITUTION_MESSAGES.adminEmailRequired })
    }
  })

/** The Close Institution dialog: the closing date (not in the future, not before `establishedOn`) and a reason that fits its column. */
export const institutionCloseSchema = (establishedOn: string) =>
  z.object({
    closedOn: z
      .string()
      .min(1, INSTITUTION_MESSAGES.closedOnRequired)
      .refine((value) => !isFutureIsoDate(value), INSTITUTION_MESSAGES.closedOnInFuture)
      .refine((value) => inOrder(establishedOn, value), INSTITUTION_MESSAGES.closedBeforeEstablished),
    closedReason: z.string().trim().max(INSTITUTION_FIELD_LIMITS.closedReason, INSTITUTION_MESSAGES.closedReasonTooLong),
  })

/** The Add Supporting Parish dialog. */
export const institutionParishSchema = z.object({
  parishId: z.string().min(1, INSTITUTION_MESSAGES.parishRequired),
  startedOn: z.string().min(1, INSTITUTION_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), INSTITUTION_MESSAGES.startedOnInFuture),
  notes: z.string().trim().max(INSTITUTION_FIELD_LIMITS.notes, INSTITUTION_MESSAGES.notesTooLong),
})

/** The End Support dialog: the end date, not in the future and not before `startedOn`. */
export const institutionParishEndSchema = (startedOn: string) =>
  z.object({
    endedOn: z
      .string()
      .min(1, INSTITUTION_MESSAGES.endedOnRequired)
      .refine((value) => !isFutureIsoDate(value), INSTITUTION_MESSAGES.endedOnInFuture)
      .refine((value) => inOrder(startedOn, value), INSTITUTION_MESSAGES.endedBeforeStarted),
  })
