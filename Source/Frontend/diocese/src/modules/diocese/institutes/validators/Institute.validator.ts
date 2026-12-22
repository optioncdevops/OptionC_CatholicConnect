import { z } from 'zod'
import { containsHtmlTag, isCodeText } from '@app/utilities/textRules'

/*
 * Form rules of the institute screens: a preview of the API validators (`InstituteDTOValidator`, `InstituteUpdateDTOValidator`) with the same
 * limits (the Diocese.Institute column sizes) and the legacy rule that the name has no digit. Whether the id or the name is already used
 * is decided by the server.
 */

/** Column sizes of Diocese.Institute; the API validator is authoritative. */
export const INSTITUTE_FIELD_LIMITS = Object.freeze({ code: 15, name: 250 } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's. */
export const INSTITUTE_MESSAGES = Object.freeze({
  codeRequired: 'Institute Id Is Required.',
  codeTooLong: 'Institute Id Is Too Long.',
  codeInvalid: 'Institute Id Must Start With A Letter Or Digit And Contain Only Letters, Digits, Periods, Underscores And Hyphens.',
  nameRequired: 'Institute Name Is Required.',
  nameTooLong: 'Institute Name Is Too Long.',
  nameInvalid: 'Institute Name Cannot Contain Digits.',
  nameHtml: 'Institute Name Must Not Contain HTML Tags.',
  manageByRequired: 'Manage By Is Required.',
  isActiveRequired: 'Status Is Required.',
} as const)

const NAME_PATTERN = /^\D+$/

/** The schema of the institute form (every field is text; `toInput` of the module turns it into the API body). */
export const instituteSchema = z.object({
  code: z.string().trim().min(1, INSTITUTE_MESSAGES.codeRequired).max(INSTITUTE_FIELD_LIMITS.code, INSTITUTE_MESSAGES.codeTooLong).refine(isCodeText, INSTITUTE_MESSAGES.codeInvalid),
  name: z.string().trim().min(1, INSTITUTE_MESSAGES.nameRequired).max(INSTITUTE_FIELD_LIMITS.name, INSTITUTE_MESSAGES.nameTooLong).regex(NAME_PATTERN, INSTITUTE_MESSAGES.nameInvalid).refine((value) => !containsHtmlTag(value), INSTITUTE_MESSAGES.nameHtml),
  manageBy: z.string().refine((value) => value === '1' || value === '2', INSTITUTE_MESSAGES.manageByRequired),
  isActive: z.string().refine((value) => value === '1' || value === '0', INSTITUTE_MESSAGES.isActiveRequired),
})
