import { z } from 'zod'

/** The access values of `Event.ModuleRight.AccessRight` as the radio options carry them; the API validator is authoritative. */
export const ROLE_RIGHT_ACCESS = Object.freeze({ none: '0', readWrite: '1', readOnly: '2' } as const)

/** The messages of the User Rights page, the same texts as the server where the server has one. */
export const ROLE_RIGHT_MESSAGES = Object.freeze({
  roleRequired: 'Role Is Required.',
  rightsRequired: 'At Least One Page Right Is Required.',
  featureInvalid: 'Page Is Not Valid.',
  accessInvalid: 'Access Must Be None, Read Only Or Read/Write.',
  duplicate: 'A Page Appears More Than Once.',
} as const)

/** The body of the save: a role, at least one page right, each access 0 to 2 and no page twice (`RoleRightDTOValidator` on the server). */
export const roleRightSchema = z.object({
  roleId: z.number().int().min(1, ROLE_RIGHT_MESSAGES.roleRequired),
  rights: z
    .array(z.object({
      featureId: z.number().int().min(1, ROLE_RIGHT_MESSAGES.featureInvalid),
      accessRight: z.number().int().min(0, ROLE_RIGHT_MESSAGES.accessInvalid).max(2, ROLE_RIGHT_MESSAGES.accessInvalid),
    }))
    .min(1, ROLE_RIGHT_MESSAGES.rightsRequired)
    .refine((rights) => new Set(rights.map((right) => right.featureId)).size === rights.length, ROLE_RIGHT_MESSAGES.duplicate),
})
