import { z } from 'zod'
import { hasMarkup } from '@app/utilities/richText'

/*
 * Form rules of the custom report builder: a preview of the API validators (`SaveCustomReportDTOValidator`, `UpdateCustomReportDTOValidator`, `RunCustomReportQueryValidator`,
 * authoritative) with the same limits (the Diocese.CustomReport column sizes and the column cap). Whether the name is already used in the diocese for that type, and whether a
 * column belongs to the type and is active, are decided by the server (409 and 422).
 */

/** Column sizes of Diocese.CustomReport (name 100, description 500) and the number of columns one report holds (1 to 40, each once). */
export const CUSTOM_REPORT_FIELD_LIMITS = Object.freeze({ name: 100, description: 500, minColumns: 1, maxColumns: 40 } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const CUSTOM_REPORT_MESSAGES = Object.freeze({
  nameHasMarkup: 'Report Name Cannot Contain HTML Tags.',
  typeRequired: 'Report Type Is Required.',
  nameRequired: 'Report Name Is Required.',
  nameTooLong: 'Report Name Is Too Long.',
  descriptionTooLong: 'Report Description Is Too Long.',
  columnsRequired: 'At Least One Column Is Required.',
  columnsTooMany: 'Too Many Columns Were Selected.',
  columnsRepeated: 'Every Column Can Be Selected Once.',
} as const)

/** The schema of the builder form: the type, the name (100) and between 1 and 40 different columns are required; the description (500) is optional. */
export const customReportSchema = z.object({
  typeId: z.string().min(1, CUSTOM_REPORT_MESSAGES.typeRequired),
  name: z.string().trim().min(1, CUSTOM_REPORT_MESSAGES.nameRequired).max(CUSTOM_REPORT_FIELD_LIMITS.name, CUSTOM_REPORT_MESSAGES.nameTooLong).refine((value) => !hasMarkup(value), CUSTOM_REPORT_MESSAGES.nameHasMarkup),
  description: z.string().trim().max(CUSTOM_REPORT_FIELD_LIMITS.description, CUSTOM_REPORT_MESSAGES.descriptionTooLong),
  columnIds: z
    .array(z.string())
    .min(CUSTOM_REPORT_FIELD_LIMITS.minColumns, CUSTOM_REPORT_MESSAGES.columnsRequired)
    .max(CUSTOM_REPORT_FIELD_LIMITS.maxColumns, CUSTOM_REPORT_MESSAGES.columnsTooMany)
    .refine((ids) => new Set(ids).size === ids.length, CUSTOM_REPORT_MESSAGES.columnsRepeated),
})

/** The message that refuses a preview (a type and 1 to 40 different columns are needed), or `undefined` when the preview can run. */
export const validateCustomReportPreview = (typeId: string, columnIds: readonly string[]): string | undefined => {
  if (typeId === '') return CUSTOM_REPORT_MESSAGES.typeRequired
  if (columnIds.length < CUSTOM_REPORT_FIELD_LIMITS.minColumns) return CUSTOM_REPORT_MESSAGES.columnsRequired
  if (columnIds.length > CUSTOM_REPORT_FIELD_LIMITS.maxColumns) return CUSTOM_REPORT_MESSAGES.columnsTooMany
  return new Set(columnIds).size === columnIds.length ? undefined : CUSTOM_REPORT_MESSAGES.columnsRepeated
}
