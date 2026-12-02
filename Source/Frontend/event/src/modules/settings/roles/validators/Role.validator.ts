import { z } from 'zod'

/** The column size of Event.Role.RoleName (`RoleLimits` of the Event API); the API validator is authoritative. */
export const ROLE_FIELD_LIMITS = Object.freeze({
  name: 50,
} as const)

/** The texts of the form rules: the same as the API validator (`RoleDTOValidator`). */
export const ROLE_MESSAGES = Object.freeze({
  nameRequired: 'Role name is required and must be at most 50 characters.',
  nameInvalid: 'Role name can contain letters, digits, spaces, apostrophes, hyphens, dots, ampersands and parentheses only.',
} as const)

/** Letters, digits, spaces, apostrophes, hyphens, dots, ampersands and parentheses (`RoleLimits.NamePattern`). */
const NAME_PATTERN = /^[\p{L}\p{N} '\-.&()]*$/u

/** Form rules of the role form, a preview of the API validator with the same texts; the required message comes first. */
export const roleSchema = z.object({
  roleName: z.string().trim().min(1, ROLE_MESSAGES.nameRequired).max(ROLE_FIELD_LIMITS.name, ROLE_MESSAGES.nameRequired).regex(NAME_PATTERN, ROLE_MESSAGES.nameInvalid),
})
