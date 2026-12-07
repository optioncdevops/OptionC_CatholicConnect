import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'

/** The column sizes of the staff tracking (`StaffTrackingLimits` of the Institution API, scripts 740 / 741); the API validators are authoritative. */
export const STAFF_TRACKING_FIELD_LIMITS = Object.freeze({
  trainingProgram: 200,
  notes: 500,
  number: 50,
  issuedBy: 150,
  level: 50,
  hoursMax: 99999.9,
  title: 150,
  awardedBy: 150,
  note: 500,
  fileName: 255,
} as const)

/** The file rules of a copy: PDF, JPEG or PNG, at most 5 MB (the API checks the first bytes of the file as well). */
export const STAFF_TRACKING_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['pdf', 'png', 'jpg', 'jpeg'] } as const)

/** The milestones of a recognition (years of service). */
export const STAFF_MILESTONE_YEARS = Object.freeze([5, 10, 25] as const)

/** The texts of the form rules (the same as `StaffTrackingMessages` and `InstitutionDocumentMessages` of the API). */
export const STAFF_TRACKING_MESSAGES = Object.freeze({
  backgroundCheckOnFuture: 'Background Check On Must Not Be In The Future.',
  trainingCompletedOnFuture: 'Training Completed On Must Not Be In The Future.',
  trainingProgramTooLong: 'Training Program Must Be At Most 200 Characters.',
  renewalBeforeTraining: 'Renewal Due On Must Not Be Before Training Completed On.',
  notesTooLong: 'Notes Must Be At Most 500 Characters.',
  credentialTypeRequired: 'Credential Type Is Required.',
  numberTooLong: 'Number Must Be At Most 50 Characters.',
  issuedByTooLong: 'Issued By Must Be At Most 150 Characters.',
  levelTooLong: 'Level Must Be At Most 50 Characters.',
  hoursInvalid: 'Hours Must Be Between 0 And 99999.9.',
  issuedOnFuture: 'Issued On Must Not Be In The Future.',
  expiresBeforeIssued: 'Expires On Must Not Be Before Issued On.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be At Most 150 Characters.',
  awardedByTooLong: 'Awarded By Must Be At Most 150 Characters.',
  awardedOnRequired: 'Awarded On Is Required.',
  awardedOnFuture: 'Awarded On Must Not Be In The Future.',
  noteTooLong: 'Note Must Be At Most 500 Characters.',
  exitOnRequired: 'Exit On Is Required.',
  exitOnFuture: 'Exit On Must Not Be In The Future.',
  exitReasonRequired: 'Exit Reason Is Required.',
  fileTooLarge: 'File Must Be At Most 5 MB.',
  fileNameTooLong: 'File Name Must Be At Most 255 Characters.',
  fileInvalidType: 'File Must Be A PDF, JPEG Or PNG.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a copy (wrong type, name too long, larger than 5 MB), or `undefined` when it is acceptable; a copy is optional. */
export const validateStaffTrackingFile = (file: File | undefined): string | undefined => {
  if (!file) return undefined
  const allowed: readonly string[] = STAFF_TRACKING_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return STAFF_TRACKING_MESSAGES.fileInvalidType
  if (file.name.length > STAFF_TRACKING_FIELD_LIMITS.fileName) return STAFF_TRACKING_MESSAGES.fileNameTooLong
  if (file.size > megabytesToBytes(STAFF_TRACKING_FILE_LIMITS.maxSizeMb)) return STAFF_TRACKING_MESSAGES.fileTooLarge
  return undefined
}

/** The safe-environment record: dates not in the future (today given as `yyyy-MM-dd`), the renewal not before the training. */
export const safeEnvironmentSchema = (today: string) =>
  z
    .object({
      backgroundCheckOn: z.string(),
      backgroundCheckResult: z.string(),
      trainingProgram: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.trainingProgram, STAFF_TRACKING_MESSAGES.trainingProgramTooLong),
      trainingCompletedOn: z.string(),
      renewalDueOn: z.string(),
      notes: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.notes, STAFF_TRACKING_MESSAGES.notesTooLong),
    })
    .superRefine((v, ctx) => {
      if (v.backgroundCheckOn !== '' && v.backgroundCheckOn > today) ctx.addIssue({ code: 'custom', path: ['backgroundCheckOn'], message: STAFF_TRACKING_MESSAGES.backgroundCheckOnFuture })
      if (v.trainingCompletedOn !== '' && v.trainingCompletedOn > today) ctx.addIssue({ code: 'custom', path: ['trainingCompletedOn'], message: STAFF_TRACKING_MESSAGES.trainingCompletedOnFuture })
      if (v.renewalDueOn !== '' && v.trainingCompletedOn !== '' && v.renewalDueOn < v.trainingCompletedOn) ctx.addIssue({ code: 'custom', path: ['renewalDueOn'], message: STAFF_TRACKING_MESSAGES.renewalBeforeTraining })
    })

/** A credential: a type, the text limits, hours in range, the issue date not in the future, the expiry not before the issue date. */
export const staffCredentialSchema = (today: string) =>
  z
    .object({
      credentialTypeId: z.string().min(1, STAFF_TRACKING_MESSAGES.credentialTypeRequired),
      number: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.number, STAFF_TRACKING_MESSAGES.numberTooLong),
      issuedBy: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.issuedBy, STAFF_TRACKING_MESSAGES.issuedByTooLong),
      level: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.level, STAFF_TRACKING_MESSAGES.levelTooLong),
      hours: z.string().trim().refine((text) => text === '' || (/^\d{1,5}(\.\d)?$/.test(text) && (toNumberOrUndefined(text) ?? 0) <= STAFF_TRACKING_FIELD_LIMITS.hoursMax), STAFF_TRACKING_MESSAGES.hoursInvalid),
      issuedOn: z.string(),
      expiresOn: z.string(),
      notes: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.notes, STAFF_TRACKING_MESSAGES.notesTooLong),
    })
    .superRefine((v, ctx) => {
      if (v.issuedOn !== '' && v.issuedOn > today) ctx.addIssue({ code: 'custom', path: ['issuedOn'], message: STAFF_TRACKING_MESSAGES.issuedOnFuture })
      if (v.issuedOn !== '' && v.expiresOn !== '' && v.expiresOn < v.issuedOn) ctx.addIssue({ code: 'custom', path: ['expiresOn'], message: STAFF_TRACKING_MESSAGES.expiresBeforeIssued })
    })

/** An award: a title, the date (not in the future), the text limits. */
export const staffRecognitionSchema = (today: string) =>
  z.object({
    title: z.string().trim().min(1, STAFF_TRACKING_MESSAGES.titleRequired).max(STAFF_TRACKING_FIELD_LIMITS.title, STAFF_TRACKING_MESSAGES.titleTooLong),
    awardedBy: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.awardedBy, STAFF_TRACKING_MESSAGES.awardedByTooLong),
    awardedOn: z.string().min(1, STAFF_TRACKING_MESSAGES.awardedOnRequired).refine((value) => value <= today, STAFF_TRACKING_MESSAGES.awardedOnFuture),
    milestoneYears: z.string(),
    note: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.note, STAFF_TRACKING_MESSAGES.noteTooLong),
  })

/** An exit: the date (required for a new exit, not in the future), the reason, the note limit. Whether the date is before a current Date From is checked by the server. */
export const staffExitSchema = (today: string, isNew: boolean) =>
  z.object({
    exitOn: isNew ? z.string().min(1, STAFF_TRACKING_MESSAGES.exitOnRequired).refine((value) => value <= today, STAFF_TRACKING_MESSAGES.exitOnFuture) : z.string(),
    exitReasonId: z.string().min(1, STAFF_TRACKING_MESSAGES.exitReasonRequired),
    eligibleToRehire: z.boolean(),
    note: z.string().trim().max(STAFF_TRACKING_FIELD_LIMITS.note, STAFF_TRACKING_MESSAGES.noteTooLong),
  })
