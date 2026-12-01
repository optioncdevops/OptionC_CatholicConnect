import { useQuery } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { reportsService } from '../services/reportsService'
import type { DocumentReportKey, ReportFilters } from '../types/Reports.types'

/** The person and the seminary are in every key: a Formator never sees the Admin's whole-seminary figures from the cache. */
export const reportsKeys = {
  lookups: (userId: string, seminaryId: number) => ['reports', 'lookups', userId, seminaryId] as const,
  stageBySponsor: (userId: string, seminaryId: number, filters: ReportFilters) => ['reports', 'stage-by-sponsor', userId, seminaryId, filters] as const,
  evaluationsDue: (userId: string, seminaryId: number, filters: ReportFilters) => ['reports', 'evaluations-due', userId, seminaryId, filters] as const,
  ordinations: (userId: string, seminaryId: number, filters: ReportFilters) => ['reports', 'ordinations', userId, seminaryId, filters] as const,
  document: (userId: string, seminaryId: number, report: DocumentReportKey, id: number) => ['reports', 'document', userId, seminaryId, report, id] as const,
}

const useIdentity = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useReportLookups() {
  const { userId, seminaryId } = useIdentity()
  return useQuery({ queryKey: reportsKeys.lookups(userId, seminaryId), queryFn: () => reportsService.lookups(), select: (result) => result.data })
}

export function useStageBySponsor(filters: ReportFilters, enabled: boolean) {
  const { userId, seminaryId } = useIdentity()
  return useQuery({ queryKey: reportsKeys.stageBySponsor(userId, seminaryId, filters), queryFn: () => reportsService.stageBySponsor(filters), select: (result) => result.data, enabled })
}

export function useEvaluationsDue(filters: ReportFilters, enabled: boolean) {
  const { userId, seminaryId } = useIdentity()
  return useQuery({ queryKey: reportsKeys.evaluationsDue(userId, seminaryId, filters), queryFn: () => reportsService.evaluationsDue(filters), select: (result) => result.data, enabled })
}

export function useOrdinations(filters: ReportFilters, enabled: boolean) {
  const { userId, seminaryId } = useIdentity()
  return useQuery({ queryKey: reportsKeys.ordinations(userId, seminaryId, filters), queryFn: () => reportsService.ordinations(filters), select: (result) => result.data, enabled })
}

export function useReportDocument(report: DocumentReportKey | undefined, id: number | undefined) {
  const { userId, seminaryId } = useIdentity()
  return useQuery({
    queryKey: reportsKeys.document(userId, seminaryId, report ?? 'transcript', id ?? 0), queryFn: () => reportsService.document(report ?? 'transcript', id ?? 0), select: (result) => result.data,
    enabled: Boolean(report && id),
  })
}
