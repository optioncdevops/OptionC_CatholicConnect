import { z } from 'zod'
import type { AISetting } from '../types/AISetting.types'

/*
 * Form rules of the AI Settings screen: a preview of the API validators (`AISettingUpdateDTOValidator`, `AISettingValueDTOValidator`) built from the metadata the API sends with each setting (type, lowest
 * and highest value), so a refused value reads the same before and after the call. The server stays authoritative: it checks the same catalog again and refuses an unknown code.
 */

/** The characters a text setting may hold: letters, digits, dots, dashes and underscores (the API refuses anything else; the value goes into an HTTP header). */
const TEXT_PATTERN = /^[A-Za-z0-9._-]+$/

/** The texts of the form rules: Title Case sentences that name the setting (the same meaning as the API messages). */
export const AI_SETTING_MESSAGES = Object.freeze({
  wholeNumber: (label: string) => `${label} Must Be A Whole Number.`,
  decimalNumber: (label: string) => `${label} Must Be A Number, For Example 0.85.`,
  flag: (label: string) => `${label} Must Be On Or Off.`,
  range: (label: string, min: number, max: number) => `${label} Must Be Between ${String(min)} And ${String(max)}.`,
  textLength: (label: string, min: number, max: number) => `${label} Must Be Between ${String(min)} And ${String(max)} Characters.`,
  textCharacters: (label: string) => `${label} May Hold Letters, Digits, Dots, Dashes And Underscores Only.`,
} as const)

/** The message for a value of one setting, or `undefined` when the value is acceptable; the rule follows the type and the limits the API sent. */
export const aiSettingProblem = (setting: AISetting, value: unknown): string | undefined => {
  const min = setting.min ?? 0
  const max = setting.max ?? 0
  if (setting.type === 'Bool') return typeof value === 'boolean' ? undefined : AI_SETTING_MESSAGES.flag(setting.label)
  if (setting.type === 'Text') {
    const text = typeof value === 'string' ? value.trim() : ''
    if (text.length < min || text.length > max) return AI_SETTING_MESSAGES.textLength(setting.label, min, max)
    return TEXT_PATTERN.test(text) ? undefined : AI_SETTING_MESSAGES.textCharacters(setting.label)
  }
  if (typeof value !== 'number' || !Number.isFinite(value)) return setting.type === 'Int' ? AI_SETTING_MESSAGES.wholeNumber(setting.label) : AI_SETTING_MESSAGES.decimalNumber(setting.label)
  if (setting.type === 'Int' && !Number.isInteger(value)) return AI_SETTING_MESSAGES.wholeNumber(setting.label)
  return value < min || value > max ? AI_SETTING_MESSAGES.range(setting.label, min, max) : undefined
}

/** The schema of the settings form: every setting is held to the rule of its own type and limits (a mirror of the API catalog). */
export const aiSettingSchema = (settings: readonly AISetting[]) =>
  z.record(z.string(), z.union([z.string(), z.number(), z.boolean()]).optional()).superRefine((values, ctx) => {
    for (const setting of settings) {
      const message = aiSettingProblem(setting, values[setting.code])
      if (message !== undefined) ctx.addIssue({ code: 'custom', path: [setting.code], message })
    }
  })
