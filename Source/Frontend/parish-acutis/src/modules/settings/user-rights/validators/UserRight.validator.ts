import { z } from 'zod'
import type { UserRightRow } from '../types/UserRight.types'
import { USER_RIGHT_PORTAL_OPTIONS, changedRights, isDiocesePortal, isParishPortal } from '../utils/userRightUtils'

/** The limits of the API validator (`UserRightValidators`): a save carries 1 to 200 rights, and the diocese and parish search texts are at most 100 characters. */
export const USER_RIGHT_LIMITS = Object.freeze({ minRights: 1, maxRights: 200, dioceseSearch: 100, parishSearch: 100 } as const)

/** The texts of the form rules: the same as the API validator where it has one (Title Case sentences that name the field). */
export const USER_RIGHT_MESSAGES = Object.freeze({
  portalInvalid: 'Portal Must Be Acutis, Diocese Or Parish.',
  roleRequired: 'Role Is Required.',
  dioceseRequired: 'Diocese Is Required For The Diocese Portal.',
  parishRequired: 'Parish Is Required For The Parish Portal.',
  rightsTooMany: 'A Save Can Carry At Most 200 Rights.',
  featureDuplicate: 'A Feature Can Appear Only Once.',
  nothingChanged: 'Change At Least One Access Right Before Saving.',
} as const)

const PORTAL_VALUES: readonly string[] = USER_RIGHT_PORTAL_OPTIONS.map((option) => option.value)

/**
 * Form rules of the page: a preview of the API validator that shows the same texts. The server stays authoritative: it also checks that the
 * role belongs to the portal, the diocese or parish exists, every feature is a page of the portal and the own-access and Acutis Admin guards (409).
 * What is sent is the changed page rows; a save with no change is refused here with its own text instead of the API's "At Least One Right".
 */
export const userRightSchema = () =>
  z
    .object({
      portalId: z.string().refine((value) => PORTAL_VALUES.includes(value), USER_RIGHT_MESSAGES.portalInvalid),
      dioceseId: z.string(),
      parishId: z.string(),
      roleId: z.string().min(1, USER_RIGHT_MESSAGES.roleRequired),
      rights: z.custom<UserRightRow[]>((value) => Array.isArray(value)),
    })
    .superRefine((values, ctx) => {
      if (isDiocesePortal(values.portalId) && values.dioceseId === '') ctx.addIssue({ code: 'custom', path: ['dioceseId'], message: USER_RIGHT_MESSAGES.dioceseRequired })
      if (isParishPortal(values.portalId) && values.parishId === '') ctx.addIssue({ code: 'custom', path: ['parishId'], message: USER_RIGHT_MESSAGES.parishRequired })
      const rights = changedRights(values.rights)
      if (rights.length < USER_RIGHT_LIMITS.minRights) ctx.addIssue({ code: 'custom', path: ['rights'], message: USER_RIGHT_MESSAGES.nothingChanged })
      else if (rights.length > USER_RIGHT_LIMITS.maxRights) ctx.addIssue({ code: 'custom', path: ['rights'], message: USER_RIGHT_MESSAGES.rightsTooMany })
      else if (new Set(rights.map((right) => right.featureId)).size !== rights.length) ctx.addIssue({ code: 'custom', path: ['rights'], message: USER_RIGHT_MESSAGES.featureDuplicate })
    })

