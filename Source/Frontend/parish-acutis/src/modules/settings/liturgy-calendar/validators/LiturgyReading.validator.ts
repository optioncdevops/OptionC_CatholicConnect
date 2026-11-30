import { z } from 'zod'
import { isoDatePart } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/*
 * Form rules of the add and edit reading screens: a preview of the API validator (`LiturgyReadingDTOValidator`, with the limits of the
 * ParishAcutis.LiturgyReading columns) that shows the same texts, so a refused form reads the same before and after the call. The server
 * stays authoritative: it also refuses a date that already has a reading (409).
 */

/** Column sizes of ParishAcutis.LiturgyReading (`LiturgyReadingLimits` of the API): the title is `nvarchar(500)`, every reading text `nvarchar(max)` capped at 20,000. */
export const LITURGY_FIELD_LIMITS = Object.freeze({ title: 500, text: 20000 } as const)

/** The dates the API accepts (years 1900 to 2100, a future date included); the date control and the schema use the same bounds. */
export const LITURGY_DATE_LIMITS = Object.freeze({ min: '1900-01-01', max: '2100-12-31' } as const)

/** The texts of the form rules: Title Case sentences that name the field (the same words as the API validator). */
export const LITURGY_MESSAGES = Object.freeze({
  dateRequired: 'Date Is Required.',
  dateRange: 'Date Must Be Between The Years 1900 And 2100.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be At Most 500 Characters.',
  firstReadingRequired: 'First Reading Is Required.',
  firstReadingTooLong: 'First Reading Must Be At Most 20,000 Characters.',
  psalmsTooLong: 'Psalms Must Be At Most 20,000 Characters.',
  secondReadingTooLong: 'Second Reading Must Be At Most 20,000 Characters.',
  alleluiaRequired: 'Alleluia Is Required.',
  alleluiaTooLong: 'Alleluia Must Be At Most 20,000 Characters.',
  gospelRequired: 'Gospel Is Required.',
  gospelTooLong: 'Gospel Must Be At Most 20,000 Characters.',
  dayOfSpecialTooLong: 'Day Of Special Must Be At Most 20,000 Characters.',
  notesTooLong: 'Notes Must Be At Most 20,000 Characters.',
} as const)

const requiredText = (required: string, max: number, tooLong: string) => z.string().trim().min(1, required).max(max, tooLong)
const optionalText = (tooLong: string) => z.string().trim().max(LITURGY_FIELD_LIMITS.text, tooLong)

/** True when the text is a real `yyyy-MM-dd` date inside the accepted years. */
const isAcceptedDate = (value: string): boolean => {
  const date = isoDatePart(value)
  return date !== '' && date === value && date >= LITURGY_DATE_LIMITS.min && date <= LITURGY_DATE_LIMITS.max
}

/** The schema of the form: the date, the title and the three mandatory readings are required, the other four texts are optional. */
export const liturgyReadingSchema = z.object({
  liturgyDate: z.string().min(1, LITURGY_MESSAGES.dateRequired).refine((value) => value === '' || isAcceptedDate(value), LITURGY_MESSAGES.dateRange),
  liturgyTitle: requiredText(LITURGY_MESSAGES.titleRequired, LITURGY_FIELD_LIMITS.title, LITURGY_MESSAGES.titleTooLong),
  firstReading: requiredText(LITURGY_MESSAGES.firstReadingRequired, LITURGY_FIELD_LIMITS.text, LITURGY_MESSAGES.firstReadingTooLong),
  psalms: optionalText(LITURGY_MESSAGES.psalmsTooLong),
  secondReading: optionalText(LITURGY_MESSAGES.secondReadingTooLong),
  alleluia: requiredText(LITURGY_MESSAGES.alleluiaRequired, LITURGY_FIELD_LIMITS.text, LITURGY_MESSAGES.alleluiaTooLong),
  gospel: requiredText(LITURGY_MESSAGES.gospelRequired, LITURGY_FIELD_LIMITS.text, LITURGY_MESSAGES.gospelTooLong),
  dayOfSpecial: optionalText(LITURGY_MESSAGES.dayOfSpecialTooLong),
  notes: optionalText(LITURGY_MESSAGES.notesTooLong),
})

/** The import file rules of the API (`LiturgyReadingLimits`): one Excel workbook (.xlsx) of at most 2 MB and 1,000 rows. */
export const LITURGY_IMPORT_LIMITS = Object.freeze({ maxSizeMb: 2, maxRows: 1000, extensions: ['xlsx'] } as const)

/** The texts of the import file check: Title Case sentences that name the field. */
export const LITURGY_IMPORT_MESSAGES = Object.freeze({
  fileRequired: 'File Is Required.',
  fileEmpty: 'File Is Empty.',
  fileType: 'File Must Be An Excel Workbook (.xlsx).',
  fileSize: 'File Must Be At Most 2 MB.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with the chosen import file (none chosen, empty, wrong type, larger than the limit), or `undefined` when it is acceptable. The upload step uses it before the post. */
export const validateReadingImportFile = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = LITURGY_IMPORT_LIMITS.extensions
  if (!file) return LITURGY_IMPORT_MESSAGES.fileRequired
  if (!allowed.includes(extensionOf(file.name))) return LITURGY_IMPORT_MESSAGES.fileType
  if (file.size === 0) return LITURGY_IMPORT_MESSAGES.fileEmpty
  if (file.size > megabytesToBytes(LITURGY_IMPORT_LIMITS.maxSizeMb)) return LITURGY_IMPORT_MESSAGES.fileSize
  return undefined
}
