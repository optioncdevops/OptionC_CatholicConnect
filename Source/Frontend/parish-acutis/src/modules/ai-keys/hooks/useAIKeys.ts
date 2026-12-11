import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiKeyService } from '../services/aiKeyService'
import type { AIKeyAccountChoiceQuery, AIKeyListQuery, AIKeyRow, AIKeyStatusInput, AIKeyTestInput, AIKeyTestResult, AIKeyUpdateInput, AIPlatformKeyInput } from '../types/AIKey.types'

/** Query keys of the AI keys module: one place, so a mutation invalidates exactly what it changed. */
export const aiKeyKeys = {
  all: ['ai-keys'] as const,
  list: (query: AIKeyListQuery) => ['ai-keys', 'list', query] as const,
  providers: ['ai-keys', 'providers'] as const,
  providerModels: (providerId: number) => ['ai-keys', 'provider-models', providerId] as const,
  accounts: (query: AIKeyAccountChoiceQuery) => ['ai-keys', 'accounts', query] as const,
}

const DAY = 24 * 60 * 60_000

/** One page of the keys (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. */
export const useAIKeyList = (query: AIKeyListQuery) =>
  useQuery({ queryKey: aiKeyKeys.list(query), queryFn: () => aiKeyService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A platform key add answers with the `ApiResult` (and the new id) for the page's toast; the key list refetches. The key is never put in the cache: only the answer is. */
export function useAddAIPlatformKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIPlatformKeyInput): Promise<ApiResult<number>> => aiKeyService.addPlatformKey(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiKeyKeys.all }) },
  })
}

/** A limit and models change answers with the `ApiResult` for the page's toast; the list refetches. */
export function useUpdateAIKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIKeyUpdateInput): Promise<ApiResult<null>> => aiKeyService.updateKey(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiKeyKeys.all }) },
  })
}

/** A status change answers with the `ApiResult` for the page's toast; the list refetches. */
export function useUpdateAIKeyStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIKeyStatusInput): Promise<ApiResult<null>> => aiKeyService.updateStatus(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiKeyKeys.all }) },
  })
}

/** A connection test answers with the `ApiResult` (the result and the API's message, also for a refused key or a busy provider); the list refetches because the status and Last Validated change. */
export function useTestAIKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIKeyTestInput): Promise<ApiResult<AIKeyTestResult>> => aiKeyService.testKey(input),
    onSettled: async () => { await client.invalidateQueries({ queryKey: aiKeyKeys.all }) },
  })
}

/** The active AI providers of the provider filter and of the add platform key dialog: a short list that rarely changes, kept for a day but read again each time the screen opens (a provider may have been added on the AI Providers screen). */
export const useAIKeyProviders = () =>
  useQuery({ queryKey: aiKeyKeys.providers, queryFn: () => aiKeyService.providers(), select: (result) => result.data, staleTime: DAY, refetchOnMount: 'always' })

/** The models of one provider for the Models select of the key dialogs; it runs only when a provider is chosen (`providerId` above 0). A short list, so it is not paged. */
export const useAIKeyProviderModels = (providerId: number) =>
  useQuery({ queryKey: aiKeyKeys.providerModels(providerId), queryFn: () => aiKeyService.providerModels(providerId), select: (result) => result.data, enabled: providerId > 0 })

/** One page of the customers that match the (debounced) typed text, for the customer filter. */
export const useAIKeyAccounts = (query: AIKeyAccountChoiceQuery) =>
  useQuery({ queryKey: aiKeyKeys.accounts(query), queryFn: () => aiKeyService.accounts(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** Every key that matches the current search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAIKeys = (query: AIKeyListQuery): Promise<AIKeyRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiKeyService.list({ ...query, pageNumber, pageSize })).data)
