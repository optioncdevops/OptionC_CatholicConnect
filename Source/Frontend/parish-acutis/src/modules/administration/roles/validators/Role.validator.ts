import { z } from 'zod'

/** The column size of `ParishAcutis.Role.Name`; the API validator (`RoleLimits`) is authoritative. */
export const ROLE_FIELD_LIMITS = Object.freeze({ name: 50 } as const)

/** The texts of the form rules (the same as the API validator, `RoleMessages`). */
export const ROLE_MESSAGES = Object.freeze({
  nameRequired: 'Role Name Is Required.',
  nameTooLong: 'Role Name Must Be At Most 50 Characters.',
} as const)

/**
 * Form rules of the add and edit dialog: a preview of the API validator that shows the same texts. The server stays authoritative: it also refuses a
 * duplicate name and a system role.
 */
export const roleSchema = z.object({
  name: z.string().trim().min(1, ROLE_MESSAGES.nameRequired).max(ROLE_FIELD_LIMITS.name, ROLE_MESSAGES.nameTooLong),
})
