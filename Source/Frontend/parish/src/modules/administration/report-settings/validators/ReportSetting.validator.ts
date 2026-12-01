import { z } from 'zod'

/** The texts of the form rule (the same as the API validator, `CertificateTemplateDTOValidator`). */
export const REPORT_SETTING_MESSAGES = Object.freeze({
  templateRequired: 'Template Is Required.',
} as const)

/** A sacrament card: one template must be chosen. Whether it fits the sacrament is the API's rule (422). */
export const certificateTemplateSchema = z.object({
  templateId: z.string().min(1, REPORT_SETTING_MESSAGES.templateRequired),
})
