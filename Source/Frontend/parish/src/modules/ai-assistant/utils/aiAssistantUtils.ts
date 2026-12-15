import type { InfiniteData } from '@tanstack/react-query'
import type { ApiResult, PagedResult } from '@app/api/unwrapEnvelope'
import type { AlertTone, BadgeTone, PillMenuItem } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import {
  AI_ACTION_STATUS, AI_CHAT_RATING, AI_CHAT_ROLE, AI_FORM_FIELD_TYPE, type AIAssistantLanguage, type AIActionCard, type AIActionStatus, type AIChatBlock, type AIChatBubble, type AIChatConversation, type AIChatConversationSummary, type AIChatForm, type AIChatFormFieldValues, type AIChatFormValues, type AIChatMessage, type AIChatModelOption, type AIChatModelSizeTier, type AIChatPrepareInput, type AIChatPrepareResult, type AIChatRating, type AIChatSendInput, type AIChatSendResult, type AIVisualChart,
} from '../types/AIAssistant.types'
import { AI_CHAT_DISPLAY, aiChatFormValueText, isValidModelId, isValidRoutePath } from '../validators/AIAssistant.validator'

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
 * The bubbles of a thread. `outcome` is the answer of the last send of this screen: when the assistant refused, the limit was reached or the role has no right for the change, the last bubble (that answer)
 * is drawn as a notice, because the stored messages carry no such flag; the last answer also gets the name and size of the model that wrote it (the stored messages do not carry it).
 */
export const toBubbles = (messages: readonly AIChatMessage[], outcome: AIChatSendResult | undefined): AIChatBubble[] => {
  const noticeIndex = outcome && (outcome.isRefused || outcome.isBlocked || outcome.isAccessDenied) ? messages.length - 1 : -1
  const answerIndex = outcome?.modelName ? messages.length - 1 : -1
  return messages.map((message, index) => ({
    key: `m${String(message.id)}`,
    messageId: message.id,
    role: message.role,
    text: message.content,
    time: bubbleTime(message.createdAt),
    isNotice: index === noticeIndex && message.role === AI_CHAT_ROLE.assistant,
    choices: message.role === AI_CHAT_ROLE.assistant ? message.choices ?? undefined : undefined,
    navigation: message.role === AI_CHAT_ROLE.assistant ? message.navigation ?? undefined : undefined,
    visuals: message.role === AI_CHAT_ROLE.assistant && message.visuals?.length ? message.visuals : undefined,
    followUps: message.role === AI_CHAT_ROLE.assistant && message.followUps?.length ? message.followUps.slice(0, AI_CHAT_DISPLAY.maxFollowUps) : undefined,
    modelCaption: index === answerIndex && message.role === AI_CHAT_ROLE.assistant && outcome?.modelName ? aiChatModelLabel(outcome.modelName, outcome.modelSizeTier) : undefined,
    rating: message.role === AI_CHAT_ROLE.assistant ? message.rating ?? null : undefined,
    isNew: message.role === AI_CHAT_ROLE.assistant && message.isNew === true,
  }))
}

/**
 * The conversation after a send: the person's message and the answer added at the end, with local ids (negative, so they never meet a stored id) and no time until the
 * conversation is read again. A new conversation (nothing cached yet) starts from this turn alone.
 */
export const appendTurn = (conversation: AIChatConversation | undefined, message: string, result: AIChatSendResult): AIChatConversation => {
  const base: AIChatConversation = conversation ?? { id: result.conversationId, accountId: 0, language: result.language, title: '', createdAt: '', lastMessageAt: '', isFavorite: false, messageCount: 0, messages: [], actions: [] }
  const lowest = base.messages.reduce((least, stored) => Math.min(least, stored.id), 0)
  // The answer takes the id the API stored it under (so it can be rated at once); an answer that was not stored (a refusal) gets a local negative id and no rating buttons
  const answerId = result.messageId ?? lowest - 2
  return {
    ...base,
    messages: [
      ...base.messages,
      { id: lowest - 1, role: AI_CHAT_ROLE.user, content: message, createdAt: '' },
      { id: answerId, role: AI_CHAT_ROLE.assistant, content: result.reply, createdAt: '', choices: result.choices ?? null, navigation: result.navigation ?? null, visuals: result.visuals ?? [], form: result.form ?? null, followUps: result.followUps ?? [], rating: null, isNew: true },
    ],
    // The card of this answer follows the local assistant message until the conversation is read again (then it follows the stored one)
    actions: result.pendingAction ? [...base.actions, { ...result.pendingAction, messageId: answerId }] : base.actions,
  }
}

/** What the cache holds for one history list: every page read so far, as the API answered it. */
export type AIChatHistoryData = InfiniteData<ApiResult<PagedResult<AIChatConversationSummary>>>

/** One history list with the star of one conversation changed (every page of it); a conversation that is not in the list changes nothing. */
export const setHistoryFavorite = (data: AIChatHistoryData | undefined, id: number, isFavorite: boolean): AIChatHistoryData | undefined =>
  data && { ...data, pages: data.pages.map((page) => ({ ...page, data: { ...page.data, items: page.data.items.map((item) => (item.id === id ? { ...item, isFavorite } : item)) } })) }

/** The line under the title of a history row: how long ago the conversation was last used and how many messages it holds. */
export const aiChatConversationMeta = (lastUsed: string, messageCount: number): string =>
  `${lastUsed} · ${String(messageCount)} ${messageCount === 1 ? 'message' : 'messages'}`

/** The conversation with the rating of one answer changed (0 takes the rating away); a message that is not in the conversation changes nothing. */
export const setMessageRating = (conversation: AIChatConversation | undefined, messageId: number, rating: AIChatRating): AIChatConversation | undefined =>
  conversation ? { ...conversation, messages: conversation.messages.map((message) => (message.id === messageId ? { ...message, rating: rating === AI_CHAT_RATING.none ? null : rating } : message)) } : conversation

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

/** A route the navigation card may open: the home page ("/", the dashboard) or one plain path of this app (letters, digits, dashes, underscores and slashes, starting with one slash), never an address, a protocol-relative path or a query. */
const PORTAL_ROUTE = /^\/(?:[A-Za-z0-9][A-Za-z0-9_\-/]*)?$/

/** One piece of an assistant message: plain text, or text the assistant marked bold with double asterisks. */
export interface AIChatTextPart {
  /** Where the piece starts in the message (a stable key). */
  start: number
  text: string
  bold: boolean
}

const BOLD_MARK = /\*\*([^*\n]+)\*\*/g

/**
 * Splits an assistant message into plain and bold pieces: only `**text**` is read (a label, a name or a key figure); every other character is shown as written, so nothing else of the model's text is
 * interpreted. A lone or unbalanced `**` stays as text.
 */
export const splitBoldText = (text: string): AIChatTextPart[] => {
  const parts: AIChatTextPart[] = []
  let last = 0
  for (const match of text.matchAll(BOLD_MARK)) {
    if (match.index > last) parts.push({ start: last, text: text.slice(last, match.index), bold: false })
    parts.push({ start: match.index, text: match[1] ?? '', bold: true })
    last = match.index + match[0].length
  }
  if (last < text.length) parts.push({ start: last, text: text.slice(last), bold: false })
  return parts
}

const HEADING_LINE = /^ {0,3}#{1,3}[ \t]+(\S.*?)[ \t]*#*[ \t]*$/
const BULLET_LINE = /^[ \t]*[-*\u2022][ \t]+(\S.*)$/
const NUMBERED_LINE = /^[ \t]*(\d{1,3})[.)][ \t]+(\S.*)$/
const CONTINUATION_LINE = /^[ \t]{2,}\S/

/** The bullet drawn before an item of a bulleted list. */
export const AI_CHAT_BULLET = '\u2022'

/**
 * Reads an assistant message as blocks, the small subset of markdown the assistant writes: a heading (`#` to `###`), a bulleted list (`-`, `*` or a bullet character), a numbered list (`1.`) and paragraphs
 * (a line break inside a paragraph is kept). Nothing else is interpreted and no markup is turned into HTML: the screen draws every block with its own components and every other character as written. A list whose items
 * are separated by a blank line stays one list; an indented line under an item continues it.
 */
export const parseAIChatBlocks = (text: string): AIChatBlock[] => {
  const blocks: AIChatBlock[] = []
  let open: 'paragraph' | 'list' | undefined
  text.split(/\r?\n/).forEach((line, index) => {
    const last = blocks.at(-1)
    if (line.trim() === '') {
      open = undefined
      return
    }
    const heading = HEADING_LINE.exec(line)
    if (heading) {
      blocks.push({ kind: 'heading', line: index, text: heading[1] ?? '' })
      open = undefined
      return
    }
    const bullet = BULLET_LINE.exec(line)
    const numbered = bullet ? null : NUMBERED_LINE.exec(line)
    if (bullet || numbered) {
      const ordered = numbered !== null
      const item = { line: index, marker: numbered ? `${numbered[1] ?? ''}.` : AI_CHAT_BULLET, text: (bullet ?? numbered)?.at(-1) ?? '' }
      if (last?.kind === 'list' && last.ordered === ordered) last.items.push(item)
      else blocks.push({ kind: 'list', line: index, ordered, items: [item] })
      open = 'list'
      return
    }
    if (open === 'list' && last?.kind === 'list' && CONTINUATION_LINE.test(line)) {
      const item = last.items.at(-1)
      if (item) item.text = `${item.text}\n${line.trim()}`
      return
    }
    if (open === 'paragraph' && last?.kind === 'paragraph') last.text = `${last.text}\n${line}`
    else blocks.push({ kind: 'paragraph', line: index, text: line })
    open = 'paragraph'
  })
  return blocks
}

/** Whether a route of a navigation card is safe to open. */
export const isPortalRoute = (route: string): boolean => PORTAL_ROUTE.test(route)

/** The menu path of a navigation card page as one line: the titles from the menu group to the page, with an arrow between them. */
export const navigationPathText = (path: readonly string[]): string => path.join(' → ')

/**
 * Whether the person can still pick an option of the choice under one bubble: only the choice of the LAST message of the thread (once any later message exists the answer was given, so the options are read only),
 * and not while a send is running or the composer is off.
 */
export const isChoiceActive = (bubbles: readonly AIChatBubble[], index: number, disabled: boolean): boolean => !disabled && index === bubbles.length - 1

/** The cards that follow no bubble of the thread (no message id, or a message that is not in the thread): they are drawn at the end. */
export const unanchoredCards = (cards: readonly AIActionCard[], bubbles: readonly AIChatBubble[]): AIActionCard[] =>
  cards.filter((card) => card.messageId === null || !bubbles.some((bubble) => bubble.messageId === card.messageId))

/** The key of the Forms pill when no form is open (nothing in the menu is ticked). */
export const AI_FORM_NO_KEY = ''

/** The id of the control of a form field: a prefix and the field name with a capital first letter (`txtAIChatFormTitle`). */
export const aiChatFormFieldId = (prefix: string, name: string): string => `${prefix}AIChatForm${name.charAt(0).toUpperCase()}${name.slice(1)}`

/** The values a form starts with: the default of the field when it has one, otherwise empty; a flag starts off unless its default is true. */
export const emptyAIChatFormValues = (form: AIChatForm): AIChatFormFieldValues =>
  Object.fromEntries(form.fields.map((field) => [field.name, field.type === AI_FORM_FIELD_TYPE.flag ? field.defaultValue === 'true' : (field.defaultValue ?? '')]))

/** The request of a prepared form: every value as text (a flag as true or false, an empty value as an empty text that the server treats as missing). */
export const toPrepareInput = (conversationId: number | undefined, form: AIChatForm, values: AIChatFormFieldValues): AIChatPrepareInput => ({
  conversationId,
  actionCode: form.code,
  values: Object.fromEntries(form.fields.map((field) => [field.name, field.type === AI_FORM_FIELD_TYPE.flag ? (values[field.name] === true ? 'true' : 'false') : aiChatFormValueText(values[field.name])])),
})

/** The answer of a prepared form as the answer of a send (the person's message is the form, the assistant's text the standard answer, and the card follows it), so the thread adds it with `appendTurn`. */
export const toFormTurn = (result: AIChatPrepareResult, language: AIAssistantLanguage): AIChatSendResult => ({
  conversationId: result.conversationId,
  reply: result.reply,
  isBlocked: false,
  isRefused: false,
  warningText: '',
  language,
  pendingAction: result.card,
})

/** The share of the longest bar of a chart that one bar fills: the bars of a chart are drawn on one scale, so a bar is as long as its value is large next to the largest. */
export const aiVisualBarMax = (chart: AIVisualChart): number => Math.max(1, ...chart.bars.map((bar) => bar.value))

const plainText = (text: string): string => splitBoldText(text).map((part) => part.text).join('')

/** The text of an assistant message as it is copied: the same words the bubble shows, without the `**` marks of its bold pieces, a bullet as "- " and a numbered item with its number, blocks separated by a blank line. */
export const aiChatCopyText = (text: string): string =>
  parseAIChatBlocks(text)
    .map((block) => (block.kind === 'list' ? block.items.map((item) => `${item.marker === AI_CHAT_BULLET ? '-' : item.marker} ${plainText(item.text)}`).join('\n') : plainText(block.text)))
    .join('\n\n')
