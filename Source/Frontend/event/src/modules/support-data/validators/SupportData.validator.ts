import { z } from 'zod'

/** The column size of Event.SupportData.Name; the API validator (`SupportDataLimits`) is authoritative. */
export const SUPPORT_DATA_FIELD_LIMITS = Object.freeze({ name: 50 } as const)

/** The texts of the form rules (the same as the API validator). */
export const SUPPORT_DATA_MESSAGES = Object.freeze({
  nameRequired: (label: string) => `${label} is required.`,
  nameTooLong: 'Name must be at most 50 characters.',
  nameInvalid: 'Name can only contain letters, digits, spaces, apostrophes, hyphens, ampersands, periods, commas, slashes and parentheses.',
} as const)

/** Letters (any language), digits, spaces and the punctuation ' - & . , / ( ) (the legacy input allowed the comma, the slash and the parentheses). */
const NAME_PATTERN = /^[\p{L}\p{N} '\-&.,/()]+$/u

/** Form rules of the add and edit dialog for the list named `label` ("Location is required."): a preview of the API validator that shows the same texts. The server stays authoritative (it also refuses a duplicate name). */
export const supportDataSchema = (label: string) => z.object({
  name: z
    .string()
    .trim()
    .min(1, SUPPORT_DATA_MESSAGES.nameRequired(label))
    .max(SUPPORT_DATA_FIELD_LIMITS.name, SUPPORT_DATA_MESSAGES.nameTooLong)
    .regex(NAME_PATTERN, SUPPORT_DATA_MESSAGES.nameInvalid),
})
