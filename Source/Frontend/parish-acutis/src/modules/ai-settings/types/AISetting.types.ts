/** The value types the AI Settings API describes a setting with (`AISettingTypes` of the API). */
export type AISettingType = 'Int' | 'Decimal' | 'Bool' | 'Text'

/**
 * One setting of the AI Settings page (`AISetting/GetAISettingList`): the catalog description, the current effective value (stored value, else appsettings, else default), the default, and whether
 * a value is stored in the database. `min` and `max` are the range of a number and the length of a text; a flag has neither. Every value travels as text.
 */
export interface AISetting {
  code: string
  group: string
  label: string
  description: string
  type: AISettingType
  min: number | null
  max: number | null
  value: string
  defaultValue: string
  isOverridden: boolean
  appliesLive: boolean
}

/** One value to save: the setting code and the new value as text. */
export interface AISettingValueInput {
  code: string
  value: string
}

/** The body of `AISetting/UpdateAISettings`: only the settings that changed. */
export interface AISettingUpdateInput {
  settings: AISettingValueInput[]
}

/** What a field of the form holds: a number for a number field, a flag for a switch, text for a text field; `undefined` is an emptied number field. */
export type AISettingFormValue = string | number | boolean | undefined

/** The form values, keyed by the setting code. */
export type AISettingFormValues = Record<string, AISettingFormValue>

/** The settings of one group, in the order the API sent them (the page draws one card per group). */
export interface AISettingGroup {
  name: string
  settings: AISetting[]
}
