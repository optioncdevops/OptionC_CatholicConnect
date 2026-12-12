import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiCustomerService } from '../services/aiCustomerService'
import type {
  AICustomerCreateInput, AICustomerKeyAddInput, AICustomerKeySaveResult, AICustomerKeyStatusInput, AICustomerKeyTestInput, AICustomerKeyTestResult, AICustomerKeyUpdateInput, AICustomerListQuery, AICustomerPlatformKeyUpdateInput,
  AICustomerSummary, AICustomerTestMessageInput, AICustomerTestMessageResult, AICustomerUpdateInput, AICustomerUser, AICustomerUserQuery, AICustomerUserSetInput, AIModelOptionQuery, AIParishChoiceQuery,
} from '../types/AICustomer.types'
import { toKeyInput, toPlatformKeyInput } from '../utils/aiCustomerUtils'
import { AI_CUSTOMER_KEY_SOURCE } from '../validators/AICustomer.validator'

/** Query keys of the AI customer module: one place, so a mutation invalidates exactly what it changed. */
export const aiCustomerKeys = {
  all: ['ai-customers'] as const,
  list: (query: AICustomerListQuery) => ['ai-customers', 'list', query] as const,
  detail: (id: number) => ['ai-customers', 'detail', id] as const,
  providers: ['ai-customers', 'providers'] as const,
  modelOptions: (query: AIModelOptionQuery) => ['ai-customers', 'model-options', query] as const,
  platformKeys: ['ai-customers', 'platform-keys'] as const,
  providerModels: (providerId: number) => ['ai-customers', 'provider-models', providerId] as const,
  accountKeys: (id: number) => ['ai-customers', 'account-keys', id] as const,
  dioceses: ['ai-customers', 'dioceses'] as const,
  parishes: (query: AIParishChoiceQuery) => ['ai-customers', 'parishes', query] as const,
  users: (query: AICustomerUserQuery) => ['ai-customers', 'users', query] as const,
  allowed: (id: number) => ['ai-customers', 'allowed', id] as const,
}

const DAY = 24 * 60 * 60_000

/** One page of the AI customers (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. */
export const useAICustomerList = (query: AICustomerListQuery) =>
  useQuery({ queryKey: aiCustomerKeys.list(query), queryFn: () => aiCustomerService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One AI customer for the edit form and the users page (runs only when an id is given). */
export const useAICustomer = (id: number | undefined) =>
  useQuery({ queryKey: aiCustomerKeys.detail(id ?? 0), queryFn: () => aiCustomerService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The active AI providers of the key and consent selects: a short list that rarely changes, kept for a day but read again each time the form opens (a provider may have been added on the AI Providers screen). */
export const useAIProviders = (enabled = true) =>
  useQuery({ queryKey: aiCustomerKeys.providers, queryFn: () => aiCustomerService.providers(), select: (result) => result.data, staleTime: DAY, refetchOnMount: 'always', enabled })

/** The platform keys a customer may be pointed at (may be empty); read again each time the form opens (a key may have been added on the AI Keys screen). */
export const useAIPlatformKeys = (enabled = true) =>
  useQuery({ queryKey: aiCustomerKeys.platformKeys, queryFn: () => aiCustomerService.platformKeys(), select: (result) => result.data, staleTime: DAY, refetchOnMount: 'always', enabled })

/** The active models of the providers of the keys of the table for the Models select; it runs only when the table has a key (`enabled`). A short list, so it is not paged. */
export const useAIAccountModelOptions = (query: AIModelOptionQuery, enabled: boolean) =>
  useQuery({ queryKey: aiCustomerKeys.modelOptions(query), queryFn: () => aiCustomerService.modelOptions(query), select: (result) => result.data, enabled })

/** The models of one provider for the Models select of the key dialogs; it runs only when a provider is chosen (`providerId` above 0). A short list, so it is not paged. */
export const useAIProviderModels = (providerId: number) =>
  useQuery({ queryKey: aiCustomerKeys.providerModels(providerId), queryFn: () => aiCustomerService.providerModels(providerId), select: (result) => result.data, enabled: providerId > 0 })

/** The dioceses of the diocese select and filter, fetched once and kept. */
export const useAIDioceses = (enabled = true) =>
  useQuery({ queryKey: aiCustomerKeys.dioceses, queryFn: () => aiCustomerService.dioceses(), select: (result) => result.data, staleTime: DAY, enabled })

/** One page of the parishes of a diocese that match the (debounced) typed text, for the parish select (it runs only when a diocese is chosen). */
export const useAIParishes = (query: AIParishChoiceQuery, enabled: boolean) =>
  useQuery({ queryKey: aiCustomerKeys.parishes(query), queryFn: () => aiCustomerService.parishes(query), select: (result) => result.data.items, placeholderData: keepPreviousData, enabled })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateAICustomer() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerCreateInput): Promise<ApiResult<number>> => aiCustomerService.create(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists and the detail refetch. */
export function useUpdateAICustomer() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerUpdateInput): Promise<ApiResult<null>> => aiCustomerService.update(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** The keys of one customer for the keys table (runs only when an id is given); a short list, not paged. */
export const useAIAccountKeys = (accountId: number | undefined) =>
  useQuery({ queryKey: aiCustomerKeys.accountKeys(accountId ?? 0), queryFn: () => aiCustomerService.accountKeys(accountId ?? 0), select: (result) => result.data, enabled: Boolean(accountId) })

/**
 * Adds a key to a saved customer: an own key is saved (write-only, encrypted by the API) and a platform key is linked. The key table, the model options and the detail refetch. The key is never put in
 * the cache: only the answer is. The same call serves the Edit page (at once) and the Add page (after the customer is saved, one key after another).
 */
export function useAddAICustomerKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ accountId, key }: AICustomerKeyAddInput): Promise<ApiResult<AICustomerKeySaveResult | null>> =>
      key.source === AI_CUSTOMER_KEY_SOURCE.own ? aiCustomerService.saveKey(toKeyInput(accountId, key)) : aiCustomerService.addPlatformKey(toPlatformKeyInput(accountId, key)),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** Replaces the token limit and models of a key; the key table, the model options and the detail refetch. */
export function useUpdateAICustomerKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerKeyUpdateInput): Promise<ApiResult<null>> => aiCustomerService.updateKey(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** Switches a platform key on or off for the customer; the key table, the model options and the detail refetch. */
export function useUpdateAIAccountPlatformKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerPlatformKeyUpdateInput): Promise<ApiResult<null>> => aiCustomerService.updatePlatformKey(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** Enables or disables an own key; the key table, the model options and the detail refetch. */
export function useUpdateAICustomerKeyStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerKeyStatusInput): Promise<ApiResult<null>> => aiCustomerService.updateKeyStatus(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** Tests an own key (the answer carries the result for a refused key and a busy provider too); the key table refetches because the test sets the key's status. */
export function useTestAICustomerKey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerKeyTestInput): Promise<ApiResult<AICustomerKeyTestResult>> => aiCustomerService.testKey(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** The candidate users of a customer (paged on the server); the previous page stays while the next loads. */
export const useAICustomerUsers = (query: AICustomerUserQuery) =>
  useQuery({ queryKey: aiCustomerKeys.users(query), queryFn: () => aiCustomerService.users(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled: query.accountId > 0 })

/** The ids of every user the server has allowed for the customer (all pages, 100 rows at a time): the starting point of a replace of the allowed set. */
export const useAllowedUserIds = (accountId: number) =>
  useQuery({
    queryKey: aiCustomerKeys.allowed(accountId),
    queryFn: (): Promise<AICustomerUser[]> =>
      fetchAllPages(async (pageNumber, pageSize) => (await aiCustomerService.users({ accountId, pageNumber, pageSize, onlyAllowed: true })).data),
    select: (users) => users.map((user) => user.userId),
    enabled: accountId > 0,
  })

/** The replace of the allowed users answers with the `ApiResult` for the page's toast; the lists (allowed counts) and the users refetch. */
export function useSaveAICustomerUsers() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerUserSetInput): Promise<ApiResult<null>> => aiCustomerService.saveUsers(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}

/** Every AI customer that matches the current search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAICustomers = (query: AICustomerListQuery): Promise<AICustomerSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiCustomerService.list({ ...query, pageNumber, pageSize })).data)

/** The Send Test Message action answers with the `ApiResult` (the reply and the token figures); the lists refetch because the call is recorded as usage of the customer. A refusal (422, 503, 404) is thrown for the dialog's error. */
export function useSendAICustomerTestMessage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AICustomerTestMessageInput): Promise<ApiResult<AICustomerTestMessageResult>> => aiCustomerService.sendTestMessage(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiCustomerKeys.all }) },
  })
}
