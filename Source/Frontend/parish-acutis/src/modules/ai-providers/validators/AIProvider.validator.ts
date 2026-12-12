import { z } from 'zod'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'

/*
 * Form rules of the AI Providers & Models screens: a preview of the API validators (`AIProviderUpdateDTOValidator`, `AIModelDTOValidator`, `AIModelUpdateDTOValidator`,
 * `AITokenWeightDTOValidator`) that shows the same rules, so a refused form reads the same before and after the call. The server stays authoritative: it also
 * checks that the address is allowed for outbound calls and that the model code is new for its provider.
 */

/** The limits of `AIProviderLimits` (the API) and of the columns of `AIAssistant.Provider`, `Model` and `TokenWeight`. */
export const AI_PROVIDER_FIELD_LIMITS = Object.freeze({
  providerName: 100,
  providerCode: 50,
  baseUrl: 500,
  modelCode: 100,
  modelName: 100,
  tokenLimitMin: 1,
  tokenLimitMax: 10_000_000,
  weightMin: 0,
  weightMax: 10,
  weightScale: 4,
} as const)

/** The letters, digits and `. _ : / -` a model code may hold, starting with a letter or a digit (`AIProviderLimits.ModelCodePattern`). */
const MODEL_CODE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9._:/-]*$/

/** An address that starts with `http://` or `https://` (the API also refuses an address it may not call). */
const WEB_ADDRESS_PATTERN = /^https?:\/\//i

/** The code of a provider added here: lowercase letters and digits in groups joined by single hyphens (the API accepts a wider set, this preview is stricter). */
const PROVIDER_CODE_PATTERN = /^[a-z0-9]+(-[a-z0-9]+)*$/

/** An address that starts with `https://` (the API also refuses an address it may not call). */
const SECURE_ADDRESS_PATTERN = /^https:\/\//i

/** The size values of the model form: `'0'` none, `'1'` Small, `'2'` Medium, `'3'` Large (`AIProviderLimits.SizeTierMin` and `SizeTierMax`). */
const SIZE_TIER_VALUES: readonly string[] = ['0', '1', '2', '3']

/** A whole number without sign, decimals or spaces. */
const WHOLE_NUMBER_PATTERN = /^\d+$/

/** The texts of the form rules: Title Case sentences that name the field (the same meaning as the API validator). */
export const AI_PROVIDER_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Is Too Long.',
  baseUrlTooLong: 'Base URL Is Too Long.',
  baseUrlInvalid: 'Enter A Base URL That Starts With Http:// Or Https://.',
  baseUrlRequired: 'Base URL Is Required.',
  baseUrlNotHttps: 'Enter A Base URL That Starts With Https://.',
  codeRequired: 'Code Is Required.',
  codeTooLong: 'Code Is Too Long.',
  codeInvalid: 'Code May Hold Lowercase Letters, Digits And Single Hyphens Only.',
  sizeInvalid: 'Select None, Small, Medium Or Large.',
  providerRequired: 'Provider Is Required.',
  modelCodeRequired: 'Model Code Is Required.',
  modelCodeTooLong: 'Model Code Is Too Long.',
  modelCodeInvalid: 'Model Code May Hold Letters, Digits And . _ - : / Only.',
  modelNameRequired: 'Display Name Is Required.',
  modelNameTooLong: 'Display Name Is Too Long.',
  tokenLimitInvalid: 'Enter A Whole Number From 1 To 10,000,000.',
  maxOutputExceedsContext: 'Max Output Tokens Must Not Be More Than The Context Window.',
  modelRequired: 'Model Is Required.',
  weightRequired: 'Weight Is Required.',
  weightInvalid: 'Enter A Weight From 0 To 10 With At Most 4 Decimals.',
} as const)

const decimalPattern = (scale: number): RegExp => new RegExp(`^\\d+(\\.\\d{1,${String(scale)}})?$`)
const WEIGHT_PATTERN = decimalPattern(AI_PROVIDER_FIELD_LIMITS.weightScale)

/** Checks a typed token limit (`''` is accepted: the limit is optional); returns the problem text or `undefined`. */
const tokenLimitProblem = (text: string): string | undefined => {
  const value = text.trim()
  if (value === '') return undefined
  const count = WHOLE_NUMBER_PATTERN.test(value) ? toNumberOrUndefined(value) : undefined
  return count === undefined || count < AI_PROVIDER_FIELD_LIMITS.tokenLimitMin || count > AI_PROVIDER_FIELD_LIMITS.tokenLimitMax ? AI_PROVIDER_MESSAGES.tokenLimitInvalid : undefined
}

/** Checks a typed decimal against its pattern and range; `''` is "required" when `required`, else accepted. Returns the problem text or `undefined`. */
const decimalProblem = (text: string, pattern: RegExp, max: number, required: string | null, invalid: string): string | undefined => {
  const value = text.trim()
  if (value === '') return required ?? undefined
  const amount = pattern.test(value) ? toNumberOrUndefined(value) : undefined
  return amount === undefined || amount < 0 || amount > max ? invalid : undefined
}

/** The schema of the provider form: the name is required, the address is optional. */
export const aiProviderSchema = z.object({
  name: z.string().trim().min(1, AI_PROVIDER_MESSAGES.nameRequired).max(AI_PROVIDER_FIELD_LIMITS.providerName, AI_PROVIDER_MESSAGES.nameTooLong),
  baseUrl: z.string().trim().max(AI_PROVIDER_FIELD_LIMITS.baseUrl, AI_PROVIDER_MESSAGES.baseUrlTooLong).refine((value) => value === '' || WEB_ADDRESS_PATTERN.test(value), AI_PROVIDER_MESSAGES.baseUrlInvalid),
  isActive: z.boolean(),
})

/** The schema of the add provider form: the name, the code and an https base URL are all required. The server also checks that the code is new and that the address is allowed for outbound calls. */
export const aiProviderAddSchema = z.object({
  name: z.string().trim().min(1, AI_PROVIDER_MESSAGES.nameRequired).max(AI_PROVIDER_FIELD_LIMITS.providerName, AI_PROVIDER_MESSAGES.nameTooLong),
  code: z
    .string()
    .trim()
    .min(1, AI_PROVIDER_MESSAGES.codeRequired)
    .max(AI_PROVIDER_FIELD_LIMITS.providerCode, AI_PROVIDER_MESSAGES.codeTooLong)
    .refine((value) => PROVIDER_CODE_PATTERN.test(value), AI_PROVIDER_MESSAGES.codeInvalid),
  baseUrl: z
    .string()
    .trim()
    .min(1, AI_PROVIDER_MESSAGES.baseUrlRequired)
    .max(AI_PROVIDER_FIELD_LIMITS.baseUrl, AI_PROVIDER_MESSAGES.baseUrlTooLong)
    .refine((value) => SECURE_ADDRESS_PATTERN.test(value), AI_PROVIDER_MESSAGES.baseUrlNotHttps),
})

/** What the model schema needs to know: an add asks for the provider and the code; an update keeps the code. */
export interface AIModelSchemaContext {
  isEdit: boolean
}

/** The schema of the model form. */
export const aiModelSchema = ({ isEdit }: AIModelSchemaContext) =>
  z
    .object({
      providerId: z.string(),
      modelCode: z.string().trim(),
      displayName: z.string().trim().min(1, AI_PROVIDER_MESSAGES.modelNameRequired).max(AI_PROVIDER_FIELD_LIMITS.modelName, AI_PROVIDER_MESSAGES.modelNameTooLong),
      supportsTools: z.boolean(),
      supportsStreaming: z.boolean(),
      supportsCaching: z.boolean(),
      supportsThinking: z.boolean(),
      contextWindow: z.string(),
      maxOutputTokens: z.string(),
      sizeTier: z.string().refine((value) => SIZE_TIER_VALUES.includes(value), AI_PROVIDER_MESSAGES.sizeInvalid),
      isActive: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (!isEdit) {
        if (v.providerId === '') ctx.addIssue({ code: 'custom', path: ['providerId'], message: AI_PROVIDER_MESSAGES.providerRequired })
        if (v.modelCode === '') ctx.addIssue({ code: 'custom', path: ['modelCode'], message: AI_PROVIDER_MESSAGES.modelCodeRequired })
        else if (v.modelCode.length > AI_PROVIDER_FIELD_LIMITS.modelCode) ctx.addIssue({ code: 'custom', path: ['modelCode'], message: AI_PROVIDER_MESSAGES.modelCodeTooLong })
        else if (!MODEL_CODE_PATTERN.test(v.modelCode)) ctx.addIssue({ code: 'custom', path: ['modelCode'], message: AI_PROVIDER_MESSAGES.modelCodeInvalid })
      }
      const contextProblem = tokenLimitProblem(v.contextWindow)
      if (contextProblem) ctx.addIssue({ code: 'custom', path: ['contextWindow'], message: contextProblem })
      const outputProblem = tokenLimitProblem(v.maxOutputTokens)
      if (outputProblem) ctx.addIssue({ code: 'custom', path: ['maxOutputTokens'], message: outputProblem })
      const context = toNumberOrUndefined(v.contextWindow)
      const output = toNumberOrUndefined(v.maxOutputTokens)
      if (!contextProblem && !outputProblem && context !== undefined && output !== undefined && output > context) {
        ctx.addIssue({ code: 'custom', path: ['maxOutputTokens'], message: AI_PROVIDER_MESSAGES.maxOutputExceedsContext })
      }
    })

/** The schema of the weight form: all four weights are required; the model is required on an add (`needsModel`). */
export const aiTokenWeightSchema = (needsModel: boolean) =>
  z
    .object({
      modelId: z.string(),
      inputWeight: z.string(),
      outputWeight: z.string(),
      cacheWriteWeight: z.string(),
      cacheReadWeight: z.string(),
    })
    .superRefine((v, ctx) => {
      if (needsModel && v.modelId === '') ctx.addIssue({ code: 'custom', path: ['modelId'], message: AI_PROVIDER_MESSAGES.modelRequired })
      const fields = ['inputWeight', 'outputWeight', 'cacheWriteWeight', 'cacheReadWeight'] as const
      for (const field of fields) {
        const problem = decimalProblem(v[field], WEIGHT_PATTERN, AI_PROVIDER_FIELD_LIMITS.weightMax, AI_PROVIDER_MESSAGES.weightRequired, AI_PROVIDER_MESSAGES.weightInvalid)
        if (problem) ctx.addIssue({ code: 'custom', path: [field], message: problem })
      }
    })
