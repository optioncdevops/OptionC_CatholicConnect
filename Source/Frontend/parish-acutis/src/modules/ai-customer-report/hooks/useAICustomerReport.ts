import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import { aiCustomerReportService } from '../services/aiCustomerReportService'
import type { AICustomerReportQuery, AICustomerReportRow } from '../types/AICustomerReport.types'

/** Query keys of the AI Customer Report module: one place for every read. */
export const aiCustomerReportKeys = {
  all: ['ai-customer-report'] as const,
  report: (query: AICustomerReportQuery) => ['ai-customer-report', 'report', query] as const,
}

/** One page of the customer report with the totals; the previous page stays while the next loads. It runs only when the range is valid. */
export const useAICustomerReport = (query: AICustomerReportQuery, enabled: boolean) =>
  useQuery({ queryKey: aiCustomerReportKeys.report(query), queryFn: () => aiCustomerReportService.report(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** Every customer that matches the current range, search, sort and filters, for the export of the whole filtered report (all pages, 100 rows at a time). */
export const loadAllAICustomerReport = (query: AICustomerReportQuery): Promise<AICustomerReportRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await aiCustomerReportService.report({ ...query, pageNumber, pageSize })).data)
