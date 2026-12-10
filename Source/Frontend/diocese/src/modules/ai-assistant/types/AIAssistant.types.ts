import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { IconBadgeTone } from '@app/components/ui'

/** Languages the assistant answers in (`en` English, `es` Spanish). */
export type AIAssistantLanguage = 'en' | 'es'

/** What the AI Assistant API answers for the signed-in user (`GetAIAssistantStatus`): whether the assistant is enabled for the user's diocese or parish with a usable key, and how it presents itself. */
export interface AIAssistantStatus {
  isAvailable: boolean
  assistantName: string
  greeting: string
  language: AIAssistantLanguage
}

/** The `role` codes of a chat message (`AIChat/GetAIChatConversationById`): 1 the person, 2 the assistant. */
export const AI_CHAT_ROLE = Object.freeze({ user: 1, assistant: 2 } as const)

export type AIChatRole = (typeof AI_CHAT_ROLE)[keyof typeof AI_CHAT_ROLE]

/** One option of a choice the assistant offers (`AIChoiceOptionResult`): a short label (it is sent as the person's next message), a one-line description and whether it is the recommended one (at most one is). Plain text. */
export interface AIChoiceOption {
  label: string
  description: string
  recommended: boolean
}

/** A decision the assistant asks the person to make (`AIChoiceSetResult`): the question is the text of the assistant message, the options are two to four ways to answer it. Choosing one only types the answer: it is an ordinary message. */
export interface AIChoiceSet {
  question: string
  options: AIChoiceOption[]
}

/** One message of a conversation as the API stores it. `choices` is the choice the assistant offered with this message (an assistant message only), or null. */
export interface AIChatMessage {
  id: number
  role: AIChatRole
  content: string
  createdAt: string
  choices?: AIChoiceSet | null
}

/** One row of the conversation history (`GetAIChatConversationList`), newest first. */
export interface AIChatConversationSummary {
  id: number
  accountId: number
  language: AIAssistantLanguage
  title: string
  createdAt: string
  lastMessageAt: string
}

/** The status codes of an approval card (`AIActionLimits`): the change the assistant prepared waits for the person (1), is being saved (2), was saved by the portal (3), was refused by it or could not be sent (4), was rejected (5) or expired (6). */
export const AI_ACTION_STATUS = Object.freeze({ pending: 1, executing: 2, executed: 3, failed: 4, rejected: 5, expired: 6 } as const)

export type AIActionStatus = (typeof AI_ACTION_STATUS)[keyof typeof AI_ACTION_STATUS]

/** One label and final value of an approval card, exactly what the portal will receive (`AIActionCardRowResult`). The value is plain text. */
export interface AIActionCardRow {
  label: string
  value: string
}

/**
 * An approval card (`AIActionCardResult`): a change the assistant PREPARED and that nothing has saved yet. The rows are built by the server from the frozen payload, so what the person approves is what is sent. `resultMessage`
 * is the portal API's own message for a saved or refused change (shown unchanged, rule F-11), or the standard text of a rejected or expired card.
 */
export interface AIActionCard {
  id: number
  conversationId: number
  /** The assistant message the card follows; null when it follows none. */
  messageId: number | null
  actionCode: string
  title: string
  rows: AIActionCardRow[]
  status: AIActionStatus
  expiresAt: string
  createdAt: string
  resultMessage: string | null
  httpStatus: number | null
  resultRef: string | null
  warningText: string
}

/** The decision on a card: Approve sends the prepared change to the portal with the person's own sign-in; Reject sends nothing. */
export type AIActionDecision = 'approve' | 'reject'

/** What a decision needs: the card and the decision. */
export interface AIActionDecisionInput {
  id: number
  decision: AIActionDecision
}

/** A conversation with its latest messages, oldest first, and the approval cards of the conversation (pending and decided), oldest first (`GetAIChatConversationById`). */
export interface AIChatConversation extends AIChatConversationSummary {
  messages: AIChatMessage[]
  actions: AIActionCard[]
}

/** The page of the history list: only the paging travels (the list is always newest first and has no search). */
export type AIChatConversationQuery = Pick<PageQuery, 'pageNumber' | 'pageSize'>

/** The size of a model as the API stores it: 1 Small, 2 Medium, 3 Large (a model that is not classified has none). */
export type AIChatModelSizeTier = 1 | 2 | 3

/** A model the person may chat with (`GetAIChatModelList`): the models their diocese or parish allows; `isDefault` marks the one the chat starts with. */
export interface AIChatModelOption {
  id: number
  displayName: string
  sizeTier: AIChatModelSizeTier | null
  isDefault: boolean
}

/** The body of `SendAIChatMessage`. Without `conversationId` the API starts a new conversation. */
export interface AIChatSendInput {
  conversationId?: number
  message: string
  /** The page the person is on (the router path); it selects the page help. */
  routePath: string
  /** The model the person chose for this message; left out when there is nothing to choose (the API then uses the default model). */
  modelId?: number
}

/** The answer of `SendAIChatMessage`: a blocked or refused message still answers 200, with the text to show in `reply`. */
export interface AIChatSendResult {
  conversationId: number
  reply: string
  /** The token limit is reached: the reply is the block text and the composer stays off. */
  isBlocked: boolean
  /** The assistant refused the question: the reply is shown as a notice. */
  isRefused: boolean
  /** A warning to show with the reply; empty when there is none. */
  warningText: string
  /** The reply came from the FAQ answer store with no model call (the API always sends it; no screen shows it yet). */
  isFromFaq?: boolean
  language: AIAssistantLanguage
  /** The model that answered; null for a FAQ answer, a blocked or a refused reply. */
  modelId?: number | null
  modelName?: string | null
  modelSizeTier?: AIChatModelSizeTier | null
  /** The approval card of a change the assistant prepared for this message (nothing is saved until it is approved); null for any other answer. */
  pendingAction?: AIActionCard | null
  /** The choice the assistant offers instead of a plain question (a question with two to four options); null for any other answer. */
  choices?: AIChoiceSet | null
}

/** The value of the composer form| null
}

/** The value of the composer form. */
export interface AIChatFormValues {
  message: string
}

/** One bubble of the thread as the screen draws it. */
export interface AIChatBubble {
  key: string
  /** The id of the message (negative for a local one the server has not confirmed yet). An approval card is drawn after the bubble it follows. */
  messageId?: number
  role: AIChatRole
  text: string
  /** The time text; absent for a message the server has not confirmed yet. */
  time?: string
  /** A refusal or a limit: drawn as a notice. */
  isNotice: boolean
  /** The choice offered with this assistant message, if any: drawn under the bubble; the person can pick an option only while this is the last message of the thread. */
  choices?: AIChoiceSet

  /** The model that wrote this answer (its name and size), known only for the last answer of this screen; shown beside the assistant's name. */
  modelCaption?: string
}

/** One group of suggested questions of the portal (a card on the welcome view and a heading on the Prompts tab). The first prompt is the question the card sends. */
export interface AIPromptCategory {
  key: string
  /** The card title: Title Case, at most three words. */
  title: string
  /** One short line on the card (at most 60 characters). */
  description: string
  icon: AppIconComponent
  tone: IconBadgeTone
  /** Full questions the person can send at once; every one is answerable from the portal's published knowledge catalog. */
  prompts: readonly [string, ...string[]]
}
