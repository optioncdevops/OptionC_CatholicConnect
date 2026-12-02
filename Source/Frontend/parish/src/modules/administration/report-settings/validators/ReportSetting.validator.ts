import { z } from 'zod'

/** The column sizes of a custom template (`CertificateTemplateLimits`, Parish.CertificateTemplate); the API validator is authoritative. */
export const CERTIFICATE_TEMPLATE_FIELD_LIMITS = Object.freeze({ name: 100, description: 300 } as const)

/** The preview image rules of the API (`CustomCertificateTemplateDTOValidator`): a PNG or JPEG of at most 2 MB. */
export const CERTIFICATE_TEMPLATE_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules (the same as the API validator, `CertificateTemplateValidators`). */
export const REPORT_SETTING_MESSAGES = Object.freeze({
  sacramentRequired: 'Sacrament Is Required.',
  nameRequired: 'Template Name Is Required.',
  nameTooLong: 'Template Name Must Be 100 Characters Or Fewer.',
  descriptionTooLong: 'Description Must Be 300 Characters Or Fewer.',
  imageRequired: 'A Template Image Is Required.',
} as const)

/**
 * The Add Template form: the sacrament, a name of at most 100 characters, a description of at most 300 and one preview image (required; its type and size are
 * checked by the dropzone with `CERTIFICATE_TEMPLATE_FILE_LIMITS`). Whether the name is already used is the API's rule (409).
 */
export const customCertificateTemplateSchema = z.object({
  sacramentType: z.string().min(1, REPORT_SETTING_MESSAGES.sacramentRequired),
  name: z.string().trim().min(1, REPORT_SETTING_MESSAGES.nameRequired).max(CERTIFICATE_TEMPLATE_FIELD_LIMITS.name, REPORT_SETTING_MESSAGES.nameTooLong),
  description: z.string().trim().max(CERTIFICATE_TEMPLATE_FIELD_LIMITS.description, REPORT_SETTING_MESSAGES.descriptionTooLong),
  image: z.array(z.instanceof(File)).min(1, REPORT_SETTING_MESSAGES.imageRequired),
})
