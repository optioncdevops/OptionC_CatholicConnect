import { z } from 'zod'
import type { UserRightRow } from '../types/UserRight.types'
import { changedRights } from '../utils/userRightUtils'

/** The limits of the API validator (`UserRightValidators`): a save carries 1 to 200 rights. */
export const USER_RIGHT_LIMITS = Object.freeze({ minRights: 1, maxRights: 200 } as const)

/** The texts of the form rules: the same as the API validator where it has one (Title Case sentences that name the field). */
export const USER_RIGHT_MESSAGES = Object.freeze({
  roleRequired: 'Role Is Required.',
  rightsTooMany: 'A Save Can Carry At Most 200 Rights.',
  featureDuplicate: 'A Feature Can Appear Only Once.',
  nothingChanged: 'Change At Least One Access Right Before Saving.',
} as const)

/**
 * Form rules of the page: a preview of the API validator that shows the same texts. The server stays authoritative: it also checks that the
 * role is one the diocese can edit, every feature is a page of the menu and the own-access and Admin guards (409). What is sent is the changed
 * page rows; a save with no change is refused here with its own text instead of the API's "At Least One Right".
 */
export const userRightSchema = () =>
  z
    .object({
      roleId: z.string().min(1, USER_RIGHT_MESSAGES.roleRequired),
      rights: z.custom<UserRightRow[]>((value) => Array.isArray(value)),
    })
    .superRefine((values, ctx) => {
      const rights = changedRights(values.rights)
      if (rights.length < USER_RIGHT_LIMITS.minRights) ctx.addIssue({ code: 'custom', path: ['rights'], message: USER_RIGHT_MESSAGES.nothingChanged })
      else if (rights.length > USER_RIGHT_LIMITS.maxRights) ctx.addIssue({ code: 'custom', path: ['rights'], message: USER_RIGHT_MESSAGES.rightsTooMany })
      else if (new Set(rights.map((right) => right.featureId)).size !== rights.length) ctx.addIssue({ code: 'custom', path: ['rights'], message: USER_RIGHT_MESSAGES.featureDuplicate })
    })
