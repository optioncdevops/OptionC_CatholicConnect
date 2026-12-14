import { z } from 'zod'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { AICustomerPendingKey } from '../types/AICustomer.types'

/*
 * Form rules of the add and edit AI customer screens: a preview of the API validators (`AICustomerDTOValidator`, `AICustomerUpdateDTOValidator`,
 * `AICustomerBaseDTOValidator`, `AICustomerUserSetDTOValidator`, `AICustomerApiKeyDTOValidator`, `AIAccountPlatformKeyDTOValidator`) that shows the same rules, so a refused form
 * reads the same before and after the call. The server stays authoritative: it also checks that the diocese or parish exists and has no AI customer yet, that the platform key is a
 * platform key and is active, and that every user is in the scope of the customer.
 */

/** The limits of `AICustomerLimits` (the API) and of `AIAssistant.TenantAiAccount` / `TenantConsent`; the key limits are `AICustomerApiKeyLimits` of the key endpoint. */
export const AI_CUSTOMER_FIELD_LIMITS = Object.freeze({
  assistantName: 100,
  greeting: 500,
  tone: 50,
  supportText: 500,
  dataPolicyVersion: 50,
  acceptedByName: 200,
  consentReference: 200,
  keyLabel: 100,
  apiKeyMin: 8,
  apiKey: 500,
  /** The most models one customer may be given (`AICustomerLimits.MaxModelsPerCustomer`). */
  maxModels: 50,
  /** The largest token limit of one key (`AIKeyLimits.TokenLimitMax`) and how many digits it has. */
  tokenLimitMax: 1_000_000_000_000,
  tokenLimitDigits: 13,
  /** The most models one key may name, the chosen existing ones and the new ones together (`AIKeyLimits.MaxModelsPerKey`). */
  keyMaxModels: 50,
  /** The most new model codes one key save may carry (`AIKeyLimits.MaxNewModelCodes`). */
  maxNewModels: 20,
  /** The longest model code of a new model (`AIProviderLimits.ModelCodeMaxLength`). */
  modelCode: 100,
} as const)

/** The most users one replace of the allowed set may carry (`AICustomerLimits.MaxUsersPerRequest`). */
export const AI_CUSTOMER_USER_LIMITS = Object.freeze({ maxUsersPerRequest: 5000 } as const)

/** The kinds of customer the API accepts (1 diocese, 2 parish). */
const TENANT_TYPE_VALUES: readonly string[] = ['1', '2']

/** The languages the API accepts (`AIAssistantLanguage`). */
const LANGUAGE_VALUES: readonly string[] = ['en', 'es', 'auto']

/** Where a key comes from, as the API stores it (the `source` of a key row). */
export const AI_CUSTOMER_KEY_SOURCE = Object.freeze({ platform: 1, own: 2 } as const)

/** The values of the Key Type choice (the source as text). */
export const AI_CUSTOMER_KEY_TYPE = Object.freeze({ platform: '1', own: '2' } as const)

/** The statuses of a key (`AIKeyStatus` of the API): the one a person sets is 1 or 3. */
export const AI_CUSTOMER_KEY_STATUS = Object.freeze({ active: 1, invalid: 2, disabled: 3 } as const)

/** True when an own key in the `current` status may be moved to `next` (the status must differ; a key the provider refused may be enabled or disabled). */
export const canSetKeyStatus = (current: number, next: number): boolean => current !== next

/** How the token limit of a key counts (`AIKeyLimits.PeriodTotal`, `PeriodMonthly`), and the same values as text for the Limit Period select. */
export const AI_CUSTOMER_KEY_LIMIT_PERIOD = Object.freeze({ total: 1, monthly: 2 } as const)
export const AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT = Object.freeze({ total: '1', monthly: '2' } as const)

/** The kind value of a parish customer. */
export const AI_CUSTOMER_PARISH_TENANT_TYPE = '2'

/** The texts of the form rules: Title Case sentences that name the field (the same meaning as the API validator). */
export const AI_CUSTOMER_MESSAGES = Object.freeze({
  tenantTypeRequired: 'Customer Type Is Required.',
  dioceseRequired: 'Diocese Is Required.',
  parishRequired: 'Parish Is Required.',
  languageInvalid: 'Select English, Spanish Or Automatic.',
  keyTypeInvalid: 'Key Type Is Required.',
  assistantNameTooLong: 'Assistant Name Is Too Long.',
  greetingTooLong: 'Greeting Is Too Long.',
  toneTooLong: 'Tone Is Too Long.',
  supportTextTooLong: 'Support Text Is Too Long.',
  providerRequired: 'Provider Is Required.',
  keyLabelTooLong: 'Label Is Too Long.',
  platformKeyRequired: 'Platform Key Is Required.',
  apiKeyRequired: 'API Key Is Required.',
  apiKeyTooShort: 'API Key Is Too Short.',
  apiKeyTooLong: 'API Key Is Too Long.',
  apiKeyInvalidCharacters: 'API Key Must Not Contain Spaces, Line Breaks Or Control Characters.',
  consentIncomplete: 'Enter The Policy Version, Who Accepted It And The Date Together, Or Leave All Three Empty.',
  consentTextTooLong: 'A Consent Field Is Too Long.',
  tooManyUsers: 'Too Many Users Were Selected For One Save.',
  tooManyModels: 'Choose At Most 50 Models.',
  tokenLimitInvalid: 'Token Limit Must Be A Whole Number From 0 To 1,000,000,000,000.',
  limitPeriodInvalid: 'Select Total Or Monthly.',
  keyModelsTooMany: 'Choose At Most 50 Models For One Key.',
  newModelCodeTooLong: 'Model Code Is Too Long.',
  newModelCodeInvalid: 'Model Code May Hold Letters, Digits And . _ - : / Only.',
  newModelCodesTooMany: 'Add At Most 20 New Models.',
  defaultModelInvalid: 'Default Model Must Be One Of The Chosen Models.',
} as const)

/** The letters, digits and `. _ : / -` a model code may hold, starting with a letter or a digit (the same pattern as the model code of the AI Providers screen and the API, `AIProviderLimits.ModelCodePattern`). */
const MODEL_CODE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9._:/-]*$/

/** The message for a typed model code that may not be added as a new model (too long, or not letters, digits and `. _ : / -` starting with a letter or a digit), or nothing when it is acceptable. The text is trimmed first. */
export const aiCustomerModelCodeError = (text: string): string | undefined => {
  const code = text.trim()
  if (code.length > AI_CUSTOMER_FIELD_LIMITS.modelCode) return AI_CUSTOMER_MESSAGES.newModelCodeTooLong
  if (code !== '' && !MODEL_CODE_PATTERN.test(code)) return AI_CUSTOMER_MESSAGES.newModelCodeInvalid
  return undefined
}

/** A whole number without sign, decimals or spaces. */
const WHOLE_NUMBER_PATTERN = /^\d+$/

/** A white space or control character (the API refuses a key with one inside; the ends are trimmed first). */
const API_KEY_BAD_CHARACTER = /[\s\p{Cc}]/u

const optionalText = (max: number, tooLong: string) => z.string().trim().max(max, tooLong)

/**
 * The schema of the form (an add asks for the diocese or parish; an edit keeps them). The keys are not part of it: each key is checked by the Add Key dialog (`aiCustomerKeySchema`) before it is
 * saved or kept as a pending row. The three consent fields are all set or all empty (the API refuses a part). At most 50 models may be chosen and the default model must be one of them (none
 * chosen means every model of the providers of the keys and no default).
 */
export const aiCustomerSchema = (isEdit: boolean) =>
  z
    .object({
      tenantType: z.string().refine((value) => TENANT_TYPE_VALUES.includes(value), AI_CUSTOMER_MESSAGES.tenantTypeRequired),
      dioceseId: z.string(),
      parishId: z.string(),
      isEnabled: z.boolean(),
      assistantName: optionalText(AI_CUSTOMER_FIELD_LIMITS.assistantName, AI_CUSTOMER_MESSAGES.assistantNameTooLong),
      greeting: optionalText(AI_CUSTOMER_FIELD_LIMITS.greeting, AI_CUSTOMER_MESSAGES.greetingTooLong),
      tone: optionalText(AI_CUSTOMER_FIELD_LIMITS.tone, AI_CUSTOMER_MESSAGES.toneTooLong),
      defaultLanguage: z.string().refine((value) => LANGUAGE_VALUES.includes(value), AI_CUSTOMER_MESSAGES.languageInvalid),
      supportContactTextEn: optionalText(AI_CUSTOMER_FIELD_LIMITS.supportText, AI_CUSTOMER_MESSAGES.supportTextTooLong),
      supportContactTextEs: optionalText(AI_CUSTOMER_FIELD_LIMITS.supportText, AI_CUSTOMER_MESSAGES.supportTextTooLong),
      pendingKeys: z.array(z.custom<AICustomerPendingKey>()),
      allowAllUsers: z.boolean(),
      dataPolicyVersion: optionalText(AI_CUSTOMER_FIELD_LIMITS.dataPolicyVersion, AI_CUSTOMER_MESSAGES.consentTextTooLong),
      consentProviderId: z.string(),
      acceptedByName: optionalText(AI_CUSTOMER_FIELD_LIMITS.acceptedByName, AI_CUSTOMER_MESSAGES.consentTextTooLong),
      acceptedOn: z.string(),
      consentReference: optionalText(AI_CUSTOMER_FIELD_LIMITS.consentReference, AI_CUSTOMER_MESSAGES.consentTextTooLong),
      modelIds: z.array(z.string()),
      defaultModelId: z.string(),
    })
    .superRefine((v, ctx) => {
      if (v.modelIds.length > AI_CUSTOMER_FIELD_LIMITS.maxModels) ctx.addIssue({ code: 'custom', path: ['modelIds'], message: AI_CUSTOMER_MESSAGES.tooManyModels })
      if (v.defaultModelId !== '' && !v.modelIds.includes(v.defaultModelId)) ctx.addIssue({ code: 'custom', path: ['defaultModelId'], message: AI_CUSTOMER_MESSAGES.defaultModelInvalid })
      if (!isEdit) {
        if (v.dioceseId === '') ctx.addIssue({ code: 'custom', path: ['dioceseId'], message: AI_CUSTOMER_MESSAGES.dioceseRequired })
        if (v.tenantType === AI_CUSTOMER_PARISH_TENANT_TYPE && v.parishId === '') ctx.addIssue({ code: 'custom', path: ['parishId'], message: AI_CUSTOMER_MESSAGES.parishRequired })
      }
      const consentFilled = [v.dataPolicyVersion, v.acceptedByName, v.acceptedOn].map((value) => value.trim() !== '')
      if (consentFilled.some(Boolean) && !consentFilled.every(Boolean)) {
        const fields = ['dataPolicyVersion', 'acceptedByName', 'acceptedOn'] as const
        fields.forEach((field, index) => {
          if (!consentFilled[index]) ctx.addIssue({ code: 'custom', path: [field], message: AI_CUSTOMER_MESSAGES.consentIncomplete })
        })
      }
    })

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
    if (count === undefined || count > AI_CUSTOMER_FIELD_LIMITS.tokenLimitMax) ctx.addIssue({ code: 'custom', path: ['tokenLimit'], message: AI_CUSTOMER_MESSAGES.tokenLimitInvalid })
  }
  if (v.limitPeriod !== AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT.total && v.limitPeriod !== AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT.monthly) ctx.addIssue({ code: 'custom', path: ['limitPeriod'], message: AI_CUSTOMER_MESSAGES.limitPeriodInvalid })
  if (v.modelIds.length + v.newModelCodes.length > AI_CUSTOMER_FIELD_LIMITS.keyMaxModels) ctx.addIssue({ code: 'custom', path: ['modelIds'], message: AI_CUSTOMER_MESSAGES.keyModelsTooMany })
  if (v.newModelCodes.length > AI_CUSTOMER_FIELD_LIMITS.maxNewModels) ctx.addIssue({ code: 'custom', path: ['newModelCodes'], message: AI_CUSTOMER_MESSAGES.newModelCodesTooMany })
  const codeError = v.newModelCodes.map(aiCustomerModelCodeError).find((message) => message !== undefined)
  if (codeError) ctx.addIssue({ code: 'custom', path: ['newModelCodes'], message: codeError })
}

/**
 * The schema of the Add Key dialog. An own key needs its provider and the key (8 to 500 characters, no spaces, line breaks or control characters; the label is optional, at most 100
 * characters) and may carry a token limit and models (`checkKeyLimitFields`); a platform key needs the chosen platform key (its limit and models belong to the key). The fields of the other type are ignored.
 */
export const aiCustomerKeySchema = z
  .object({
    keyType: z.string().refine((value) => value === AI_CUSTOMER_KEY_TYPE.own || value === AI_CUSTOMER_KEY_TYPE.platform, AI_CUSTOMER_MESSAGES.keyTypeInvalid),
    providerId: z.string(),
    label: z.string().trim().max(AI_CUSTOMER_FIELD_LIMITS.keyLabel, AI_CUSTOMER_MESSAGES.keyLabelTooLong),
    apiKey: z.string(),
    platformCredentialId: z.string(),
    ...keyLimitShape,
  })
  .superRefine((v, ctx) => {
    if (v.keyType === AI_CUSTOMER_KEY_TYPE.platform) {
      if (v.platformCredentialId === '') ctx.addIssue({ code: 'custom', path: ['platformCredentialId'], message: AI_CUSTOMER_MESSAGES.platformKeyRequired })
      return
    }
    if (v.providerId === '') ctx.addIssue({ code: 'custom', path: ['providerId'], message: AI_CUSTOMER_MESSAGES.providerRequired })
    const key = v.apiKey.trim()
    if (key === '') ctx.addIssue({ code: 'custom', path: ['apiKey'], message: AI_CUSTOMER_MESSAGES.apiKeyRequired })
    else if (key.length < AI_CUSTOMER_FIELD_LIMITS.apiKeyMin) ctx.addIssue({ code: 'custom', path: ['apiKey'], message: AI_CUSTOMER_MESSAGES.apiKeyTooShort })
    else if (key.length > AI_CUSTOMER_FIELD_LIMITS.apiKey) ctx.addIssue({ code: 'custom', path: ['apiKey'], message: AI_CUSTOMER_MESSAGES.apiKeyTooLong })
    else if (API_KEY_BAD_CHARACTER.test(key)) ctx.addIssue({ code: 'custom', path: ['apiKey'], message: AI_CUSTOMER_MESSAGES.apiKeyInvalidCharacters })
    checkKeyLimitFields(v, ctx)
  })

/**
 * The schema of the Edit Key dialog of an own key (the same rules as `AIKeyUpdateDTOValidator` and the service for a client key): the provider is read-only and not checked; the label is optional (at most 100
 * characters; empty = the default label); the API key is optional (empty keeps the stored key) and, when typed, follows the add rules (8 to 500 characters, no spaces, line breaks or control characters); the token
 * limit and models are checked as in the Add Key dialog.
 */
export const aiCustomerKeyEditSchema = z
  .object({
    keyType: z.string(),
    providerId: z.string(),
    label: z.string().trim().max(AI_CUSTOMER_FIELD_LIMITS.keyLabel, AI_CUSTOMER_MESSAGES.keyLabelTooLong),
    apiKey: z.string(),
    platformCredentialId: z.string(),
    ...keyLimitShape,
  })
  .superRefine((v, ctx) => {
    const key = v.apiKey.trim()
    if (key !== '') {
      if (key.length < AI_CUSTOMER_FIELD_LIMITS.apiKeyMin) ctx.addIssue({ code: 'custom', path: ['apiKey'], message: AI_CUSTOMER_MESSAGES.apiKeyTooShort })
      else if (key.length > AI_CUSTOMER_FIELD_LIMITS.apiKey) ctx.addIssue({ code: 'custom', path: ['apiKey'], message: AI_CUSTOMER_MESSAGES.apiKeyTooLong })
      else if (API_KEY_BAD_CHARACTER.test(key)) ctx.addIssue({ code: 'custom', path: ['apiKey'], message: AI_CUSTOMER_MESSAGES.apiKeyInvalidCharacters })
    }
    checkKeyLimitFields(v, ctx)
  })

/** The problem with the number of allowed users one save carries, or `undefined` when it is acceptable (the same limit as the API). */
export const validateAllowedUserCount = (count: number): string | undefined =>
  count > AI_CUSTOMER_USER_LIMITS.maxUsersPerRequest ? AI_CUSTOMER_MESSAGES.tooManyUsers : undefined

/** The limit of the test message (`AIChatLimits.TestMessageMaxLength`, the API validator of `AICustomerTestMessageDTO`). */
export const AI_CUSTOMER_TEST_MESSAGE_LIMITS = Object.freeze({ messageMaxLength: 500 } as const)

/** The texts of the Send Test Message form rules. */
export const AI_CUSTOMER_TEST_MESSAGE_MESSAGES = Object.freeze({
  messageTooLong: 'Message Is Too Long.',
  messageInvalidCharacters: 'Message Must Not Contain Control Characters.',
} as const)

/** A control character other than a line break or a tab (the API refuses it). */
const TEST_MESSAGE_BAD_CHARACTER = /[^\P{Cc}\n\r\t]/u

/** The schema of the Send Test Message form: the message is optional (empty sends the default greeting) and at most 500 characters. */
export const aiCustomerTestMessageSchema = z.object({
  message: z
    .string()
    .max(AI_CUSTOMER_TEST_MESSAGE_LIMITS.messageMaxLength, AI_CUSTOMER_TEST_MESSAGE_MESSAGES.messageTooLong)
    .refine((value) => !TEST_MESSAGE_BAD_CHARACTER.test(value), AI_CUSTOMER_TEST_MESSAGE_MESSAGES.messageInvalidCharacters),
})
