import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import { aiFeedbackService } from '../services/aiFeedbackService'
import type { AIFeedbackListQuery, AIFeedbackQuestionListQuery, AIFeedbackQuestionRow, AIFeedbackRow, AIFeedbackSummaryQuery } from '../types/AIFeedback.types'

/** Query keys of the AI Feedback module: one place for every read. */
export const aiFeedbackKeys = {
  all: ['ai-feedback'] as const,
  summary: (query: AIFeedbackSummaryQuery) => ['ai-feedback', 'summary', query] as const,
  list: (query: AIFeedbackListQuery) => ['ai-feedback', 'list', query] as const,
  questions: (query: AIFeedbackQuestionListQuery) => ['ai-feedback', 'questions', query] as const,
}

/** The summary of the date range, customer type and portal; the previous figures stay while the next load. It runs only when the range is valid. */
export const useAIFeedbackSummary = (query: AIFeedbackSummaryQuery, enabled: boolean) =>
  useQuery({ queryKey: aiFeedbackKeys.summary(query), queryFn: () => aiFeedbackService.summary(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One page of the ratings (paged, sorted, searched and filtered on the server); the previous page stays while the next loads. It runs only when the range is valid and its tab is open. */
export const useAIFeedbackList = (query: AIFeedbackListQuery, enabled: boolean) =>
  useQuery({ queryKey: aiFeedbackKeys.list(query), queryFn: () => aiFeedbackService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One page of the learning list; the previous page stays while the next loads. */
export const useAIFeedbackQuestions = (query: AIFeedbackQuestionListQuery) =>
  useQuery({ queryKey: aiFeedbackKeys.questions(query), queryFn: () => aiFeedbackService.questions(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Every rating that matches the current range, search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllAIFeedback = (query: AIFeedbackListQuery): Promise<AIFeedbackRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiFeedbackService.list({ ...query, pageNumber, pageSize })).data)

/** Every question that matches the current search, sort and filters, for the export of the whole filtered list. */
export const loadAllAIFeedbackQuestions = (query: AIFeedbackQuestionListQuery): Promise<AIFeedbackQuestionRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiFeedbackService.questions({ ...query, pageNumber, pageSize })).data)
