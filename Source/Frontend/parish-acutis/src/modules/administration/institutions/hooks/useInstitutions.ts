import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import { institutionService } from '../services/institutionService'
import type { InstitutionListQuery, InstitutionSummaryRow } from '../types/Institution.types'

/** Query keys of the institution module. */
export const institutionKeys = {
  all: ['institutions'] as const,
  list: (query: InstitutionListQuery) => ['institutions', 'list', query] as const,
  detail: (id: number) => ['institutions', 'detail', id] as const,
  options: ['institutions', 'options'] as const,
}

export const useInstitutionList = (query: InstitutionListQuery) =>
  useQuery({ queryKey: institutionKeys.list(query), queryFn: () => institutionService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useInstitution = (id: number | undefined) =>
  useQuery({ queryKey: institutionKeys.detail(id ?? 0), queryFn: () => institutionService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useInstitutionOptions = () =>
  useQuery({ queryKey: institutionKeys.options, queryFn: () => institutionService.options(), select: (result) => result.data })

/** Every institution that matches the current search, sort and filters, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllInstitutions = (query: InstitutionListQuery): Promise<InstitutionSummaryRow[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await institutionService.list({ ...query, pageNumber, pageSize })).data)
