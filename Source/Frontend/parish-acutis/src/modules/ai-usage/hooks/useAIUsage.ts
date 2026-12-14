import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import { aiUsageService } from '../services/aiUsageService'
import type { AIAccountChoiceQuery, AIUsageListQuery, AIUsageRow, AIUsageSummaryQuery } from '../types/AIUsage.types'

/** Query keys of the AI usage module: one place for every read. */
export const aiUsageKeys = {
  all: ['ai-usage'] as const,
  list: (query: AIUsageListQuery) => ['ai-usage', 'list', query] as const,
  summary: (query: AIUsageSummaryQuery) => ['ai-usage', 'summary', query] as const,
  accounts: (query: AIAccountChoiceQuery) => ['ai-usage', 'accounts', query] as const,
  models: ['ai-usage', 'models'] as const,
}

const DAY = 24 * 60 * 60_000

/** One page of the usage detail (paged, sorted and filtered on the server); the previous page stays while the next loads. It runs only when the range is valid. */
export const useAIUsageList = (query: AIUsageListQuery, enabled: boolean) =>
  useQuery({ queryKey: aiUsageKeys.list(query), queryFn: () => aiUsageService.usage(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One page of the usage summary with the totals; it runs only when the range is valid. */
export const useAIUsageSummary = (query: AIUsageSummaryQuery, enabled: boolean) =>
  useQuery({ queryKey: aiUsageKeys.summary(query), queryFn: () => aiUsageService.summary(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** Every usage row that matches the current range, filters and sort, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAIUsage = (query: AIUsageListQuery): Promise<AIUsageRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiUsageService.usage({ ...query, pageNumber, pageSize })).data)

/** One page of the customers that match the (debounced) typed text, for the account filter. */
export const useAIAccounts = (query: AIAccountChoiceQuery) =>
  useQuery({ queryKey: aiUsageKeys.accounts(query), queryFn: () => aiUsageService.accounts(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** Every model with its provider for the model filter: a short list that rarely changes, fetched once and kept. */
export const useAIModels = () =>
  useQuery({ queryKey: aiUsageKeys.models, queryFn: () => aiUsageService.models(), select: (result) => result.data, staleTime: DAY })
