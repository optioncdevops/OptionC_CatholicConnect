import { flagToBoolean, toNumberOrUndefined, valueToText } from '@app/utilities/valueConvert'
import type { AISetting, AISettingFormValue, AISettingFormValues, AISettingGroup, AISettingValueInput } from '../types/AISetting.types'

/** The route of the AI Settings screen (menu "AI Settings", feature 27 of the AI Integration group). */
export const AI_SETTING_PATHS = Object.freeze({
  list: '/ai-settings',
} as const)

/** The settings drawn as one group each, in the order the API sent them (the API keeps a group together). */
export const groupAISettings = (settings: readonly AISetting[]): AISettingGroup[] => {
  const groups: AISettingGroup[] = []
  for (const setting of settings) {
    const last = groups[groups.length - 1]
    if (last?.name === setting.group) last.settings.push(setting)
    else groups.push({ name: setting.group, settings: [setting] })
  }
  return groups
}

/** What a field holds for the value text of a setting: a number for a number field, a flag for a switch, the text itself for a text field. */
export const toFormValue = (setting: AISetting): AISettingFormValue => {
  if (setting.type === 'Bool') return flagToBoolean(setting.value)
  if (setting.type === 'Text') return setting.value
  return toNumberOrUndefined(setting.value)
}

/** The form values of every setting, keyed by the setting code. */
export const toFormValues = (settings: readonly AISetting[]): AISettingFormValues =>
  Object.fromEntries(settings.map((setting) => [setting.code, toFormValue(setting)]))

/** The value text the API takes for what a field holds: a flag as `true` or `false`, a number as written, a text trimmed. */
export const toValueText = (value: AISettingFormValue): string => {
  if (typeof value === 'boolean') return value ? 'true' : 'false'
  if (typeof value === 'string') return value.trim()
  return valueToText(value)
}

/** The values that differ from what the page loaded: the only ones that are sent on a save. */
export const changedAISettings = (settings: readonly AISetting[], values: AISettingFormValues): AISettingValueInput[] =>
  settings
    .map((setting) => ({ code: setting.code, value: toValueText(values[setting.code]), current: setting.value }))
    .filter((item) => item.value !== item.current)
    .map(({ code, value }) => ({ code, value }))

/** The default of a setting as the page shows it: a flag as On or Off, anything else as the API sent it. */
export const defaultText = (setting: AISetting): string => {
  if (setting.type !== 'Bool') return setting.defaultValue
  return flagToBoolean(setting.defaultValue) ? 'On' : 'Off'
}
