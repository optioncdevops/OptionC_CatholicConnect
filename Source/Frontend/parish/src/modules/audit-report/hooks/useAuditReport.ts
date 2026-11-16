import { useQuery } from '@tanstack/react-query'
import { auditReportService } from '../services/auditReportService'
import type { AuditReportQuery } from '../types/AuditReport.types'

/** Query keys of the Audit Report module; the key holds the whole query. */
export const auditReportKeys = {
  all: ['audit-report'] as const,
  report: (query: AuditReportQuery) => ['audit-report', query] as const,
}

/** The report of the filters shown; nothing is read until the filters are applied. */
export const useAuditReport = (query: AuditReportQuery | undefined) =>
  useQuery({
    queryKey: auditReportKeys.report(query ?? { fromYear: 0, toYear: 0, category: 0 }),
    queryFn: () => auditReportService.get(query ?? { fromYear: 0, toYear: 0, category: 0 }),
    select: (result) => result.data,
    enabled: query !== undefined,
  })
