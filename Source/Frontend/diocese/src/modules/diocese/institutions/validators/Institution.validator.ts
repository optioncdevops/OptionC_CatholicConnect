import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/*
 * Form rules of the Institutions screens (phase IN0): a preview of the DPCommon validators (`InstitutionDTOValidator`, `InstitutionUpdateDTOValidator`, `InstitutionCloseDTOValidator`,
 * `InstitutionParishDTOValidator`, `InstitutionParishEndDTOValidator`, all authoritative). Whether the type is active, the parish of the diocese and the name free is decided by the server.
 */

/** Column sizes of dbo.Institution, dbo.InstitutionParish and dbo.InstitutionStaff (scripts 620 and 622; `InstitutionRegisterLimits` on the server). */
export const INSTITUTION_FIELD_LIMITS = Object.freeze({ name: 200, code: 20, closedReason: 500, notes: 500, personName: 100, email: 255 } as const)

/** The shortest name the similar-name check is asked for. */
export const INSTITUTION_SIMILAR_MIN_LENGTH = 3

/** The owner kinds the diocese may choose (decision IN3): Diocese and Independent Catholic. */
export const OWNER_DIOCESE = '1'
export const OWNER_INDEPENDENT = '4'
const OWNED_BY_VALUES: readonly string[] = [OWNER_DIOCESE, OWNER_INDEPENDENT]

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's. */
export const INSTITUTION_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be 200 Characters Or Fewer.',
  codeTooLong: 'Code Must Be 20 Characters Or Fewer.',
  typeRequired: 'Type Is Required.',
  ownerInvalid: 'Owned By Must Be Diocese Or Independent Catholic.',
  recognitionRequired: 'Catholic Recognition On Is Required For An Independent Catholic Institution.',
  establishedOnInFuture: 'Established On Cannot Be In The Future.',
  recognitionOnInFuture: 'Catholic Recognition On Cannot Be In The Future.',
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

/** The Add Institution (`isNew` true) and Edit Institution page: the owner fields and, on add, the optional first Admin (both names when an e-mail is given). */
export const institutionSchema = (isNew: boolean) => z
  .object({
    sponsorKind: z.string().refine((value) => OWNED_BY_VALUES.includes(value), INSTITUTION_MESSAGES.ownerInvalid),
    name: z.string().trim().min(1, INSTITUTION_MESSAGES.nameRequired).max(INSTITUTION_FIELD_LIMITS.name, INSTITUTION_MESSAGES.nameTooLong),
    code: z.string().trim().max(INSTITUTION_FIELD_LIMITS.code, INSTITUTION_MESSAGES.codeTooLong),
    institutionTypeId: z.string().min(1, INSTITUTION_MESSAGES.typeRequired),
    locatedInParishId: z.string(),
    establishedOn: notFuture(INSTITUTION_MESSAGES.establishedOnInFuture),
    catholicRecognitionOn: notFuture(INSTITUTION_MESSAGES.recognitionOnInFuture),
    adminFirstName: z.string().trim().max(INSTITUTION_FIELD_LIMITS.personName, INSTITUTION_MESSAGES.adminNameTooLong),
    adminLastName: z.string().trim().max(INSTITUTION_FIELD_LIMITS.personName, INSTITUTION_MESSAGES.adminNameTooLong),
    adminEmail: z.string().trim().max(INSTITUTION_FIELD_LIMITS.email, INSTITUTION_MESSAGES.emailInvalid).refine((value) => value === '' || EMAIL_PATTERN.test(value), INSTITUTION_MESSAGES.emailInvalid),
  })
  .superRefine((values, ctx) => {
    if (values.sponsorKind === OWNER_INDEPENDENT && values.catholicRecognitionOn === '') {
      ctx.addIssue({ code: 'custom', path: ['catholicRecognitionOn'], message: INSTITUTION_MESSAGES.recognitionRequired })
    }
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

/** The import file: an .xlsx workbook of at most 2 MB and 1,000 rows (`InstitutionImportLimits` on the server). */
export const INSTITUTION_IMPORT_LIMITS = Object.freeze({ maxSizeMb: 2, maxRows: 1000, extensions: ['xlsx'] } as const)

/** The texts of the import file check, the same as the server's. */
export const INSTITUTION_IMPORT_MESSAGES = Object.freeze({
  fileRequired: 'File Is Required.',
  fileEmpty: 'File Is Empty.',
  fileType: 'File Must Be An Excel Workbook (.xlsx).',
  fileSize: 'File Must Be At Most 2 MB.',
} as const)

/** Checks the chosen import file before it is sent; the server checks it again. */
export const validateInstitutionImportFile = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = INSTITUTION_IMPORT_LIMITS.extensions
  if (!file) return INSTITUTION_IMPORT_MESSAGES.fileRequired
  const extension = file.name.includes('.') ? file.name.slice(file.name.lastIndexOf('.') + 1).toLowerCase() : ''
  if (!allowed.includes(extension)) return INSTITUTION_IMPORT_MESSAGES.fileType
  if (file.size === 0) return INSTITUTION_IMPORT_MESSAGES.fileEmpty
  if (file.size > megabytesToBytes(INSTITUTION_IMPORT_LIMITS.maxSizeMb)) return INSTITUTION_IMPORT_MESSAGES.fileSize
  return undefined
}
