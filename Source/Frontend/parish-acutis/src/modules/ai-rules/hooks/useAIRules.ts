import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiRuleService } from '../services/aiRuleService'
import type { AIRuleCreateInput, AIRuleHistoryQuery, AIRuleListQuery, AIRuleRow, AIRuleStatusInput, AIRulesPackQuery, AIRuleUpdateInput } from '../types/AIRule.types'

/** Query keys of the AI rules module: one place, so a mutation invalidates exactly what it changed. */
export const aiRuleKeys = {
  all: ['ai-rules'] as const,
  list: (query: AIRuleListQuery) => ['ai-rules', 'list', query] as const,
  detail: (id: number) => ['ai-rules', 'detail', id] as const,
  history: (query: AIRuleHistoryQuery) => ['ai-rules', 'history', query] as const,
  pack: (query: AIRulesPackQuery) => ['ai-rules', 'pack', query] as const,
}

/** One page of the rules (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. */
export const useAIRuleList = (query: AIRuleListQuery) =>
  useQuery({ queryKey: aiRuleKeys.list(query), queryFn: () => aiRuleService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One rule with its messages; it runs only when a rule is chosen. */
export const useAIRule = (id: number | undefined) =>
  useQuery({ queryKey: aiRuleKeys.detail(id ?? 0), queryFn: () => aiRuleService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined })

/** One page of the history of a rule (paged on the server). */
export const useAIRuleHistory = (query: AIRuleHistoryQuery) =>
  useQuery({ queryKey: aiRuleKeys.history(query), queryFn: () => aiRuleService.history(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The rules pack of a portal (or of every portal): the exact text the chat reads. */
export const useAIRulesPack = (query: AIRulesPackQuery) =>
  useQuery({ queryKey: aiRuleKeys.pack(query), queryFn: () => aiRuleService.pack(query), select: (result) => result.data })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; every rule query refetches. */
export function useCreateAIRule() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIRuleCreateInput): Promise<ApiResult<number>> => aiRuleService.create(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiRuleKeys.all }) },
  })
}

/** An update answers with the `ApiResult` for the page's toast; every rule query refetches (the pack and the history change too). */
export function useUpdateAIRule() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIRuleUpdateInput): Promise<ApiResult<null>> => aiRuleService.update(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiRuleKeys.all }) },
  })
}

/** An activate or deactivate answers with the `ApiResult` for the page's toast; every rule query refetches. */
export function useUpdateAIRuleStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIRuleStatusInput): Promise<ApiResult<null>> => aiRuleService.updateStatus(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiRuleKeys.all }) },
  })
}

/** Every rule that matches the current search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAIRules = (query: AIRuleListQuery): Promise<AIRuleRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiRuleService.list({ ...query, pageNumber, pageSize })).data)
