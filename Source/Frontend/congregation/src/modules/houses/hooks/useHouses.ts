import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { houseService } from '../services/houseService'
import type { HouseFields, HouseQuery } from '../types/House.types'

/** Query keys of the Houses page; a write invalidates `all`. */
export const houseKeys = {
  all: ['portal-houses'] as const,
  list: (query: HouseQuery) => ['portal-houses', 'list', query] as const,
  detail: (id: number) => ['portal-houses', 'detail', id] as const,
  options: (presenceId: number | undefined, search: string) => ['portal-houses', 'options', presenceId ?? 0, search] as const,
  presences: ['portal-houses', 'presences'] as const,
}

/** One page of the houses. */
export const useHouses = (query: HouseQuery) =>
  useQuery({ queryKey: houseKeys.list(query), queryFn: () => houseService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One house for the edit dialog; nothing is read for a new house. */
export const useHouse = (id: number | undefined) =>
  useQuery({ queryKey: houseKeys.detail(id ?? 0), queryFn: () => houseService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The house types and the parish search of the dialog, on the server as the user types. */
export const useHouseOptions = (presenceId: number | undefined, search: string) =>
  useQuery({ queryKey: houseKeys.options(presenceId, search), queryFn: () => houseService.options(presenceId, search || undefined), select: (result) => result.data, placeholderData: keepPreviousData })

/** The dioceses of the scope (the Diocese filter and the select of a new house). */
export const useHousePresences = () =>
  useQuery({ queryKey: houseKeys.presences, queryFn: () => houseService.presenceOptions(), select: (result) => result.data.items })

/** Adds (`id` undefined, with the presence) or updates a house; the answer carries the message of the API. */
export function useSaveHouse(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ presenceId, fields }: { presenceId: number; fields: HouseFields }): Promise<ApiResult<number | null>> =>
      id === undefined ? houseService.create(presenceId, fields) : houseService.update(id, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: houseKeys.all }),
  })
}

export function useDeleteHouse() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => houseService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: houseKeys.all }),
  })
}
