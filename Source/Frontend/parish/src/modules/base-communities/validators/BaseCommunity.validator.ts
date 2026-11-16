import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.BaseCommunity (script 084) and the rules of the API validators (`BaseCommunityLimits`, `BaseCommunityDTOValidator`); the API is authoritative. */
export const BASE_COMMUNITY_FIELD_LIMITS = Object.freeze({ name: 100, area: 250, description: 500 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const BASE_COMMUNITY_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be 100 Characters Or Fewer.',
  areaRequired: 'Area Covered Is Required.',
  areaTooLong: 'Area Covered Must Be 250 Characters Or Fewer.',
  establishmentDateRequired: 'Establishment Date Is Required.',
  establishmentDateInFuture: 'Establishment Date Cannot Be In The Future.',
  descriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the base community form: a preview of the API validator with the same texts. The president (edit only) is chosen from the heads of its families;
 * the server checks that, and that the name is free in the parish.
 */
export const baseCommunitySchema = z
  .object({
    name: text(BASE_COMMUNITY_FIELD_LIMITS.name, BASE_COMMUNITY_MESSAGES.nameTooLong).min(1, BASE_COMMUNITY_MESSAGES.nameRequired),
    areaCovered: text(BASE_COMMUNITY_FIELD_LIMITS.area, BASE_COMMUNITY_MESSAGES.areaTooLong).min(1, BASE_COMMUNITY_MESSAGES.areaRequired),
    establishedOn: z.string().min(1, BASE_COMMUNITY_MESSAGES.establishmentDateRequired),
    isActive: z.boolean(),
    presidentMemberId: z.string(),
    description: text(BASE_COMMUNITY_FIELD_LIMITS.description, BASE_COMMUNITY_MESSAGES.descriptionTooLong),
  })
  .superRefine((v, ctx) => {
    if (isFutureIsoDate(v.establishedOn)) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: BASE_COMMUNITY_MESSAGES.establishmentDateInFuture })
  })
