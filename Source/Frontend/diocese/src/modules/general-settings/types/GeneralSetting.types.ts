/**
 * The settings of the signed-in user's diocese (`DioceseSetting/GetSetting`, `setting`): the id format switch, the four prefixes (null when none is stored),
 * the Google Calendar fields (kept and shown, the integration is deferred) and whether a logo and a digital signature exist. A diocese without saved
 * settings types its ids by hand and has no prefix.
 */
export interface DioceseSetting {
  dioceseId: number
  dioceseCode: string | null
  dioceseName: string
  isAutoCode: boolean
  vicariatePrefix: string | null
  parishPrefix: string | null
  missionParishPrefix: string | null
  staffPrefix: string | null
  googleCalendarId: string | null
  googleCalendarUrl: string | null
  hasLogo: boolean
  hasSignature: boolean
}

/** One banner image of the diocese (`DioceseSetting/GetSetting`, `banners`): the id the image is fetched and deleted by, the uploaded name and the position. */
export interface BannerImage {
  id: number
  originalFileName: string
  sortOrder: number
}

/** The answer of `DioceseSetting/GetSetting`: the settings and the banners in one call. */
export interface DioceseSettingDetail {
  setting: DioceseSetting
  banners: BannerImage[]
}

/** The body of `DioceseSetting/SaveSetting`: the switch, the prefixes (sent only for automatic ids) and the Google Calendar fields. The API knows the diocese. */
export interface DioceseSettingInput {
  isAutoCode: boolean
  vicariatePrefix?: string
  parishPrefix?: string
  missionParishPrefix?: string
  staffPrefix?: string
  googleCalendarId?: string
  googleCalendarUrl?: string
}

/** The id format of the form: the radio value. */
export type CodeFormat = 'automatic' | 'manual'

/** The values of the settings form: the radio as text, every prefix and Google Calendar field as text (empty when none). */
export interface DioceseSettingFormValues {
  codeFormat: CodeFormat
  vicariatePrefix: string
  parishPrefix: string
  missionParishPrefix: string
  staffPrefix: string
  googleCalendarId: string
  googleCalendarUrl: string
}

/** The time zone of the diocese (`DioceseSetting/GetTimeZone`): an IANA id of one of the seven USA zones, or null when none is configured yet. */
export interface DioceseTimeZone {
  timeZoneId: string | null
}

/** What the time zone save sends (`DioceseTimeZoneDTO`). */
export interface DioceseTimeZoneInput {
  timeZoneId: string
}