import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes the API validator allows (`DioceseSettingLimits`): an id prefix 15, the Google Calendar id 255 and url 500. */
export const GENERAL_SETTING_FIELD_LIMITS = Object.freeze({ prefix: 15, googleCalendarId: 255, googleCalendarUrl: 500 } as const)

/** The banner rules of the API (`DioceseBannerDTOValidator`): PNG or JPEG, at most 2 MB; a diocese keeps at most 10. */
export const BANNER_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['png', 'jpg', 'jpeg'], maxCount: 10 } as const)

/** The logo and digital signature rules of the API (`DioceseLogoDTOValidator`, `DioceseSignatureDTOValidator`): PNG or JPEG, at most 1 MB. */
export const LOGO_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules (the same as the API validator, `DioceseMessages`). */
export const GENERAL_SETTING_MESSAGES = Object.freeze({
  prefixRequired: 'Every Id Prefix Is Required For Automatic Ids.',
  prefixTooLong: 'An Id Prefix Must Be 15 Characters Or Fewer.',
  googleCalendarIdTooLong: 'The Google Calendar Id Must Be 255 Characters Or Fewer.',
  googleCalendarUrlTooLong: 'The Google Calendar Url Must Be 500 Characters Or Fewer.',
  imageType: 'An Image Must Be A PNG Or JPEG Image.',
  bannerSize: 'A Banner Image Must Be 2 MB Or Smaller.',
  logoSize: 'A Logo Or Signature Image Must Be 1 MB Or Smaller.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a banner file (wrong type, or larger than the limit), or `undefined` when it is acceptable. The upload control and the page use the same limits. */
export const validateBanner = (file: File): string | undefined => {
  const allowed: readonly string[] = BANNER_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return GENERAL_SETTING_MESSAGES.imageType
  if (file.size > megabytesToBytes(BANNER_FILE_LIMITS.maxSizeMb)) return GENERAL_SETTING_MESSAGES.bannerSize
  return undefined
}

/** The problem with a logo or signature file (wrong type, or larger than the limit), or `undefined` when it is acceptable. */
export const validateLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = LOGO_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return GENERAL_SETTING_MESSAGES.imageType
  if (file.size > megabytesToBytes(LOGO_FILE_LIMITS.maxSizeMb)) return GENERAL_SETTING_MESSAGES.logoSize
  return undefined
}

const prefix = z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.prefix, GENERAL_SETTING_MESSAGES.prefixTooLong)

/**
 * Form rules of the settings form: a preview of the API validator that shows the same texts. With automatic ids every prefix is required and bounded; with
 * typed ids the prefixes are ignored. The Google Calendar fields are optional and bounded. The server stays authoritative.
 */
export const dioceseSettingSchema = z
  .object({
    codeFormat: z.enum(['automatic', 'manual']),
    vicariatePrefix: prefix,
    parishPrefix: prefix,
    missionParishPrefix: prefix,
    staffPrefix: prefix,
    googleCalendarId: z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.googleCalendarId, GENERAL_SETTING_MESSAGES.googleCalendarIdTooLong),
    googleCalendarUrl: z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.googleCalendarUrl, GENERAL_SETTING_MESSAGES.googleCalendarUrlTooLong),
  })
  .superRefine((values, ctx) => {
    if (values.codeFormat !== 'automatic') return
    for (const field of ['vicariatePrefix', 'parishPrefix', 'missionParishPrefix', 'staffPrefix'] as const) {
      if (values[field] === '') ctx.addIssue({ code: 'custom', path: [field], message: GENERAL_SETTING_MESSAGES.prefixRequired })
    }
  })
