import { z } from 'zod'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { AIKeySettableStatus, AIKeyStatus } from '../types/AIKey.types'

/*
 * Rules of the AI Keys screen: a preview of the API validator (`AIKeyStatusDTOValidator`), of the list filters (`AIKeyQueryDTOValidator`), of the add platform key form (`AIPlatformKeyDTOValidator`), of the Edit Key form (`AIKeyUpdateDTOValidator`) and of the
 * token limit and models of a key (`AIKeyLimitModelDTOValidator`, also used by the edit `AIKeyUpdateDTOValidator`). The server stays authoritative: it also
 * checks that the key exists, that the provider is active and that the label is new for the provider.
 */

/** The status values the API accepts for a status change (1 active, 3 disabled). */
export const AI_KEY_ACTIVE_STATUS: AIKeySettableStatus = 1
export const AI_KEY_DISABLED_STATUS: AIKeySettableStatus = 3

/** The source value of a platform key (the `source` of a key row). */
export const AI_KEY_PLATFORM_SOURCE = 1

/** True when a key in the `current` status may be moved to `next`: it must differ from the current status (a key the provider refused, status 2, may be re-activated or disabled). */
export const canSetKeyStatus = (current: AIKeyStatus, next: AIKeySettableStatus): boolean => current !== next

/** The limits of `AIPlatformKeyLimits` (the API) and of the columns of `AIAssistant.ApiCredential`. */
export const AI_KEY_FIELD_LIMITS = Object.freeze({
  label: 100,
  apiKeyMin: 8,
  apiKey: 512,
  /** The largest token limit of one key (`AIKeyLimits.TokenLimitMax`) and how many digits it has. */
  tokenLimitMax: 1_000_000_000_000,
  tokenLimitDigits: 13,
  /** The most models one key may name, the chosen existing ones and the new ones together (`AIKeyLimits.MaxModelsPerKey`). */
  maxModels: 50,
  /** The most new model codes one key save may carry (`AIKeyLimits.MaxNewModelCodes`). */
  maxNewModels: 20,
  /** The longest model code of a new model (`AIProviderLimits.ModelCodeMaxLength`). */
  modelCode: 100,
} as const)

/** How the token limit of a key counts (`AIKeyLimits.PeriodTotal`, `PeriodMonthly`), and the same values as text for the Limit Period select. */
export const AI_KEY_LIMIT_PERIOD = Object.freeze({ total: 1, monthly: 2 } as const)
export const AI_KEY_LIMIT_PERIOD_TEXT = Object.freeze({ total: '1', monthly: '2' } as const)

/** The texts of the add platform key form rules: Title Case sentences that name the field (the same meaning as the API validator; the key is never repeated in a message). */
export const AI_KEY_MESSAGES = Object.freeze({
  providerRequired: 'Provider Is Required.',
  labelRequired: 'Label Is Required.',
  labelTooLong: 'Label Is Too Long.',
  apiKeyRequired: 'API Key Is Required.',
  apiKeyTooShort: 'API Key Is Too Short.',
  apiKeyTooLong: 'API Key Is Too Long.',
  apiKeyInvalidCharacters: 'API Key Must Not Contain Spaces, Line Breaks Or Control Characters.',
  tokenLimitInvalid: 'Token Limit Must Be A Whole Number From 0 To 1,000,000,000,000.',
  limitPeriodInvalid: 'Select Total Or Monthly.',
  modelsTooMany: 'Choose At Most 50 Models For One Key.',
  newModelCodeTooLong: 'Model Code Is Too Long.',
  newModelCodeInvalid: 'Model Code May Hold Letters, Digits And . _ - : / Only.',
  newModelCodesTooMany: 'Add At Most 20 New Models.',
} as const)

/** The letters, digits and `. _ : / -` a model code may hold, starting with a letter or a digit (the same pattern as the model code of the AI Providers screen and the API, `AIProviderLimits.ModelCodePattern`). */
const MODEL_CODE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9._:/-]*$/

/** The message for a typed model code that may not be added as a new model (too long, or not letters, digits and `. _ : / -` starting with a letter or a digit), or nothing when it is acceptable. The text is trimmed first. */
export const aiKeyModelCodeError = (text: string): string | undefined => {
  const code = text.trim()
  if (code.length > AI_KEY_FIELD_LIMITS.modelCode) return AI_KEY_MESSAGES.newModelCodeTooLong
  if (code !== '' && !MODEL_CODE_PATTERN.test(code)) return AI_KEY_MESSAGES.newModelCodeInvalid
  return undefined
}

/** A whole number without sign, decimals or spaces. */
const WHOLE_NUMBER_PATTERN = /^\d+$/

/** A white space or control character (the API refuses a key with one inside; the ends are trimmed first). */
const API_KEY_BAD_CHARACTER = /[\s\p{Cc}]/u

/** The fields every key dialog carries for the limit and models, as the form keeps them (text and a list of text ids). */
const keyLimitShape = {
  tokenLimit: z.string(),
  limitPeriod: z.string(),
  modelIds: z.array(z.string()),
  newModelCodes: z.array(z.string()),
}

/** The token limit and models rules of a key (the same as `AIKeyLimitModelDTOValidator`): an optional whole-number limit from 0 to 1,000,000,000,000 (empty or 0 means no limit), a period of Total or Monthly, at most 50 models (the chosen and the new ones together) and at most 20 new model codes, each valid. */
const checkKeyLimitFields = (v: { tokenLimit: string; limitPeriod: string; modelIds: string[]; newModelCodes: string[] }, ctx: z.RefinementCtx) => {
  const limit = v.tokenLimit.trim()
  if (limit !== '') {
    const count = WHOLE_NUMBER_PATTERN.test(limit) ? toNumberOrUndefined(limit) : undefined
    if (count === undefined || count > AI_KEY_FIELD_LIMITS.tokenLimitMax) ctx.addIssue({ code: 'custom', path: ['tokenLimit'], message: AI_KEY_MESSAGES.tokenLimitInvalid })
  }
  if (v.limitPeriod !== AI_KEY_LIMIT_PERIOD_TEXT.total && v.limitPeriod !== AI_KEY_LIMIT_PERIOD_TEXT.monthly) ctx.addIssue({ code: 'custom', path: ['limitPeriod'], message: AI_KEY_MESSAGES.limitPeriodInvalid })
  if (v.modelIds.length + v.newModelCodes.length > AI_KEY_FIELD_LIMITS.maxModels) ctx.addIssue({ code: 'custom', path: ['modelIds'], message: AI_KEY_MESSAGES.modelsTooMany })
  if (v.newModelCodes.length > AI_KEY_FIELD_LIMITS.maxNewModels) ctx.addIssue({ code: 'custom', path: ['newModelCodes'], message: AI_KEY_MESSAGES.newModelCodesTooMany })
  const codeError = v.newModelCodes.map(aiKeyModelCodeError).find((message) => message !== undefined)
  if (codeError) ctx.addIssue({ code: 'custom', path: ['newModelCodes'], message: codeError })
}

/** The message for a typed API key that the server would refuse (too short, too long, or with a space, a line break or a control character), or nothing when it is acceptable. The text is trimmed first and must not be empty. */
const apiKeyError = (text: string): string | undefined => {
  const key = text.trim()
  if (key.length < AI_KEY_FIELD_LIMITS.apiKeyMin) return AI_KEY_MESSAGES.apiKeyTooShort
  if (key.length > AI_KEY_FIELD_LIMITS.apiKey) return AI_KEY_MESSAGES.apiKeyTooLong
  if (API_KEY_BAD_CHARACTER.test(key)) return AI_KEY_MESSAGES.apiKeyInvalidCharacters
  return undefined
}

/** The schema of the add platform key form: the provider, the label and the key are all required; the token limit and models are optional (`checkKeyLimitFields`). */
export const aiPlatformKeySchema = z
  .object({
    providerId: z.string().min(1, AI_KEY_MESSAGES.providerRequired),
    label: z.string().trim().min(1, AI_KEY_MESSAGES.labelRequired).max(AI_KEY_FIELD_LIMITS.label, AI_KEY_MESSAGES.labelTooLong),
    apiKey: z
      .string()
      .trim()
      .min(1, AI_KEY_MESSAGES.apiKeyRequired)
      .refine((value) => value.length >= AI_KEY_FIELD_LIMITS.apiKeyMin, AI_KEY_MESSAGES.apiKeyTooShort)
      .refine((value) => value.length <= AI_KEY_FIELD_LIMITS.apiKey, AI_KEY_MESSAGES.apiKeyTooLong)
      .refine((value) => !API_KEY_BAD_CHARACTER.test(value), AI_KEY_MESSAGES.apiKeyInvalidCharacters),
    ...keyLimitShape,
  })
  .superRefine((v, ctx) => { checkKeyLimitFields(v, ctx) })

/**
 * The schema of the Edit Key dialog (the same rules as `AIKeyUpdateDTOValidator` and the service for a platform key): the provider is read-only and not checked; the label is required (at most 100 characters); the API key
 * is optional (empty keeps the stored key) and, when typed, follows the add rules (8 to 512 characters, no spaces, line breaks or control characters); the token limit and models are checked as in the add dialog.
 */
export const aiKeyEditSchema = z
  .object({
    providerId: z.string(),
    label: z.string().trim().min(1, AI_KEY_MESSAGES.labelRequired).max(AI_KEY_FIELD_LIMITS.label, AI_KEY_MESSAGES.labelTooLong),
    apiKey: z.string(),
    ...keyLimitShape,
  })
  .superRefine((v, ctx) => {
    const keyProblem = v.apiKey.trim() === '' ? undefined : apiKeyError(v.apiKey)
    if (keyProblem) ctx.addIssue({ code: 'custom', path: ['apiKey'], message: keyProblem })
    checkKeyLimitFields(v, ctx)
  })
