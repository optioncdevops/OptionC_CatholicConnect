import type { AlertTone, BadgeTone, PillMenuItem } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import {
  AI_ACTION_STATUS, AI_CHAT_ROLE, type AIActionCard, type AIActionStatus, type AIChatBubble, type AIChatConversation, type AIChatFormValues, type AIChatMessage, type AIChatModelOption, type AIChatModelSizeTier, type AIChatSendInput, type AIChatSendResult,
} from '../types/AIAssistant.types'
import { isValidModelId, isValidRoutePath } from '../validators/AIAssistant.validator'

/** The title shown for a conversation the API gave no title. */
export const AI_CHAT_UNTITLED = 'Untitled Chat'

/** The starting value of the composer. */
export const emptyAIChatForm = (): AIChatFormValues => ({ message: '' })

/** The text of a model size. */
const MODEL_SIZE_LABELS: Readonly<Record<AIChatModelSizeTier, string>> = Object.freeze({ 1: 'Small', 2: 'Medium', 3: 'Large' })

/** A model as the person reads it: its name and, when it is classified, its size (for example `Gemini Flash (Small)`). */
export const aiChatModelLabel = (displayName: string, sizeTier: AIChatModelSizeTier | null | undefined): string =>
  sizeTier === null || sizeTier === undefined ? displayName : `${displayName} (${MODEL_SIZE_LABELS[sizeTier]})`

/** The key of the Auto choice of the model menu: no model is sent and the API uses the default model of the customer. */
export const AI_CHAT_AUTO_MODEL = 'auto'

const AUTO_MODEL_LABEL = 'Auto'

/** What each size of model is good for, as one line under its name in the model menu. */
const MODEL_SIZE_DESCRIPTIONS: Readonly<Record<AIChatModelSizeTier, string>> = Object.freeze({ 1: 'Fast and efficient', 2: 'Balanced quality and speed', 3: 'Higher reasoning and analysis' })

const UNCLASSIFIED_MODEL_DESCRIPTION = 'General purpose'

/** The choices of the model menu: Auto first, then every model the person may use, each with a line about its size. */
export const aiChatModelMenuItems = (models: readonly AIChatModelOption[]): PillMenuItem[] => [
  { key: AI_CHAT_AUTO_MODEL, id: 'menuItemAIModelAuto', label: `${AUTO_MODEL_LABEL} (Recommended)`, description: 'Best model for most tasks' },
  ...models.map((model) => ({
    key: idToText(model.id),
    id: `menuItemAIModel${String(model.id)}`,
    label: model.displayName,
    description: model.sizeTier === null ? UNCLASSIFIED_MODEL_DESCRIPTION : MODEL_SIZE_DESCRIPTIONS[model.sizeTier],
  })),
]

/** The key of the chosen model, or Auto when nothing was chosen or the chosen model is no longer in the list. */
export const resolveChatModelKey = (models: readonly AIChatModelOption[], chosen: string): string =>
  models.some((model) => idToText(model.id) === chosen) ? chosen : AI_CHAT_AUTO_MODEL

/** The text of the model pill: the name of the chosen model, or Auto. */
export const aiChatModelPillText = (models: readonly AIChatModelOption[], key: string): string =>
  models.find((model) => idToText(model.id) === key)?.displayName ?? AUTO_MODEL_LABEL

/** The request of a send: the message as typed (trimmed), the open conversation (none starts a new one), the router path, which the API uses to pick the page help ('' when the path is not one it accepts), and the chosen model (`modelId` is the select value as text; nothing is sent when it is empty or not a positive whole number). */
export const toSendInput = (conversationId: number | undefined, values: AIChatFormValues, pathname: string, modelId?: string): AIChatSendInput => {
  const chosen = toPositiveInt(modelId)
  return {
    conversationId,
    message: values.message.trim(),
    routePath: isValidRoutePath(pathname) ? pathname : '',
    modelId: isValidModelId(chosen) ? chosen : undefined,
  }
}

/** The time under a bubble: the UTC timestamp of the API in the browser's time zone, nothing for a message the server has not confirmed yet. */
const bubbleTime = (createdAt: string): string | undefined => (createdAt.trim() === '' ? undefined : formatUtcDateTime(createdAt))

/**
 * The bubbles of a thread. `outcome` is the answer of the last send of this screen: when the assistant refused or the limit was reached, the last bubble (that answer)
 * is drawn as a notice, because the stored messages carry no such flag; the last answer also gets the name and size of the model that wrote it (the stored messages do not carry it).
 */
export const toBubbles = (messages: readonly AIChatMessage[], outcome: AIChatSendResult | undefined): AIChatBubble[] => {
  const noticeIndex = outcome && (outcome.isRefused || outcome.isBlocked) ? messages.length - 1 : -1
  const answerIndex = outcome?.modelName ? messages.length - 1 : -1
  return messages.map((message, index) => ({
    key: `m${String(message.id)}`,
    messageId: message.id,
    role: message.role,
    text: message.content,
    time: bubbleTime(message.createdAt),
    isNotice: index === noticeIndex && message.role === AI_CHAT_ROLE.assistant,
    choices: message.role === AI_CHAT_ROLE.assistant ? message.choices ?? undefined : undefined,
    modelCaption: index === answerIndex && message.role === AI_CHAT_ROLE.assistant && outcome?.modelName ? aiChatModelLabel(outcome.modelName, outcome.modelSizeTier) : undefined,
  }))
}

/**
 * The conversation after a send: the person's message and the answer added at the end, with local ids (negative, so they never meet a stored id) and no time until the
 * conversation is read again. A new conversation (nothing cached yet) starts from this turn alone.
 */
export const appendTurn = (conversation: AIChatConversation | undefined, message: string, result: AIChatSendResult): AIChatConversation => {
  const base: AIChatConversation = conversation ?? { id: result.conversationId, accountId: 0, language: result.language, title: '', createdAt: '', lastMessageAt: '', messages: [], actions: [] }
  const lowest = base.messages.reduce((least, stored) => Math.min(least, stored.id), 0)
  return {
    ...base,
    messages: [
      ...base.messages,
      { id: lowest - 1, role: AI_CHAT_ROLE.user, content: message, createdAt: '' },
      { id: lowest - 2, role: AI_CHAT_ROLE.assistant, content: result.reply, createdAt: '', choices: result.choices ?? null },
    ],
    // The card of this answer follows the local assistant message until the conversation is read again (then it follows the stored one)
    actions: result.pendingAction ? [...base.actions, { ...result.pendingAction, messageId: lowest - 2 }] : base.actions,
  }
}

/** The conversation with one approval card replaced by its newer state (the answer of an approval or a rejection); a card that is not in the conversation is added at the end. */
export const replaceCard = (conversation: AIChatConversation | undefined, card: AIActionCard): AIChatConversation | undefined => {
  if (!conversation) return conversation
  const known = conversation.actions.some((stored) => stored.id === card.id)
  return { ...conversation, actions: known ? conversation.actions.map((stored) => (stored.id === card.id ? card : stored)) : [...conversation.actions, card] }
}

/** The label and tone of the status badge of a card. */
export const AI_ACTION_STATUS_BADGES: Readonly<Record<AIActionStatus, { label: string; tone: BadgeTone }>> = Object.freeze({
  [AI_ACTION_STATUS.pending]: { label: 'Waiting For Approval', tone: 'warning' },
  [AI_ACTION_STATUS.executing]: { label: 'Saving', tone: 'info' },
  [AI_ACTION_STATUS.executed]: { label: 'Saved', tone: 'success' },
  [AI_ACTION_STATUS.failed]: { label: 'Not Saved', tone: 'danger' },
  [AI_ACTION_STATUS.rejected]: { label: 'Rejected', tone: 'neutral' },
  [AI_ACTION_STATUS.expired]: { label: 'Expired', tone: 'neutral' },
})

/** The tone of the line that shows the API's message under a decided card: saved is a success, not saved a danger, anything else (rejected, expired, saving) a note. */
export const aiActionResultTone = (status: AIActionStatus): AlertTone =>
  status === AI_ACTION_STATUS.executed ? 'success' : status === AI_ACTION_STATUS.failed ? 'danger' : 'info'

/** Whether the card still waits for the person (its buttons are shown). */
export const isActionPending = (card: AIActionCard): boolean => card.status === AI_ACTION_STATUS.pending

/** The cards that follow one bubble: those that name its stored (or local) message id. */
export const cardsAfter = (cards: readonly AIActionCard[], messageId: number | undefined): AIActionCard[] =>
  messageId === undefined ? [] : cards.filter((card) => card.messageId === messageId)

/** The text of the badge on the one recommended option of a choice. */
export const AI_CHOICE_RECOMMENDED = 'Recommended'

/**
 * Whether the person can still pick an option of the choice under one bubble: only the choice of the LAST message of the thread (once any later message exists the answer was given, so the options are read only),
 * and not while a send is running or the composer is off.
 */
export const isChoiceActive = (bubbles: readonly AIChatBubble[], index: number, disabled: boolean): boolean => !disabled && index === bubbles.length - 1

/** The cards that follow no bubble of the thread (no message id, or a message that is not in the thread): they are drawn at the end. */
export const unanchoredCards = (cards: readonly AIActionCard[], bubbles: readonly AIChatBubble[]): AIActionCard[] =>
  cards.filter((card) => card.messageId === null || !bubbles.some((bubble) => bubble.messageId === card.messageId))
