import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The sizes and ranges of Event.BadgeTemplate (`BadgeLimits` of the Event API); the API validator is authoritative. */
export const BADGE_FIELD_LIMITS = Object.freeze({
  title: 100,
  bodyText: 500,
  fontSizeMin: 12,
  fontSizeMax: 48,
  fontSizeStep: 1,
} as const)

/** The people of one print: 1 to 200 keys (`Badge/PrintBadges`). */
export const BADGE_SELECTION_LIMITS = Object.freeze({
  minPeople: 1,
  maxPeople: 200,
} as const)

/** The background image rules of the API (`Badge/SaveBadgeTemplate`): JPG, JPEG or PNG, at most 1 MB, a declared name of at most 100 characters. */
export const BADGE_FILE_LIMITS = Object.freeze({
  imageMaxSizeMb: 1,
  maxFileNameLength: 100,
  extensions: ['jpg', 'jpeg', 'png'],
} as const)

/** The alignment choice of the form (the radio group holds text): `1` left, `2` centre, `3` right. */
export const BADGE_ALIGNMENT = Object.freeze({ left: '1', center: '2', right: '3' } as const)

/** The placeholders the API replaces when it prints (every occurrence). */
export const BADGE_PLACEHOLDERS: readonly string[] = ['[NAME]', '[EVENTNAME]', '[LOCATION]', '[USERROLE]']

/** The warning of a badge text without a placeholder (the form still saves it: a fixed text can be wanted). */
export const BADGE_NO_PLACEHOLDER_WARNING = 'This text has no placeholder, so every badge prints exactly this text and not the name of the person. Add [NAME] to print the name of each person.'

/** The default text colour of a new template (black). */
export const BADGE_DEFAULT_COLOR = '#000000'

/** The default font size of a new template. */
export const BADGE_DEFAULT_FONT_SIZE = 24

/** The texts of the form rules: the same as the API validator and its result codes. */
export const BADGE_MESSAGES = Object.freeze({
  titleRequired: 'Template title is required and must be at most 100 characters.',
  bodyTextRequired: 'Badge text is required and must be at most 500 characters.',
  colorRequired: 'Text color is required.',
  colorInvalid: 'Text color must be a color like #1A2B3C.',
  fontSizeRequired: 'Font size is required.',
  fontSizeRange: 'Font size must be between 12 and 48.',
  alignmentInvalid: 'Alignment must be left, center or right.',
  imageType: 'The background image must be a PNG or JPEG image.',
  imageSize: 'The background image must be at most 1 MB.',
  fileNameTooLong: 'The file name must be at most 100 characters.',
  selectionRange: 'Select between 1 and 200 people to print.',
  templateRequired: 'Choose a badge template.',
} as const)

const COLOR_PATTERN = /^#[0-9a-fA-F]{6}$/

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a background image file (type, size, name length), or `undefined` when it is acceptable. The upload control uses the same limits. */
export const validateBadgeImage = (file: File): string | undefined => {
  const allowed: readonly string[] = BADGE_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return BADGE_MESSAGES.imageType
  if (file.size > megabytesToBytes(BADGE_FILE_LIMITS.imageMaxSizeMb)) return BADGE_MESSAGES.imageSize
  if (file.name.length > BADGE_FILE_LIMITS.maxFileNameLength) return BADGE_MESSAGES.fileNameTooLong
  return undefined
}

/** The problem with the number of people chosen for a print (1 to 200), or `undefined` when it is acceptable. */
export const validateBadgeSelection = (count: number): string | undefined =>
  count < BADGE_SELECTION_LIMITS.minPeople || count > BADGE_SELECTION_LIMITS.maxPeople ? BADGE_MESSAGES.selectionRange : undefined

/**
 * Form rules of the template form, a preview of the API validator with the same texts: the title, the plain text, the colour, the font size, the
 * alignment and the optional background image. The API also refuses a title already used by the event or a system template.
 */
export const badgeTemplateSchema = z.object({
  title: z.string().trim().min(1, BADGE_MESSAGES.titleRequired).max(BADGE_FIELD_LIMITS.title, BADGE_MESSAGES.titleRequired),
  bodyText: z.string().trim().min(1, BADGE_MESSAGES.bodyTextRequired).max(BADGE_FIELD_LIMITS.bodyText, BADGE_MESSAGES.bodyTextRequired),
  textColor: z.string().min(1, BADGE_MESSAGES.colorRequired).regex(COLOR_PATTERN, BADGE_MESSAGES.colorInvalid),
  fontSize: z.number().optional().superRefine((value, ctx) => {
    if (value === undefined) ctx.addIssue({ code: 'custom', message: BADGE_MESSAGES.fontSizeRequired })
    else if (!Number.isInteger(value) || value < BADGE_FIELD_LIMITS.fontSizeMin || value > BADGE_FIELD_LIMITS.fontSizeMax) ctx.addIssue({ code: 'custom', message: BADGE_MESSAGES.fontSizeRange })
  }),
  alignment: z.string().refine((value) => value === BADGE_ALIGNMENT.left || value === BADGE_ALIGNMENT.center || value === BADGE_ALIGNMENT.right, BADGE_MESSAGES.alignmentInvalid),
  image: z.array(z.custom<File>((value) => value instanceof File)).superRefine((files, ctx) => {
    const problem = files[0] ? validateBadgeImage(files[0]) : undefined
    if (problem) ctx.addIssue({ code: 'custom', message: problem })
  }),
})
