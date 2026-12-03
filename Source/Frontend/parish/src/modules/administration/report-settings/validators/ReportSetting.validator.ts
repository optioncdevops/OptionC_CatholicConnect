import { z } from 'zod'

/** Column sizes of Parish.CertificateTemplate (scripts 612 and 642); the API validator (`CertificateTemplateLimits`) is authoritative. */
export const CERTIFICATE_TEMPLATE_FIELD_LIMITS = Object.freeze({
  name: 100,
  description: 300,
} as const)

/** The banner rules of the API (`CertificateTemplateBannerDTOValidator`, `CertificateTemplateLimits.BannerMaxBytes`): PNG or JPEG, at most 1 MB. */
export const CERTIFICATE_BANNER_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules (the same as the API validators, `CertificateTemplateDTOValidator`, `CertificateTemplateCreateDTOValidator`, `CertificateTemplateUpdateDTOValidator`). */
export const REPORT_SETTING_MESSAGES = Object.freeze({
  sacramentRequired: 'Sacrament Must Be Baptism, First Holy Communion, Confirmation Or Matrimony.',
  nameRequired: 'Template Name Is Required.',
  nameTooLong: `Template Name Must Be At Most ${CERTIFICATE_TEMPLATE_FIELD_LIMITS.name} Characters.`,
  descriptionTooLong: `Description Must Be At Most ${CERTIFICATE_TEMPLATE_FIELD_LIMITS.description} Characters.`,
} as const)

/**
 * The template dialog: a sacrament, a name of at most 100 characters and a description of at most 300. The template to copy is optional (blank certificate);
 * whether it is available to the parish and whether the name is free are the API's rules (422, 409).
 */
export const certificateTemplateDetailsSchema = z.object({
  sacramentType: z.string().min(1, REPORT_SETTING_MESSAGES.sacramentRequired),
  sourceTemplateId: z.string(),
  name: z.string().trim().min(1, REPORT_SETTING_MESSAGES.nameRequired).max(CERTIFICATE_TEMPLATE_FIELD_LIMITS.name, REPORT_SETTING_MESSAGES.nameTooLong),
  description: z.string().max(CERTIFICATE_TEMPLATE_FIELD_LIMITS.description, REPORT_SETTING_MESSAGES.descriptionTooLong),
})
