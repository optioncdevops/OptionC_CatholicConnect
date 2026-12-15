import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiSecurityService } from '../services/aiSecurityService'
import type { AISecurityListQuery, AISecurityReviewInput, AISecurityRow, AISecuritySummaryQuery } from '../types/AISecurity.types'

/** Query keys of the AI Security module: one place, so a review refreshes the list and the summary together. */
export const aiSecurityKeys = {
  all: ['ai-security'] as const,
  list: (query: AISecurityListQuery) => ['ai-security', 'list', query] as const,
  summary: (query: AISecuritySummaryQuery) => ['ai-security', 'summary', query] as const,
}

/** One page of the blocked requests (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. */
export const useAISecurityList = (query: AISecurityListQuery) =>
  useQuery({ queryKey: aiSecurityKeys.list(query), queryFn: () => aiSecurityService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The summary of the date range and portal; the previous figures stay while the next load. */
export const useAISecuritySummary = (query: AISecuritySummaryQuery) =>
  useQuery({ queryKey: aiSecurityKeys.summary(query), queryFn: () => aiSecurityService.summary(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A review answers with the `ApiResult` for the page's toast; the list and the summary refetch. */
export function useReviewAISecurityEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AISecurityReviewInput): Promise<ApiResult<null>> => aiSecurityService.review(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiSecurityKeys.all }) },
  })
}

/** Every blocked request that matches the current search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAISecurityEvents = (query: AISecurityListQuery): Promise<AISecurityRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiSecurityService.list({ ...query, pageNumber, pageSize })).data)
