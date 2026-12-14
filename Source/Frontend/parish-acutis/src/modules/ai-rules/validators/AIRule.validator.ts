import { z } from 'zod'

/*
 * Form rules of the add and edit AI rule screens: a preview of the API validators (`AIRuleDTOValidator`, `AIRuleUpdateDTOValidator`, `AIRuleBaseDTOValidator`) that shows the same rules, so a
 * refused form reads the same before and after the call. The server stays authoritative: it also refuses a duplicate code (409) and any change of a locked rule (403).
 */

/** The limits of `AIRuleLimits` (the API) and of `AIAssistant.GuardrailRule`. */
export const AI_RULE_FIELD_LIMITS = Object.freeze({
  code: 60,
  instruction: 400,
  message: 400,
} as const)

/** The code of a rule: capital letters, digits and the underscore (`AIRuleLimits.CodePattern`). */
const CODE_PATTERN = /^[A-Z0-9_]+$/

/** A control character (a line break, a tab ...): the API refuses it in an instruction and in a message. */
const CONTROL_CHARACTER = /\p{Cc}/u

/** The values the API accepts (`AIRuleLimits`). */
const CATEGORY_VALUES: readonly string[] = ['DataIsolation', 'Destructive', 'Privacy', 'Secrets', 'Rights', 'Confirmation', 'Scope', 'Tone']
const EFFECT_VALUES: readonly string[] = ['Deny', 'RequireConfirmation', 'Mask', 'Refuse', 'Advise']
const SUBJECT_VALUES: readonly string[] = ['Action', 'Data', 'Tenant', 'Secret', 'Config', 'Catalog', 'Account', 'Style', 'Topic']
const PORTAL_VALUES: readonly string[] = ['diocese', 'parish', 'event', 'congregation', 'donor', 'seminary']
const VERB_VALUES: readonly string[] = ['read', 'create', 'update', 'delete', 'approve', 'other']
const SENSITIVITY_VALUES: readonly string[] = ['0', '1', '2', '3']

/** The effects that need the message the user sees (`AIRuleLimits.EffectsWithMessage`). */
const EFFECTS_WITH_MESSAGE: readonly string[] = ['Deny', 'RequireConfirmation', 'Refuse']

/** The texts of the form rules: Title Case sentences that name the field (the same meaning as the API validator). */
export const AI_RULE_MESSAGES = Object.freeze({
  codeRequired: 'Code Is Required.',
  codeTooLong: 'Code Is Too Long.',
  codeInvalid: 'Code May Hold Capital Letters, Digits And The Underscore Only.',
  categoryInvalid: 'Category Is Required.',
  effectInvalid: 'Effect Is Required.',
  subjectInvalid: 'Subject Is Required.',
  portalInvalid: 'Select A Valid Portal.',
  verbInvalid: 'Select A Valid Verb.',
  sensitivityInvalid: 'Select A Sensitivity From 0 To 3.',
  instructionRequired: 'Instruction Is Required.',
  instructionTooLong: 'Instruction Is Too Long.',
  instructionInvalidCharacters: 'Instruction Must Not Contain Line Breaks, Control Characters Or The | Character.',
  messageRequired: 'Message (English) Is Required When The Effect Is Deny, Require Confirmation Or Refuse.',
  messageTooLong: 'Message Is Too Long.',
  messageInvalidCharacters: 'Message Must Not Contain Line Breaks Or Other Control Characters.',
} as const)

/** True when the effect needs a message for the user (the message field is then required). */
export const effectNeedsMessage = (effect: string): boolean => EFFECTS_WITH_MESSAGE.includes(effect)

/** True when `value` is empty or one of `allowed` (an optional select). */
const emptyOrOneOf = (value: string, allowed: readonly string[]): boolean => value === '' || allowed.includes(value)

/** The schema of the rule form; the code is checked on an add only (an edit never changes it). */
export const aiRuleSchema = (isEdit: boolean) =>
  z
    .object({
      code: z.string(),
      category: z.string().refine((value) => CATEGORY_VALUES.includes(value), AI_RULE_MESSAGES.categoryInvalid),
      effect: z.string().refine((value) => EFFECT_VALUES.includes(value), AI_RULE_MESSAGES.effectInvalid),
      subject: z.string().refine((value) => SUBJECT_VALUES.includes(value), AI_RULE_MESSAGES.subjectInvalid),
      portalScope: z.string().refine((value) => emptyOrOneOf(value, PORTAL_VALUES), AI_RULE_MESSAGES.portalInvalid),
      appliesToVerb: z.string().refine((value) => emptyOrOneOf(value, VERB_VALUES), AI_RULE_MESSAGES.verbInvalid),
      appliesToChange: z.boolean(),
      appliesToDestructive: z.boolean(),
      minSensitivity: z.string().refine((value) => emptyOrOneOf(value, SENSITIVITY_VALUES), AI_RULE_MESSAGES.sensitivityInvalid),
      instructionEn: z.string(),
      messageEn: z.string(),
      messageEs: z.string(),
      isActive: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (!isEdit) {
        const code = v.code.trim()
        if (code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: AI_RULE_MESSAGES.codeRequired })
        else if (code.length > AI_RULE_FIELD_LIMITS.code) ctx.addIssue({ code: 'custom', path: ['code'], message: AI_RULE_MESSAGES.codeTooLong })
        else if (!CODE_PATTERN.test(code)) ctx.addIssue({ code: 'custom', path: ['code'], message: AI_RULE_MESSAGES.codeInvalid })
      }
      const instruction = v.instructionEn.trim()
      if (instruction === '') ctx.addIssue({ code: 'custom', path: ['instructionEn'], message: AI_RULE_MESSAGES.instructionRequired })
      else if (instruction.length > AI_RULE_FIELD_LIMITS.instruction) ctx.addIssue({ code: 'custom', path: ['instructionEn'], message: AI_RULE_MESSAGES.instructionTooLong })
      else if (CONTROL_CHARACTER.test(instruction) || instruction.includes('|')) ctx.addIssue({ code: 'custom', path: ['instructionEn'], message: AI_RULE_MESSAGES.instructionInvalidCharacters })
      if (v.messageEn.trim() === '' && EFFECTS_WITH_MESSAGE.includes(v.effect)) ctx.addIssue({ code: 'custom', path: ['messageEn'], message: AI_RULE_MESSAGES.messageRequired })
      for (const field of ['messageEn', 'messageEs'] as const) {
        const message = v[field].trim()
        if (message.length > AI_RULE_FIELD_LIMITS.message) ctx.addIssue({ code: 'custom', path: [field], message: AI_RULE_MESSAGES.messageTooLong })
        else if (CONTROL_CHARACTER.test(message)) ctx.addIssue({ code: 'custom', path: [field], message: AI_RULE_MESSAGES.messageInvalidCharacters })
      }
    })
