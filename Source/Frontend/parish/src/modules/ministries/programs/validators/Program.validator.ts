import { z } from 'zod'

/** The column sizes of Parish.ParishProgram (script 084) and the rules of the API validators (`ParishProgramLimits`, `ParishProgramDTOValidator`); the API is authoritative. */
export const PROGRAM_FIELD_LIMITS = Object.freeze({ name: 100, text: 500 } as const)

/** The program statuses of the API (`ParishProgramStatus`). */
export const PROGRAM_STATUS = Object.freeze({ pending: '1', inProgress: '2', completed: '3' } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const PROGRAM_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be 100 Characters Or Fewer.',
  establishmentDateRequired: 'Establishment Date Is Required.',
  statusInvalid: 'The Status Is Not Valid.',
  visionTooLong: 'Vision Must Be 500 Characters Or Fewer.',
  missionTooLong: 'Mission Must Be 500 Characters Or Fewer.',
  descriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
} as const)

const STATUSES: readonly string[] = Object.values(PROGRAM_STATUS)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the program form: a preview of the API validator with the same texts. The establishment date may be in the future (a pending program, as in
 * the legacy form). The server checks again, and also that the name is free in the parish.
 */
export const programSchema = z.object({
  name: text(PROGRAM_FIELD_LIMITS.name, PROGRAM_MESSAGES.nameTooLong).min(1, PROGRAM_MESSAGES.nameRequired),
  establishedOn: z.string().min(1, PROGRAM_MESSAGES.establishmentDateRequired),
  status: z.string().refine((value) => STATUSES.includes(value), PROGRAM_MESSAGES.statusInvalid),
  vision: text(PROGRAM_FIELD_LIMITS.text, PROGRAM_MESSAGES.visionTooLong),
  mission: text(PROGRAM_FIELD_LIMITS.text, PROGRAM_MESSAGES.missionTooLong),
  description: text(PROGRAM_FIELD_LIMITS.text, PROGRAM_MESSAGES.descriptionTooLong),
})
