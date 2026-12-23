import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes the API validator allows (`ParishSettingLimits`): a Family, Member or Staff code prefix 15, a register prefix 5. */
export const GENERAL_SETTING_FIELD_LIMITS = Object.freeze({ profilePrefix: 15, registerPrefix: 5 } as const)

/** The banner rules of the API (`BannerDTOValidator`): PNG or JPEG, at most 2 MB; a parish keeps at most 10. */
export const BANNER_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['png', 'jpg', 'jpeg'], maxCount: 10 } as const)

/** The texts of the form rules (the same as the API validator, `ParishSettingValidators`). */
export const GENERAL_SETTING_MESSAGES = Object.freeze({
  profilePrefixTooLong: 'A Code Prefix Must Be 15 Characters Or Fewer.',
  registerPrefixTooLong: 'A Register Prefix Must Be 5 Characters Or Fewer.',
  bannerType: 'A Banner Image Must Be A PNG Or JPEG Image.',
  bannerSize: 'A Banner Image Must Be 2 MB Or Smaller.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a banner file (wrong type, or larger than the limit), or `undefined` when it is acceptable. The upload control and the page use the same limits. */
export const validateBanner = (file: File): string | undefined => {
  const allowed: readonly string[] = BANNER_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return GENERAL_SETTING_MESSAGES.bannerType
  if (file.size > megabytesToBytes(BANNER_FILE_LIMITS.maxSizeMb)) return GENERAL_SETTING_MESSAGES.bannerSize
  return undefined
}

const profilePrefix = z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.profilePrefix, GENERAL_SETTING_MESSAGES.profilePrefixTooLong)
const registerPrefix = z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.registerPrefix, GENERAL_SETTING_MESSAGES.registerPrefixTooLong)

/**
 * Form rules of the settings form: a preview of the API validator that shows the same texts. Every prefix is optional (owner request 2026-12-11: a code without a
 * prefix is the number alone) and has a maximum length; with manual codes the prefixes are not sent. The server stays authoritative.
 */
export const parishSettingSchema = z
  .object({
    codeFormat: z.enum(['automatic', 'manual']),
    familyCodePrefix: profilePrefix,
    memberCodePrefix: profilePrefix,
    staffCodePrefix: profilePrefix,
    baptismCodePrefix: registerPrefix,
    eucharistCodePrefix: registerPrefix,
    confirmationCodePrefix: registerPrefix,
    matrimonyCodePrefix: registerPrefix,
    anointingCodePrefix: registerPrefix,
    bereavementCodePrefix: registerPrefix,
    allowFamilyHeadUpdate: z.boolean(),
    allowMemberContactUpdate: z.boolean(),
  })
