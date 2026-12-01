import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { priestService } from '../services/priestService'
import type { PriestInput, PriestQuery } from '../types/Priest.types'

/** Query keys of the pastor module: one place, so a mutation invalidates exactly what it changed. */
export const priestKeys = {
  all: ['priests'] as const,
  list: (query: PriestQuery) => ['priests', 'list', query] as const,
  detail: (id: number) => ['priests', 'detail', id] as const,
  options: ['priests', 'options'] as const,
  photo: (id: number) => ['priests', 'photo', id] as const,
  signature: (id: number) => ['priests', 'signature', id] as const,
}

export const usePriestList = (query: PriestQuery) =>
  useQuery({ queryKey: priestKeys.list(query), queryFn: () => priestService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const usePriest = (id: number | undefined) =>
  useQuery({ queryKey: priestKeys.detail(id ?? 0), queryFn: () => priestService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const usePriestOptions = () => useQuery({ queryKey: priestKeys.options, queryFn: () => priestService.options(), select: (result) => result.data })

/** The photo file, fetched only when the pastor has one. */
export const usePriestPhoto = (id: number | undefined, hasPhoto: boolean) =>
  useQuery({ queryKey: priestKeys.photo(id ?? 0), queryFn: () => priestService.photo(id ?? 0), enabled: Boolean(id) && hasPhoto, staleTime: Infinity, retry: false })

/** The signature file, fetched only when the pastor has one. */
export const usePriestSignature = (id: number | undefined, hasSignature: boolean) =>
  useQuery({ queryKey: priestKeys.signature(id ?? 0), queryFn: () => priestService.signature(id ?? 0), enabled: Boolean(id) && hasSignature, staleTime: Infinity, retry: false })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSavePriest(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PriestInput): Promise<ApiResult<number | null>> => (id ? priestService.update(id, input) : priestService.create(input)),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: priestKeys.all })
    },
  })
}

export function useDeletePriest() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => priestService.remove(id),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: priestKeys.all })
    },
  })
}

/** Uploads the photo of a pastor; the pastor (HasPhoto) and the photo refetch. */
export function useUploadPriestPhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, image }: { id: number; image: File }): Promise<ApiResult<null>> => priestService.uploadPhoto(id, image),
    onSuccess: async (_result, { id }) => {
      await Promise.all([client.invalidateQueries({ queryKey: priestKeys.detail(id) }), client.invalidateQueries({ queryKey: priestKeys.photo(id) })])
    },
  })
}

/** Removes the photo of a pastor. */
export function useRemovePriestPhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => priestService.removePhoto(id),
    onSuccess: async (_result, id) => {
      client.removeQueries({ queryKey: priestKeys.photo(id) })
      await client.invalidateQueries({ queryKey: priestKeys.detail(id) })
    },
  })
}

/** Uploads the signature of a pastor; the pastor (HasSignature) and the signature refetch. */
export function useUploadPriestSignature() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, image }: { id: number; image: File }): Promise<ApiResult<null>> => priestService.uploadSignature(id, image),
    onSuccess: async (_result, { id }) => {
      await Promise.all([client.invalidateQueries({ queryKey: priestKeys.detail(id) }), client.invalidateQueries({ queryKey: priestKeys.signature(id) })])
    },
  })
}

/** Removes the signature of a pastor. */
export function useRemovePriestSignature() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => priestService.removeSignature(id),
    onSuccess: async (_result, id) => {
      client.removeQueries({ queryKey: priestKeys.signature(id) })
      await client.invalidateQueries({ queryKey: priestKeys.detail(id) })
    },
  })
}
