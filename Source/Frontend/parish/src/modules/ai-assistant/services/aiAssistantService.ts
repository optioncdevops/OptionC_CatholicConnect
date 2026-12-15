import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { ApiError, httpClient } from '@app/config/httpClient'
import type { AIActionCard, AIActionDecision, AIAssistantStatus, AIChatConversation, AIChatConversationQuery, AIChatConversationSummary, AIChatModelOption, AIChatArchiveInput, AIChatFavoriteInput, AIChatFeedbackInput, AIChatPrepareInput, AIChatRenameInput, AIChatSendRequest, AIChatPrepareResult, AIChatSendResult } from '../types/AIAssistant.types'

const route = (action: string) => apiPath('aiAssistant', 'AIAssistant', action)
const chatRoute = (action: string) => apiPath('aiAssistant', 'AIChat', action)

/** The provider can take a while to answer a question, so a send waits longer than the client's default (30 s). */
const SEND_TIMEOUT_MS = 60_000

/** An approval waits for the portal to answer (up to its own timeout, 60 s at most), so it waits longer than a send. */
const DECIDE_TIMEOUT_MS = 90_000

const UNAUTHORIZED = 401

/**
 * AI Assistant (AI Assistant API, `AIAssistantController`, any signed-in portal user). The diocese or parish is never sent: the API takes it from the token.
 * The status call is optional for the page, so a refused or failed answer must stay silent: it neither signs the user out (`skipAuthRedirect`) nor retries (`skipRetry`).
 */
export const aiAssistantService = {
  status: async (): Promise<ApiResult<AIAssistantStatus>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIAssistantStatus>>(route('GetAIAssistantStatus'), { skipAuthRedirect: true, skipRetry: true })),
}

/**
 * AI chat (AI Assistant API, `AIChatController`, portal token only). The user, diocese or parish is never sent: the API takes them from the token. A send that fails
 * (503 the provider cannot answer, 403 not available, 404 conversation not found, 400 invalid, 422 the chosen model is not available) throws an `ApiError` whose message is the API's text.
 */
export const aiChatService = {
  /**
   * Sends one message; without `conversationId` the API starts a new conversation. A blocked or refused message answers 200 (flags in the data). The `signal` lets the person stop waiting: the call is canceled
   * in the browser (the server may still finish the answer, which then shows when the conversation is read again).
   */
  send: async ({ input, signal }: AIChatSendRequest): Promise<ApiResult<AIChatSendResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<AIChatSendResult>>(chatRoute('SendAIChatMessage'), input, { timeout: SEND_TIMEOUT_MS, skipRetry: true, signal })),

  /** The models the person may chat with (one entry when the diocese or parish allows one). Optional for the panel, so a failure stays silent: no sign-out and no retry. */
  models: async (): Promise<ApiResult<AIChatModelOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIChatModelOption[]>>(chatRoute('GetAIChatModelList'), { skipAuthRedirect: true, skipRetry: true })),

  /**
   * Checks a filled form and stores the change as an approval card (nothing is saved until the card is approved). A value that cannot be used answers 200 with `errors` and no card. A role with no right on the page
   * answers 403 with the notice to ask for access (the message of the error). Never retried: it stores a card.
   */
  prepare: async (input: AIChatPrepareInput): Promise<ApiResult<AIChatPrepareResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<AIChatPrepareResult>>(chatRoute('PrepareAIChatAction'), input, { skipRetry: true })),

  /** One page of the history of the signed-in user, newest first; paged and searched (a part of the title) on the server (rule F-14). */
  list: async (query: AIChatConversationQuery): Promise<ApiResult<PagedResult<AIChatConversationSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIChatConversationSummary>>>(chatRoute('GetAIChatConversationList'), { params: query })),

  /** Renames one of the person's conversations (404 when it is not theirs). Never retried. */
  rename: async (input: AIChatRenameInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(chatRoute('RenameAIChatConversation'), input, { skipRetry: true })),

  /** Removes one of the person's conversations from their history (404 when it is not theirs). Never retried. */
  archive: async (input: AIChatArchiveInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(chatRoute('ArchiveAIChatConversation'), input, { skipRetry: true })),

  /** Stars or unstars one of the person's conversations (404 when it is not theirs). Never retried. */
  favorite: async (input: AIChatFavoriteInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(chatRoute('SetAIChatConversationFavorite'), input, { skipRetry: true })),

  /** Saves the person's rating of one answer (1 helpful, 2 not helpful, 0 takes it away) with an optional reason; 404 when the answer is not theirs. Never retried. */
  feedback: async (input: AIChatFeedbackInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(chatRoute('SaveAIChatFeedback'), input, { skipRetry: true })),

  /** One conversation with its latest 50 messages, oldest first. */
  get: async (id: number): Promise<ApiResult<AIChatConversation>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIChatConversation>>(chatRoute('GetAIChatConversationById'), { params: { id } })),

  /**
   * Approves or rejects an approval card. Approve sends the prepared change to the portal API with the person's own sign-in, so the portal checks the rights as on its own screen; the status and message of the answer are the
   * portal's, unchanged. A refusal (403, 409, 422, 503) still carries the card in its body: it is returned as a result with that status and message (so the toast takes its type from the status, rule F-11) and the card shows the
   * outcome. A 401 is never turned into a result: it signs the person out as everywhere. Nothing else is retried: a change must never be sent twice.
   */
  decide: async (id: number, decision: AIActionDecision): Promise<ApiResult<AIActionCard | null>> => {
    try {
      return unwrapEnvelope(await httpClient.post<ApiResponse<AIActionCard | null>>(chatRoute(decision === 'approve' ? 'ApproveAIChatAction' : 'RejectAIChatAction'), { id }, { timeout: DECIDE_TIMEOUT_MS, skipRetry: true }))
    } catch (e) {
      if (!(e instanceof ApiError) || e.status === UNAUTHORIZED) throw e
      const body = e.body as Partial<ApiResponse<AIActionCard | null>> | undefined
      if (typeof body?.statusCode !== 'number' || typeof body.statusMessage !== 'string') throw e
      return { data: body.resultData ?? null, statusCode: body.statusCode, statusMessage: body.statusMessage }
    }
  },
}
