import { z } from 'zod'

/** The column size the API validator allows (`DioceseLimits`, `dbo.Role.RoleName`): a role name 50. */
export const SUPPORT_DATA_FIELD_LIMITS = Object.freeze({ roleName: 50 } as const)

/** The texts of the form rules (the same as the API validator, `SupportDataValidators`). */
export const SUPPORT_DATA_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Is Too Long.',
} as const)

/**
 * Form rules of the add and edit dialog (User Role, the one editable list): a preview of the API validator that shows the same texts. The server
 * stays authoritative: it also refuses a duplicate name, a global role and a role of another diocese.
 */
export const supportDataSchema = z.object({
  name: z.string().trim().min(1, SUPPORT_DATA_MESSAGES.nameRequired).max(SUPPORT_DATA_FIELD_LIMITS.roleName, SUPPORT_DATA_MESSAGES.nameTooLong),
})
