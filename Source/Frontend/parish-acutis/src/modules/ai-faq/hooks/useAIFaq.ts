import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiFaqService, aiQuestionService } from '../services/aiFaqService'
import type {
  AIFaqCreateInput, AIFaqListQuery, AIFaqRow, AIFaqStatusInput, AIFaqUpdateInput, AIQuestionDismissInput, AIQuestionIdInput, AIQuestionListQuery, AIQuestionRow,
} from '../types/AIFaq.types'

/** Query keys of the AI FAQ module: one place, so a mutation invalidates exactly what it changed. */
export const aiFaqKeys = {
  all: ['ai-faq'] as const,
  list: (query: AIFaqListQuery) => ['ai-faq', 'list', query] as const,
  detail: (id: number) => ['ai-faq', 'detail', id] as const,
}

/** Query keys of the top questions: a FAQ change refreshes them too (an entry made from a question marks it). */
export const aiQuestionKeys = {
  all: ['ai-questions'] as const,
  list: (query: AIQuestionListQuery) => ['ai-questions', 'list', query] as const,
  detail: (id: number) => ['ai-questions', 'detail', id] as const,
}

/** One page of the FAQ entries (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. */
export const useAIFaqList = (query: AIFaqListQuery) =>
  useQuery({ queryKey: aiFaqKeys.list(query), queryFn: () => aiFaqService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One entry with its answer and phrasings; it runs only when an entry is chosen. */
export const useAIFaq = (id: number | undefined) =>
  useQuery({ queryKey: aiFaqKeys.detail(id ?? 0), queryFn: () => aiFaqService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; every FAQ query refetches. */
export function useCreateAIFaq() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIFaqCreateInput): Promise<ApiResult<number>> => aiFaqService.create(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiFaqKeys.all }) },
  })
}

/** An update answers with the `ApiResult` for the page's toast; every FAQ query refetches. */
export function useUpdateAIFaq() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIFaqUpdateInput): Promise<ApiResult<null>> => aiFaqService.update(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiFaqKeys.all }) },
  })
}

/** A status change answers with the `ApiResult` for the page's toast; every FAQ query refetches. */
export function useUpdateAIFaqStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIFaqStatusInput): Promise<ApiResult<null>> => aiFaqService.updateStatus(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiFaqKeys.all }) },
  })
}

/** Every entry that matches the current search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAIFaqs = (query: AIFaqListQuery): Promise<AIFaqRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiFaqService.list({ ...query, pageNumber, pageSize })).data)

/** One page of the most asked questions (paged and sorted on the server); the previous page stays while the next loads. */
export const useAIQuestionList = (query: AIQuestionListQuery) =>
  useQuery({ queryKey: aiQuestionKeys.list(query), queryFn: () => aiQuestionService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One question with its sample answer; it runs only when a question is chosen. */
export const useAIQuestion = (id: number | undefined) =>
  useQuery({ queryKey: aiQuestionKeys.detail(id ?? 0), queryFn: () => aiQuestionService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined })

/** A make-FAQ call answers with the `ApiResult` (the data is the new entry id) for the page's toast; the questions and the FAQ entries refetch. */
export function usePromoteAIQuestion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIQuestionIdInput): Promise<ApiResult<number>> => aiQuestionService.promote(input),
    onSuccess: async () => { await Promise.all([client.invalidateQueries({ queryKey: aiQuestionKeys.all }), client.invalidateQueries({ queryKey: aiFaqKeys.all })]) },
  })
}

/** A dismiss or restore answers with the `ApiResult` for the page's toast; the questions refetch. */
export function useDismissAIQuestion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AIQuestionDismissInput): Promise<ApiResult<null>> => aiQuestionService.dismiss(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: aiQuestionKeys.all }) },
  })
}

/** Every question that matches the current search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAIQuestions = (query: AIQuestionListQuery): Promise<AIQuestionRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiQuestionService.list({ ...query, pageNumber, pageSize })).data)
