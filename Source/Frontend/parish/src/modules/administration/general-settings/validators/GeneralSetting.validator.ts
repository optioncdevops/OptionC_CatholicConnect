import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes the API validator allows (`ParishSettingLimits`): a Family, Member or Staff id prefix 15, a register prefix 5. */
export const GENERAL_SETTING_FIELD_LIMITS = Object.freeze({ profilePrefix: 15, registerPrefix: 5 } as const)

/** The banner rules of the API (`BannerDTOValidator`): PNG or JPEG, at most 2 MB; a parish keeps at most 10. */
export const BANNER_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['png', 'jpg', 'jpeg'], maxCount: 10 } as const)

/** The texts of the form rules (the same as the API validator, `ParishSettingValidators`). */
export const GENERAL_SETTING_MESSAGES = Object.freeze({
  profilePrefixRequired: 'Family, Member And Staff Id Prefixes Are Required For Automatic Ids.',
  profilePrefixTooLong: 'An Id Prefix Must Be 15 Characters Or Fewer.',
  registerPrefixRequired: 'Every Sacramental Register Prefix Is Required For Automatic Ids.',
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

const profilePrefix = z.string().trim()
const registerPrefix = z.string().trim()

/**
 * Form rules of the settings form: a preview of the API validator that shows the same texts. With automatic ids every prefix is required and has a maximum length; with
 * manual ids the prefixes are ignored. The server stays authoritative.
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
    isMemberRegistrationEnabled: z.boolean(),
  })
  .superRefine((values, ctx) => {
    if (values.codeFormat !== 'automatic') return
    for (const field of ['familyCodePrefix', 'memberCodePrefix', 'staffCodePrefix'] as const) {
      if (values[field] === '') ctx.addIssue({ code: 'custom', path: [field], message: GENERAL_SETTING_MESSAGES.profilePrefixRequired })
      else if (values[field].length > GENERAL_SETTING_FIELD_LIMITS.profilePrefix) ctx.addIssue({ code: 'custom', path: [field], message: GENERAL_SETTING_MESSAGES.profilePrefixTooLong })
    }
    for (const field of ['baptismCodePrefix', 'eucharistCodePrefix', 'confirmationCodePrefix', 'matrimonyCodePrefix', 'anointingCodePrefix', 'bereavementCodePrefix'] as const) {
      if (values[field] === '') ctx.addIssue({ code: 'custom', path: [field], message: GENERAL_SETTING_MESSAGES.registerPrefixRequired })
      else if (values[field].length > GENERAL_SETTING_FIELD_LIMITS.registerPrefix) ctx.addIssue({ code: 'custom', path: [field], message: GENERAL_SETTING_MESSAGES.registerPrefixTooLong })
    }
  })
