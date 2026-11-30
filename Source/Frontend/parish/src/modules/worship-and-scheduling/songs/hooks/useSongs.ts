import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { songService } from '../services/songService'
import type { SongInput, SongQuery, SongUpdateInput } from '../types/Song.types'

/** Query keys of the Song Library module; the list key holds the whole query. */
export const songKeys = {
  all: ['songs'] as const,
  list: (query: SongQuery) => ['songs', 'list', query] as const,
  detail: (id: number) => ['songs', 'detail', id] as const,
  categories: ['songs', 'categories'] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useSongs = (query: SongQuery) =>
  useQuery({ queryKey: songKeys.list(query), queryFn: () => songService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The song of the edit form, read from the API every time the form opens. */
export const useSong = (id: number | undefined) =>
  useQuery({ queryKey: songKeys.detail(id ?? 0), queryFn: () => songService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The song categories of the parish (the form's select and the grid's filter). */
export const useSongCategories = () =>
  useQuery({ queryKey: songKeys.categories, queryFn: () => songService.categories(), select: (result) => result.data })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateSong() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SongInput): Promise<ApiResult<number>> => songService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: songKeys.all }),
  })
}

/** A category add answers with the `ApiResult` (and the new id); the categories refetch. */
export function useCreateSongCategory() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (name: string): Promise<ApiResult<number>> => songService.createCategory(name),
    onSuccess: () => client.invalidateQueries({ queryKey: songKeys.categories }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateSong() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SongUpdateInput): Promise<ApiResult<null>> => songService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: songKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteSong() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => songService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: songKeys.all }),
  })
}