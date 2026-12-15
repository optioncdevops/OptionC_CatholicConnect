import { z } from 'zod'
import { AI_FORM_FIELD_TYPE, type AIChatForm, type AIChatFormField } from '../types/AIAssistant.types'

/** Limits of the chat request; the API validator (`AIChatMessageDTOValidator`, `AIChatLimits`) is authoritative: a message is 1 to 4000 characters, the page route at most 200. */
export const AI_CHAT_FIELD_LIMITS = Object.freeze({ message: 4000, routePath: 200, title: 200, search: 200, comment: 300 } as const)

/** The history list is read in small pages (the API maximum is 100); the welcome view lists the latest `recentCount` conversations. */
export const AI_CHAT_PAGING = Object.freeze({ historyPageSize: 10, recentCount: 3, searchDebounceMs: 300 } as const)

/** The texts of the composer rules, the same as the API validator says (Title Case sentences naming the field). */
export const AI_CHAT_MESSAGES = Object.freeze({
  messageRequired: 'Message Is Required.',
  messageTooLong: 'Message Is Too Long.',
  messageInvalidCharacters: 'Message Has Characters That Are Not Allowed.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Is Too Long.',
  titleInvalidCharacters: 'Title Has Characters That Are Not Allowed.',
} as const)

/** The quick reasons offered with a not helpful rating, in the order shown (Title Case labels; the chosen label is sent as the comment). */
export const AI_CHAT_FEEDBACK_REASONS: readonly string[] = Object.freeze(['Wrong Answer', 'Too Long', 'Not About My Question', 'Other'])

/** Any control character of Unicode (the C0 range, DEL and the C1 range), tab and line break included: a title is one line of plain text. */
export const hasControlCharacter = (text: string): boolean =>
  Array.from(text).some((character) => {
    const code = character.charCodeAt(0)
    return code < 32 || (code >= 127 && code <= 159)
  })

/** Form rule of the rename dialog: a preview of the API validator (1 to 200 characters after trimming, no control character). */
export const aiChatTitleSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, AI_CHAT_MESSAGES.titleRequired)
    .max(AI_CHAT_FIELD_LIMITS.title, AI_CHAT_MESSAGES.titleTooLong)
    .refine((text) => !hasControlCharacter(text), AI_CHAT_MESSAGES.titleInvalidCharacters),
})

/** The control characters of Unicode (`char.IsControl` on the server): the C0 range, DEL and the C1 range; a line break (10, 13) and a tab (9) are allowed. */
export const hasDisallowedControlCharacter = (text: string): boolean =>
  Array.from(text).some((character) => {
    const code = character.charCodeAt(0)
    return (code < 32 && code !== 9 && code !== 10 && code !== 13) || (code >= 127 && code <= 159)
  })

/** The page route the API accepts: empty, or a path that starts with a slash, has no white space or control character and is at most 200 characters. */
export const isValidRoutePath = (path: string): boolean =>
  path === '' || (path.startsWith('/') && path.length <= AI_CHAT_FIELD_LIMITS.routePath && !/\s/.test(path) && !hasDisallowedControlCharacter(path))

/** The model chosen for a message is a positive whole number (the API validator refuses anything else); a message sent with no choice carries none. */
export const isValidModelId = (modelId: number | undefined): modelId is number => modelId !== undefined && Number.isSafeInteger(modelId) && modelId > 0

/** Form rule of the composer: a preview of the API validator. A message of blanks is empty; the server stays authoritative. */
export const aiChatMessageSchema = z.object({
  message: z
    .string()
    .trim()
    .min(1, AI_CHAT_MESSAGES.messageRequired)
    .max(AI_CHAT_FIELD_LIMITS.message, AI_CHAT_MESSAGES.messageTooLong)
    .refine((text) => !hasDisallowedControlCharacter(text), AI_CHAT_MESSAGES.messageInvalidCharacters),
})

/** The texts of the form rules, the same meaning as the API says (sentence case). The server stays authoritative and checks every value again with the rules of the action. */
export const AI_FORM_MESSAGES = Object.freeze({
  required: 'This field is required.',
  tooLong: (length: number, max: number) => `Too long (${String(length)} characters, at most ${String(max)}).`,
  wholeNumber: (min: number, max: number) => `Must be a whole number from ${String(min)} to ${String(max)}.`,
  notInFuture: 'May not be later than today.',
  oneOf: (options: readonly string[]) => `Must be one of ${options.join(', ')}.`,
  characters: 'Has characters that are not allowed.',
} as const)

/** Today as yyyy-MM-dd in the browser's time zone (a date typed for "not later than today" is compared as text, which orders like dates). */
const todayText = (): string => {
  const now = new Date()
  const month = String(now.getMonth() + 1).padStart(2, '0')
  const day = String(now.getDate()).padStart(2, '0')
  return `${String(now.getFullYear())}-${month}-${day}`
}

/** The text of a form value: text and dates as typed, a number as digits, nothing for a missing value (a flag has no text). */
export const aiChatFormValueText = (value: string | number | boolean | undefined): string => (typeof value === 'boolean' || value === undefined ? '' : String(value).trim())

/** The message for one value of a form, or `undefined` when it is acceptable; the rule follows the kind and the limits the API sent (a preview of `AIActionRouter.Canonicalize`). */
export const aiChatFormProblem = (field: AIChatFormField, value: string | number | boolean | undefined): string | undefined => {
  if (field.type === AI_FORM_FIELD_TYPE.flag) return undefined
  const text = aiChatFormValueText(value)
  if (text === '') return field.required && field.defaultValue === null ? AI_FORM_MESSAGES.required : undefined
  if (field.type === AI_FORM_FIELD_TYPE.number) {
    const number = Number(text)
    return Number.isInteger(number) && number >= field.min && number <= field.max ? undefined : AI_FORM_MESSAGES.wholeNumber(field.min, field.max)
  }
  if (field.type === AI_FORM_FIELD_TYPE.date) return field.notInFuture && text > todayText() ? AI_FORM_MESSAGES.notInFuture : undefined
  if (field.type === AI_FORM_FIELD_TYPE.choice) return field.options.includes(text) ? undefined : AI_FORM_MESSAGES.oneOf(field.options)
  if (text.length > field.maxLength) return AI_FORM_MESSAGES.tooLong(text.length, field.maxLength)
  return hasDisallowedControlCharacter(field.multiLine ? text.replaceAll('\n', '') : text) ? AI_FORM_MESSAGES.characters : undefined
}

/** The schema of an in-chat form: every field is held to the rule of its own kind and limits (built from the metadata the API sent). */
export const aiChatFormSchema = (form: AIChatForm) =>
  z.record(z.string(), z.union([z.string(), z.number(), z.boolean()]).optional()).superRefine((values, ctx) => {
    for (const field of form.fields) {
      const message = aiChatFormProblem(field, values[field.name])
      if (message !== undefined) ctx.addIssue({ code: 'custom', path: [field.name], message })
    }
  })

/** How long the Copy button of a message shows that the text was copied (milliseconds), and the most follow-up questions the API sends with an answer. */
export const AI_CHAT_DISPLAY = Object.freeze({ copiedMs: 2000, maxFollowUps: 3 } as const)

/**
 * The reveal of a new answer: its text appears in steps of `stepMs`, in as many word groups as fit in `maxMs` (a long answer takes the same time as a short one at most), so the wait never grows with the length.
 * The waiting bubble changes its status line every `waitStepMs`.
 */
export const AI_CHAT_REVEAL = Object.freeze({ stepMs: 25, maxMs: 1500, waitStepMs: 2500 } as const)

/** The status lines of the waiting bubble, in order; the last one stays until the answer arrives. Static progress text, Title Case (rule F-12). */
export const AI_CHAT_WAIT_STEPS: readonly string[] = Object.freeze(['Reading The Page Help', 'Checking The Portal', 'Preparing Your Answer', 'Almost Ready'])
