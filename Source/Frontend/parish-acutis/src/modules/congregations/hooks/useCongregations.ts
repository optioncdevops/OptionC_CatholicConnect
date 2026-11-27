import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { invalidateScopeLists } from '@app/config/crossModuleCache'
import { congregationService } from '../services/congregationService'
import { provinceService } from '../services/provinceService'
import type { CongregationInput, CongregationListQuery, CongregationSummary, ProvinceInput, ProvinceListQuery, ProvinceSummary } from '../types/Congregation.types'

/** Query keys of the congregation module: one place, so a mutation invalidates exactly what it changed. */
export const congregationKeys = {
  all: ['congregations'] as const,
  list: (query: CongregationListQuery) => ['congregations', 'list', query] as const,
  detail: (id: number) => ['congregations', 'detail', id] as const,
  options: ['congregations', 'options'] as const,
  countries: ['congregations', 'countries'] as const,
  states: (countryId: number) => ['congregations', 'states', countryId] as const,
  logo: (id: number) => ['congregations', 'logo', id] as const,
  provinces: ['congregations', 'provinces'] as const,
  provinceList: (query: ProvinceListQuery) => ['congregations', 'provinces', 'list', query] as const,
  province: (id: number) => ['congregations', 'provinces', 'detail', id] as const,
}

const DAY_MS = 24 * 60 * 60_000

export const useCongregationList = (query: CongregationListQuery) =>
  useQuery({ queryKey: congregationKeys.list(query), queryFn: () => congregationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useCongregation = (id: number | undefined) =>
  useQuery({ queryKey: congregationKeys.detail(id ?? 0), queryFn: () => congregationService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The live dioceses of the home diocese select (no search: the congregation list of the answer is not used here). */
export const useCongregationDioceses = () =>
  useQuery({ queryKey: congregationKeys.options, queryFn: () => congregationService.options(), select: (result) => result.data.dioceses, staleTime: DAY_MS })

export const useCongregationCountries = () =>
  useQuery({ queryKey: congregationKeys.countries, queryFn: () => congregationService.countries(), select: (result) => result.data, staleTime: DAY_MS })

export const useCongregationStates = (countryId: number | undefined) =>
  useQuery({ queryKey: congregationKeys.states(countryId ?? 0), queryFn: () => congregationService.states(countryId ?? 0), select: (result) => result.data, enabled: Boolean(countryId), staleTime: DAY_MS })

/** The logo file of a congregation (only when it has one); the page turns it into an object URL. */
export const useCongregationLogo = (id: number | undefined, hasLogo: boolean | undefined) =>
  useQuery({ queryKey: congregationKeys.logo(id ?? 0), queryFn: () => congregationService.logo(id ?? 0), enabled: Boolean(id) && hasLogo === true, retry: false })

export function useCreateCongregation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationInput): Promise<ApiResult<number>> => congregationService.create(input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: congregationKeys.all }), invalidateScopeLists(client)])
    },
  })
}

export function useUpdateCongregation(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationInput): Promise<ApiResult<null>> => congregationService.update(id ?? 0, input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: congregationKeys.all }), invalidateScopeLists(client)])
    },
  })
}

/** A delete refreshes the list whatever the answer: a 409 (now in use) or 404 (deleted by someone else) means the row on screen was stale. */
export function useDeleteCongregation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.remove(id),
    onSettled: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: congregationKeys.all }), invalidateScopeLists(client)])
    },
  })
}

/** Uploads or removes the logo of a congregation (`image` null removes it). */
export function useCongregationLogoChange() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, image }: { id: number; image: File | null }): Promise<ApiResult<null>> => (image ? congregationService.saveLogo(id, image) : congregationService.removeLogo(id)),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all }),
  })
}

/** Every congregation that matches the current search, sort and filters, for the export of the whole filtered list. */
export const loadAllCongregations = (query: CongregationListQuery): Promise<CongregationSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await congregationService.list({ ...query, pageNumber, pageSize })).data)

export const useProvinceList = (query: ProvinceListQuery) =>
  useQuery({ queryKey: congregationKeys.provinceList(query), queryFn: () => provinceService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled: query.congregationId > 0 })

/** Every province of the congregation that matches the current search and sort, for the export of the whole filtered list. */
export const loadAllProvinces = (query: ProvinceListQuery): Promise<ProvinceSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await provinceService.list({ ...query, pageNumber, pageSize })).data)

export const useProvince = (id: number | undefined) =>
  useQuery({ queryKey: congregationKeys.province(id ?? 0), queryFn: () => provinceService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export function useSaveProvince(congregationId: number, id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ProvinceInput): Promise<ApiResult<number | null>> => (id ? provinceService.update(id, input) : provinceService.create(congregationId, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all }),
  })
}

/** A delete refreshes the tab whatever the answer: a 409 (now in use) or 404 (deleted by someone else) means the row on screen was stale. */
export function useDeleteProvince() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => provinceService.remove(id),
    onSettled: () => client.invalidateQueries({ queryKey: congregationKeys.all }),
  })
}
