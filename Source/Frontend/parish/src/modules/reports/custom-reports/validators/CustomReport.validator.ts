import { z } from 'zod'

/** The column sizes of Parish.CustomReport (script 110) and the column count of the API validators (`CustomReportLimits`); the API is authoritative. */
export const CUSTOM_REPORT_FIELD_LIMITS = Object.freeze({ name: 50, description: 500, columnsMax: 60 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const CUSTOM_REPORT_MESSAGES = Object.freeze({
  nameRequired: 'Report Name Is Required.',
  nameTooLong: 'Report Name Cannot Exceed 50 Characters.',
  descriptionTooLong: 'Report Description Cannot Exceed 500 Characters.',
  columnsRequired: 'Choose At Least One Column.',
  columnsTooMany: 'A Report Can Hold At Most 60 Columns.',
} as const)

/** The schema of the builder form: a preview of the API validator with the same texts; the server also checks the name and the columns of the type. */
export const customReportSchema = z.object({
  name: z.string().trim().max(CUSTOM_REPORT_FIELD_LIMITS.name, CUSTOM_REPORT_MESSAGES.nameTooLong).min(1, CUSTOM_REPORT_MESSAGES.nameRequired),
  description: z.string().trim().max(CUSTOM_REPORT_FIELD_LIMITS.description, CUSTOM_REPORT_MESSAGES.descriptionTooLong),
  columnIds: z.array(z.string()).min(1, CUSTOM_REPORT_MESSAGES.columnsRequired).max(CUSTOM_REPORT_FIELD_LIMITS.columnsMax, CUSTOM_REPORT_MESSAGES.columnsTooMany),
})

/** The rule of Refresh Data: a preview needs at least one column (the name is not needed yet, as in the legacy builder). */
export const hasPreviewColumns = (columnIds: readonly string[]): boolean => columnIds.length > 0 && columnIds.length <= CUSTOM_REPORT_FIELD_LIMITS.columnsMax
