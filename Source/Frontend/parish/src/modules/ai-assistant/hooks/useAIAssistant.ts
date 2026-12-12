import { keepPreviousData, useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { aiAssistantService, aiChatService } from '../services/aiAssistantService'
import type { AIActionCard, AIActionDecisionInput, AIAssistantLanguage, AIChatConversation, AIChatPrepareInput, AIChatPrepareResult, AIChatSendInput, AIChatSendResult } from '../types/AIAssistant.types'
import { appendTurn, replaceCard, toFormTurn } from '../utils/aiAssistantUtils'
import { AI_CHAT_PAGING } from '../validators/AIAssistant.validator'

/** The status answer changes only when the AI customer's settings change, so it is kept for five minutes. */
const STATUS_STALE_MS = 300_000

/** A conversation read from the server is trusted for a minute: a send updates the cached copy itself. */
const CONVERSATION_STALE_MS = 60_000

/** Query keys of the AI Assistant module: one place. The status key holds the user and the role, so a role switch asks again. */
export const aiAssistantKeys = {
  all: ['ai-assistant'] as const,
  status: (userId: string | undefined, roleId: number | undefined) => ['ai-assistant', 'status', userId, roleId] as const,
  history: ['ai-assistant', 'history'] as const,
  models: (userId: string | undefined, roleId: number | undefined) => ['ai-assistant', 'models', userId, roleId] as const,
  conversation: (id: number | undefined) => ['ai-assistant', 'conversation', id] as const,
}

/** Whether the AI Assistant is enabled for the signed-in user, asked once per five minutes and only while signed in; a failure gives no data and no retry (the icon stays hidden, nothing is shown). */
export const useAIAssistantStatus = () => {
  const token = useSession((state) => state.token)
  const user = useSession((state) => state.user)
  return useQuery({
    queryKey: aiAssistantKeys.status(user?.id, user?.roleId),
    queryFn: aiAssistantService.status,
    select: (result) => result.data,
    enabled: token !== null,
    staleTime: STATUS_STALE_MS,
    retry: false,
  })
}

/** The models the signed-in person may chat with, read when the panel opens (a role switch asks again). A failure gives no data and no retry: the panel then shows no model select and sends no model. */
export const useAIChatModels = () => {
  const user = useSession((state) => state.user)
  return useQuery({
    queryKey: aiAssistantKeys.models(user?.id, user?.roleId),
    queryFn: aiChatService.models,
    select: (result) => result.data,
    staleTime: STATUS_STALE_MS,
    retry: false,
  })
}

/** The history of the signed-in user, newest first, read a small page at a time (`fetchNextPage` adds the next page); `data` is every row loaded so far. */
export const useAIChatHistory = () =>
  useInfiniteQuery({
    queryKey: aiAssistantKeys.history,
    queryFn: ({ pageParam }) => aiChatService.list({ pageNumber: pageParam, pageSize: AI_CHAT_PAGING.historyPageSize }),
    initialPageParam: 1,
    getNextPageParam: (last) => (last.data.pageNumber * last.data.pageSize < last.data.totalCount ? last.data.pageNumber + 1 : undefined),
    select: (pages) => pages.pages.flatMap((page) => page.data.items),
    placeholderData: keepPreviousData,
  })

/** One conversation with its latest messages; nothing is asked while `id` is undefined (a new chat). The cache holds the conversation itself (a send adds its turn to it). */
export const useAIChatConversation = (id: number | undefined) =>
  useQuery({
    queryKey: aiAssistantKeys.conversation(id),
    queryFn: async (): Promise<AIChatConversation> => (await aiChatService.get(id ?? 0)).data,
    enabled: id !== undefined,
    staleTime: CONVERSATION_STALE_MS,
  })

/** Sends one message. On success the turn is added to the cached conversation (so the thread does not flicker) and the history is read again. */
export function useSendAIChatMessage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIChatSendInput): Promise<ApiResult<AIChatSendResult>> => aiChatService.send(input),
    onSuccess: (result, input) => {
      client.setQueryData<AIChatConversation>(aiAssistantKeys.conversation(result.data.conversationId), (stored) => appendTurn(stored, input.message, result.data))
      return client.invalidateQueries({ queryKey: aiAssistantKeys.history })
    },
  })
}

/**
 * Prepares a form the person filled in. When the API accepts it the turn (the form, the standard answer and the approval card) is added to the cached conversation and the history is read again; when it refuses
 * some values the answer carries them in `errors` and nothing is added.
 */
export function usePrepareAIChatAction(language: AIAssistantLanguage) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIChatPrepareInput): Promise<ApiResult<AIChatPrepareResult>> => aiChatService.prepare(input),
    onSuccess: (result) => {
      if (!result.data.card) return undefined
      client.setQueryData<AIChatConversation>(aiAssistantKeys.conversation(result.data.conversationId), (stored) => appendTurn(stored, result.data.userText, toFormTurn(result.data, stored?.language ?? language)))
      return client.invalidateQueries({ queryKey: aiAssistantKeys.history })
    },
  })
}

/**
 * Approves or rejects an approval card of the open conversation. On success the card in the cache takes the answer's card (so its buttons go and its outcome shows at once), and the conversation (which now holds the message
 * that records the outcome) and the history are read again. The answer is the portal's own status and message, for the toast.
 */
export function useDecideAIChatAction(conversationId: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, decision }: AIActionDecisionInput): Promise<ApiResult<AIActionCard | null>> => aiChatService.decide(id, decision),
    onSuccess: (result) => {
      if (conversationId === undefined) return undefined
      const card = result.data
      if (card) client.setQueryData<AIChatConversation>(aiAssistantKeys.conversation(conversationId), (stored) => replaceCard(stored, card))
      return Promise.all([client.invalidateQueries({ queryKey: aiAssistantKeys.conversation(conversationId) }), client.invalidateQueries({ queryKey: aiAssistantKeys.history })])
    },
  })
}
