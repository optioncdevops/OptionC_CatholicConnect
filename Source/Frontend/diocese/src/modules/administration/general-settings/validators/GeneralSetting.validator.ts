import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes the API validator allows (`DioceseSettingLimits`): an id prefix 15, the Google Calendar id 255 and url 500. */
export const GENERAL_SETTING_FIELD_LIMITS = Object.freeze({ prefix: 15, googleCalendarId: 255, googleCalendarUrl: 500 } as const)

/**
 * The banner rules of the API (`DioceseBannerDTOValidator`): PNG or JPEG, at most 2 MB; a diocese keeps at most 10. The recommended size is a hint only (a banner is
 * shown at 3:1), nothing checks it.
 */
export const BANNER_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['png', 'jpg', 'jpeg'], maxCount: 10, recommendedWidth: 1800, recommendedHeight: 600 } as const)

/** The logo and digital signature rules of the API (`DioceseLogoDTOValidator`, `DioceseSignatureDTOValidator`): PNG or JPEG, at most 1 MB. */
export const LOGO_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The characters an id prefix may hold: letters, digits and hyphens (the API checks the same). */
const PREFIX_PATTERN = /^[A-Za-z0-9-]+$/

/** A Google Calendar id: an e-mail-like address or one word, with no space (the API checks the same). */
const GOOGLE_CALENDAR_ID_PATTERN = /^\S+$/

/** An absolute https address (the API checks the same with `Uri`). */
const HTTPS_ADDRESS = /^https:\/\/[^\s/$.?#].[^\s]*$/i

/** The texts of the form rules (the same as the API validator, `AdministrationMessages` and `DioceseMessages`). */
export const GENERAL_SETTING_MESSAGES = Object.freeze({
  prefixRequired: Object.freeze({
    vicariatePrefix: 'Deanery Id Prefix Is Required.',
    parishPrefix: 'Parish Id Prefix Is Required.',
    missionParishPrefix: 'Cluster Id Prefix Is Required.',
    staffPrefix: 'Staff Id Prefix Is Required.',
  } as const),
  prefixInvalid: Object.freeze({
    vicariatePrefix: 'Deanery Id Prefix May Contain Only Letters, Digits And Hyphens.',
    parishPrefix: 'Parish Id Prefix May Contain Only Letters, Digits And Hyphens.',
    missionParishPrefix: 'Cluster Id Prefix May Contain Only Letters, Digits And Hyphens.',
    staffPrefix: 'Staff Id Prefix May Contain Only Letters, Digits And Hyphens.',
  } as const),
  prefixTooLong: 'An Id Prefix Must Be 15 Characters Or Fewer.',
  googleCalendarIdInvalid: 'Google Calendar Id Must Not Contain Spaces.',
  googleCalendarUrlInvalid: 'Google Calendar Url Must Be A Valid Https Url.',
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

/**
 * The problem with the banners chosen for upload when there are more than the free places (the most a diocese keeps less the stored ones), or `undefined` when
 * they fit. The API refuses a banner over the limit too; this stops the extra files before any upload starts.
 */
export const validateBannerCount = (chosen: number, stored: number): string | undefined => {
  const room = Math.max(BANNER_FILE_LIMITS.maxCount - stored, 0)
  if (chosen <= room) return undefined
  return room === 0
    ? `The Diocese Already Has ${String(BANNER_FILE_LIMITS.maxCount)} Banner Images. Delete One Before Adding Another.`
    : `Only ${String(room)} More Banner Image${room === 1 ? '' : 's'} Can Be Added. Remove The Extra Files.`
}

const prefix = z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.prefix, GENERAL_SETTING_MESSAGES.prefixTooLong)

/**
 * Form rules of the settings form: a preview of the API validator that shows the same texts. With automatic ids every prefix is required, holds only letters,
 * digits and hyphens and is bounded; with typed ids the prefixes are ignored. The Google Calendar fields are optional and bounded; a filled id has no space and a
 * filled url is an https address. The server stays authoritative.
 */
export const dioceseSettingSchema = z
  .object({
    codeFormat: z.enum(['automatic', 'manual']),
    vicariatePrefix: prefix,
    parishPrefix: prefix,
    missionParishPrefix: prefix,
    staffPrefix: prefix,
    googleCalendarId: z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.googleCalendarId, GENERAL_SETTING_MESSAGES.googleCalendarIdTooLong)
      .refine((value) => value === '' || GOOGLE_CALENDAR_ID_PATTERN.test(value), GENERAL_SETTING_MESSAGES.googleCalendarIdInvalid),
    googleCalendarUrl: z.string().trim().max(GENERAL_SETTING_FIELD_LIMITS.googleCalendarUrl, GENERAL_SETTING_MESSAGES.googleCalendarUrlTooLong)
      .refine((value) => value === '' || HTTPS_ADDRESS.test(value), GENERAL_SETTING_MESSAGES.googleCalendarUrlInvalid),
  })
  .superRefine((values, ctx) => {
    if (values.codeFormat !== 'automatic') return
    for (const field of ['vicariatePrefix', 'parishPrefix', 'missionParishPrefix', 'staffPrefix'] as const) {
      if (values[field] === '') ctx.addIssue({ code: 'custom', path: [field], message: GENERAL_SETTING_MESSAGES.prefixRequired[field] })
      else if (!PREFIX_PATTERN.test(values[field])) ctx.addIssue({ code: 'custom', path: [field], message: GENERAL_SETTING_MESSAGES.prefixInvalid[field] })
    }
  })
