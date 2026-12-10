import { z } from 'zod'

/** Limits of the chat request; the API validator (`AIChatMessageDTOValidator`, `AIChatLimits`) is authoritative: a message is 1 to 4000 characters, the page route at most 200. */
export const AI_CHAT_FIELD_LIMITS = Object.freeze({ message: 4000, routePath: 200 } as const)

/** The history list is read in small pages (the API maximum is 100); the welcome view lists the latest `recentCount` conversations. */
export const AI_CHAT_PAGING = Object.freeze({ historyPageSize: 10, recentCount: 3 } as const)

/** The texts of the composer rules, the same as the API validator says (Title Case sentences naming the field). */
export const AI_CHAT_MESSAGES = Object.freeze({
  messageRequired: 'Message Is Required.',
  messageTooLong: 'Message Is Too Long.',
  messageInvalidCharacters: 'Message Has Characters That Are Not Allowed.',
} as const)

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
