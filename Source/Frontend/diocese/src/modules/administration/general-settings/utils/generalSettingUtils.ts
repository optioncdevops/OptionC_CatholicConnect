import type { CodeFormat, DioceseSetting, DioceseSettingFormValues, DioceseSettingInput } from '../types/GeneralSetting.types'

/** The route of the General Settings page (rule F-22): one page, the diocese is the signed-in user's own (menu "General Settings", feature 35). */
export const GENERAL_SETTING_PATHS = Object.freeze({ settings: '/settings' } as const)

/** The two id formats of the Prefix Settings radio (the legacy "Automated Format" / "Enter Manually"). */
export const CODE_FORMAT_OPTIONS: readonly { value: CodeFormat; label: string }[] = [
  { value: 'automatic', label: 'Automated Format' },
  { value: 'manual', label: 'Enter Manually' },
]

/** The id format a radio value stands for, or `undefined` for any other text. */
export const toCodeFormat = (value: string): CodeFormat | undefined => CODE_FORMAT_OPTIONS.find((option) => option.value === value)?.value

/** The question of the id format switch: what changes once the new format is saved (the ids that exist are kept). */
export const codeFormatChangeMessage = (format: CodeFormat | null): string =>
  format === 'automatic'
    ? 'Once saved, new deanery, parish, cluster and staff ids are made from the prefixes. Ids that already exist do not change.'
    : 'Once saved, new deanery, parish, cluster and staff ids are typed by hand and the prefixes are cleared. Ids that already exist do not change.'

/** The four prefix fields in the order of the form. */
export const PREFIX_FIELDS = ['vicariatePrefix', 'parishPrefix', 'missionParishPrefix', 'staffPrefix'] as const

/** A new form: typed ids (the default of a diocese without saved settings), nothing typed. */
export const emptyDioceseSetting = (): DioceseSettingFormValues => ({
  codeFormat: 'manual',
  vicariatePrefix: '',
  parishPrefix: '',
  missionParishPrefix: '',
  staffPrefix: '',
  googleCalendarId: '',
  googleCalendarUrl: '',
})

/** Fills the form from the API settings (a missing prefix or Google Calendar value is an empty field). */
export const toFormValues = (setting: DioceseSetting): DioceseSettingFormValues => ({
  codeFormat: setting.isAutoCode ? 'automatic' : 'manual',
  vicariatePrefix: setting.vicariatePrefix ?? '',
  parishPrefix: setting.parishPrefix ?? '',
  missionParishPrefix: setting.missionParishPrefix ?? '',
  staffPrefix: setting.staffPrefix ?? '',
  googleCalendarId: setting.googleCalendarId ?? '',
  googleCalendarUrl: setting.googleCalendarUrl ?? '',
})

/** The body of a save: the switch, the trimmed prefixes for automatic ids only (typed ids send none), and the trimmed Google Calendar fields when filled. */
export const toInput = (values: DioceseSettingFormValues): DioceseSettingInput => {
  const automatic = values.codeFormat === 'automatic'
  const input: DioceseSettingInput = { isAutoCode: automatic }
  if (automatic) for (const field of PREFIX_FIELDS) input[field] = values[field].trim()
  if (values.googleCalendarId.trim() !== '') input.googleCalendarId = values.googleCalendarId.trim()
  if (values.googleCalendarUrl.trim() !== '') input.googleCalendarUrl = values.googleCalendarUrl.trim()
  return input
}
