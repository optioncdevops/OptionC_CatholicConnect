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

/** The rating a person gives an answer (`SaveAIChatFeedback`): 1 helpful, 2 not helpful, 0 takes the rating away. */
export const AI_CHAT_RATING = Object.freeze({ none: 0, helpful: 1, notHelpful: 2 } as const)

export type AIChatRating = (typeof AI_CHAT_RATING)[keyof typeof AI_CHAT_RATING]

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

/** A button of a navigation card that opens another page of the portal (`AINavigationLinkResult`): the title of the page and its route inside this app. */
export interface AINavigationLink {
  label: string
  route: string
}

/** One page of a navigation card (`AINavigationPageResult`): the title, the menu path from the menu group to the page, the route and the add buttons the role may use. All of it comes from the portal menu catalog, never from the model. */
export interface AINavigationPage {
  title: string
  path: string[]
  route: string
  links: AINavigationLink[]
  /** The values the chat read from a table the person pasted, to open an add page with its form already filled (`AINavigationPrefillResult`); missing or null on every other page. */
  prefill?: AINavigationPrefill | null
}

/** One pasted record for an add form: the name shown on the card, the values by form field name (never a password) and the labels of the required fields the table left empty. */
export interface AINavigationPrefill {
  subject: string
  values: Record<string, string>
  missing: string[]
}

/** The pages of the portal menu a reply names and the role may open (`AINavigationCardResult`). It is stored with the message, so a refresh shows it again. */
export interface AINavigationCard {
  pages: AINavigationPage[]
}

/** One headline figure of a visual card (`AIVisualKpiResult`): a label, a whole number and a short note such as the period (empty when none). */
export interface AIVisualKpi {
  label: string
  value: number
  hint: string
}

/** One bar of a chart of a visual card (`AIVisualBarResult`). */
export interface AIVisualBar {
  label: string
  value: number
}

/** A bar chart of figures that share one scale, largest first (`AIVisualChartResult`). */
export interface AIVisualChart {
  title: string
  bars: AIVisualBar[]
}

/**
 * The figures a data answer shows as cards and charts (`AIVisualCardResult`). The server builds them from the rows a tool read for this person's role, never from the assistant's words, so every number is the portal's own.
 * It is stored with the message, so a refresh shows it again.
 */
export interface AIVisualCard {
  title: string
  kpis: AIVisualKpi[]
  charts: AIVisualChart[]
  /** Where the figures come from (the portal page, for example `Diocese Dashboard`); nothing or null when the server names no source (an older stored message). */
  source?: string | null
  /** Zero to three short sentences about the figures, written by the server from the same rows; empty for a card of one or two figures and missing in an older stored message. */
  observations?: string[]
}

/** One message of a conversation as the API stores it. `choices` is the choice the assistant offered with this message (an assistant message only), or null. `navigation` and `visuals` are the cards the answer carried, `form` the form it opened (the API stores them with the message). */
export interface AIChatMessage {
  id: number
  role: AIChatRole
  content: string
  createdAt: string
  choices?: AIChoiceSet | null
  navigation?: AINavigationCard | null
  /** The figure cards of the answer (stored with the message, so a refresh shows them again). */
  visuals?: AIVisualCard[]
  /** The form the answer opened (stored with the message); the panel shows it under the last message while it is waiting. */
  form?: AIChatForm | null
  /** Zero to three questions the person may ask next (an assistant message only; stored with the message, missing in an older one). */
  followUps?: string[]
  /** The person's own rating of this answer (1 helpful, 2 not helpful); null or missing when it is not rated. */
  rating?: AIChatRating | null
  /** Set only by the screen on the answer that has just arrived (never by the API): the answer is revealed in steps once. */
  isNew?: boolean
}

/** One row of the conversation history (`GetAIChatConversationList`), newest first. */
export interface AIChatConversationSummary {
  id: number
  accountId: number
  language: AIAssistantLanguage
  title: string
  createdAt: string
  lastMessageAt: string
  /** The person starred this conversation: it is listed first and drawn with a filled star. */
  isFavorite: boolean
  /** How many messages the conversation holds (the person's and the assistant's). */
  messageCount: number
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

/** The page of the history list: the paging and an optional search (a part of the conversation title, read on the server); the list is always newest first. */
export type AIChatConversationQuery = Pick<PageQuery, 'pageNumber' | 'pageSize' | 'search'> & {
  /** True lists only the starred conversations (the search still applies); left out lists all. */
  favoritesOnly?: boolean
}

/** The request of `SetAIChatConversationFavorite`: star (true) or unstar (false) one of the person's conversations. */
export interface AIChatFavoriteInput {
  id: number
  isFavorite: boolean
}

/** The filter of the History tab: every conversation, or only the starred ones. */
export type AIChatHistoryFilter = 'all' | 'favorites'

/** The request of `RenameAIChatConversation`: the new title (1 to 200 characters, no control character). */
export interface AIChatRenameInput {
  id: number
  title: string
}

/** The request of `ArchiveAIChatConversation`: the conversation leaves the person's history (the API keeps it). */
export interface AIChatArchiveInput {
  id: number
}

/** The request of `SaveAIChatFeedback`: the person's rating of one answer and, for a not helpful one, an optional reason (at most 300 characters). */
export interface AIChatFeedbackInput {
  messageId: number
  rating: AIChatRating
  comment?: string
}

/** The value of the rename form. */
export interface AIChatRenameFormValues {
  title: string
}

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
  /** The role has no Read/Write right for the change the user asked for: the reply is the access notice (the page and whom to ask) and is shown as a notice. Optional so an older API answer still types. */
  isAccessDenied?: boolean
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
  /** The pages of the portal menu this answer names and the role may open, with the menu path and buttons; null for any other answer. */
  navigation?: AINavigationCard | null
  /** The figure cards and charts built from the data this answer used; empty or missing for any other answer. */
  visuals?: AIVisualCard[]
  /** The form to show under this answer (a box for each field, then the approval card): the person asked to add something that has a form, or the assistant needs values only a form collects; null for any other answer. */
  form?: AIChatForm | null
  /** Zero to three follow-up questions in the chat language, each about data the person's role may read; empty or missing for any other answer. */
  followUps?: string[]
  /** The id of the stored answer, so it can be rated at once; null or missing for an answer that was not stored (a refusal). */
  messageId?: number | null
}

/** The value of the composer form. */
export interface AIChatFormValues {
  message: string
}

/** One item of a list in an assistant message: its marker as written ("•" for a bullet, "1." for a numbered item) and its text (the bold marks are read when it is drawn). */
export interface AIChatListItem {
  /** The line of the message the item starts at (a stable key). */
  line: number
  marker: string
  text: string
}

/** One block of an assistant message: a paragraph, a heading (drawn as a bold line) or a list. `line` is the line the block starts at (a stable key). */
export type AIChatBlock =
  | { kind: 'paragraph'; line: number; text: string }
  | { kind: 'heading'; line: number; text: string }
  | { kind: 'list'; line: number; ordered: boolean; items: AIChatListItem[] }

/** What a send needs: the request and, when the person may stop the wait, the signal that cancels the call. */
export interface AIChatSendRequest {
  input: AIChatSendInput
  signal?: AbortSignal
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
  /** The navigation card of this assistant message, if any: drawn under the bubble (stored with the message). */
  navigation?: AINavigationCard
  /** The figure cards of this assistant message, if any: drawn under the bubble (stored with the message). */
  visuals?: AIVisualCard[]
  /** The follow-up questions of this assistant message, if any: drawn under the thread only while this is the last message. */
  followUps?: string[]
  /** The model that wrote this answer (its name and size), known only for the last answer of this screen; shown beside the assistant's name. */
  modelCaption?: string
  /** The person's own rating of this answer; absent when it is not rated. */
  rating?: AIChatRating | null
  /** The answer has just arrived on this screen (it is revealed in steps once). */
  isNew?: boolean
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

/** The kinds of a field of an in-chat form (`AIActionFieldType`): the control and the rule follow the kind. */
export const AI_FORM_FIELD_TYPE = Object.freeze({ text: 1, number: 2, flag: 3, date: 4, choice: 5 } as const)

/** One field of an in-chat form (`AIActionFormFieldResult`), as the API sends it: the label, the kind and the limits the control and the preview rule need. The server checks every value again. */
export interface AIChatFormField {
  name: string
  label: string
  type: number
  required: boolean
  maxLength: number
  multiLine: boolean
  patternHint: string | null
  min: number
  max: number
  notInFuture: boolean
  /** The labels of a choice field in order; the label is what is sent back. */
  options: string[]
  trueLabel: string
  falseLabel: string
  defaultValue: string | null
}

/** One form the person's role may fill in (`AIActionFormResult`): a create or add of the portal, for example a new announcement. */
export interface AIChatForm {
  code: string
  title: string
  /** The portal page where the same change is made by hand. */
  pageTitle: string
  fields: AIChatFormField[]
}


/** One value of a form the API could not use: the field (empty for a problem of the whole form) and a sentence. */
export interface AIChatFieldError {
  field: string
  message: string
}

/** The body of `PrepareAIChatAction`: the conversation (none starts a new one), the form and its values as text (a flag as true or false, a date as yyyy-MM-dd, a choice as its label). */
export interface AIChatPrepareInput {
  conversationId?: number
  actionCode: string
  values: Record<string, string>
}

/** The answer of `PrepareAIChatAction`: the approval card, or the values that cannot be used (no card). */
export interface AIChatPrepareResult {
  conversationId: number
  /** How the filled form is recorded in the conversation (the title of the form only). */
  userText: string
  /** The assistant's standard answer that goes with the card. */
  reply: string
  card: AIActionCard | null
  errors: AIChatFieldError[]
}

/** What a form holds while it is filled in: text, a number (a number field), a date as text and a flag. */
export type AIChatFormFieldValues = Record<string, string | number | boolean | undefined>
