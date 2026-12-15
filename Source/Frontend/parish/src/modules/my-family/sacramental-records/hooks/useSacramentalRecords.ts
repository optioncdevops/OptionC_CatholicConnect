import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { sacramentalRecordService } from '../services/sacramentalRecordService'
import type { SacramentalRecordQuery } from '../types/SacramentalRecord.types'

/** Query keys of the Sacramental Records module; the records key holds the whole query. */
export const sacramentalRecordKeys = {
  all: ['sacramental-records'] as const,
  members: ['sacramental-records', 'members'] as const,
  records: (query: SacramentalRecordQuery) => ['sacramental-records', 'records', query] as const,
  status: ['sacramental-records', 'status'] as const,
}

/** The members whose records the signed-in member may see (the Family Member filter). */
export const useSacramentalRecordMembers = () =>
  useQuery({ queryKey: sacramentalRecordKeys.members, queryFn: () => sacramentalRecordService.members(), select: (result) => result.data })

/** The sacrament status of the viewable members (the Sacrament Status card). */
export const useSacramentStatus = () =>
  useQuery({ queryKey: sacramentalRecordKeys.status, queryFn: () => sacramentalRecordService.status(), select: (result) => result.data })

/** The register entries of the viewable members, or of one of them; the previous rows stay while the filter changes. */
export const useSacramentalRecords = (query: SacramentalRecordQuery, enabled: boolean) =>
  useQuery({ queryKey: sacramentalRecordKeys.records(query), queryFn: () => sacramentalRecordService.records(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })
