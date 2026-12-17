import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** Column sizes of Parish.CertificateTemplate (scripts 612, 642 and 925; diocese templates live there too); the API validator (`CertificateTemplateLimits`) is authoritative. */
export const CERTIFICATE_TEMPLATE_FIELD_LIMITS = Object.freeze({
  name: 100,
  description: 300,
} as const)

/** The banner rules of the API (`CertificateTemplateDetailsBaseDTOValidator`, `CertificateTemplateLimits.BannerMaxBytes`): PNG or JPEG, at most 1 MB (the API checks the content too). */
export const CERTIFICATE_BANNER_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules (the same as the Diocese API validators, `CertificateTemplateCreateDTOValidator`, `CertificateTemplateUpdateDTOValidator`). */
export const REPORT_SETTING_MESSAGES = Object.freeze({
  sacramentRequired: 'Sacrament Is Required.',
  sacramentInvalid: 'Sacrament Is Not Valid.',
  nameRequired: 'Template Name Is Required.',
  nameTooLong: `Template Name Must Be At Most ${CERTIFICATE_TEMPLATE_FIELD_LIMITS.name} Characters.`,
  descriptionTooLong: `Description Must Be At Most ${CERTIFICATE_TEMPLATE_FIELD_LIMITS.description} Characters.`,
  bannerType: 'Banner Image Must Be A PNG Or JPEG Image.',
  bannerSize: 'Banner Image Must Be 1 MB Or Smaller.',
  bannerEmpty: 'The Banner Image Is Empty.',
} as const)

/** The sacrament values the API accepts (`CertificateSacrament`: 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony), as select values. */
const SACRAMENT_VALUES: readonly string[] = Object.freeze(['1', '2', '3', '4'])

const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a banner file (wrong type, empty, or larger than the limit), or `undefined` when it is acceptable; the drop area and the schema use the same limits. */
export const validateCertificateBanner = (file: File): string | undefined => {
  const allowed: readonly string[] = CERTIFICATE_BANNER_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return REPORT_SETTING_MESSAGES.bannerType
  if (file.size === 0) return REPORT_SETTING_MESSAGES.bannerEmpty
  if (file.size > megabytesToBytes(CERTIFICATE_BANNER_FILE_LIMITS.maxSizeMb)) return REPORT_SETTING_MESSAGES.bannerSize
  return undefined
}

/**
 * The template dialog: a sacrament, a name of at most 100 characters, a description of at most 300 and at most one banner (PNG or JPEG, at most 1 MB). The
 * template to copy is optional (blank certificate); whether it is available to the diocese and whether the name is free are the API's rules (422, 409).
 */
export const certificateTemplateDetailsSchema = z
  .object({
    sacramentType: z.string().min(1, REPORT_SETTING_MESSAGES.sacramentRequired).refine((value) => value === '' || SACRAMENT_VALUES.includes(value), REPORT_SETTING_MESSAGES.sacramentInvalid),
    sourceTemplateId: z.string(),
    name: z.string().trim().min(1, REPORT_SETTING_MESSAGES.nameRequired).max(CERTIFICATE_TEMPLATE_FIELD_LIMITS.name, REPORT_SETTING_MESSAGES.nameTooLong),
    description: z.string().max(CERTIFICATE_TEMPLATE_FIELD_LIMITS.description, REPORT_SETTING_MESSAGES.descriptionTooLong),
    banner: z.array(z.instanceof(File)).max(1),
    removeBanner: z.boolean(),
  })
  .superRefine((v, ctx) => {
    const bannerProblem = v.banner[0] ? validateCertificateBanner(v.banner[0]) : undefined
    if (bannerProblem) ctx.addIssue({ code: 'custom', path: ['banner'], message: bannerProblem })
  })
