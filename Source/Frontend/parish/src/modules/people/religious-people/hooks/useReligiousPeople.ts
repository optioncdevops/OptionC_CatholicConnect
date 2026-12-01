import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { religiousPersonService } from '../services/religiousPersonService'
import type { ReligiousKind, ReligiousPersonInput, ReligiousPersonQuery, ReligiousPersonUpdateInput } from '../types/ReligiousPerson.types'

/** Query keys of the module, per page: one place, so a mutation invalidates the lists, the rows and the photos of its page. The list key holds the whole query. */
export const religiousPersonKeys = {
  all: (kind: ReligiousKind) => ['religious-people', kind] as const,
  list: (kind: ReligiousKind, query: ReligiousPersonQuery) => ['religious-people', kind, 'list', query] as const,
  detail: (kind: ReligiousKind, id: number) => ['religious-people', kind, 'detail', id] as const,
  options: (kind: ReligiousKind) => ['religious-people', kind, 'options'] as const,
  photo: (kind: ReligiousKind, id: number) => ['religious-people', kind, 'photo', id] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useReligiousPeople = (kind: ReligiousKind, query: ReligiousPersonQuery) =>
  useQuery({ queryKey: religiousPersonKeys.list(kind, query), queryFn: () => religiousPersonService.list(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The person of the edit form with the sacraments and the grids, read from the API every time the form opens (never from a cache). */
export const useReligiousPerson = (kind: ReligiousKind, id: number | undefined) =>
  useQuery({ queryKey: religiousPersonKeys.detail(kind, id ?? 0), queryFn: () => religiousPersonService.get(kind, id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The lists of the form: read when the form opens and kept. */
export const useReligiousPersonOptions = (kind: ReligiousKind) =>
  useQuery({ queryKey: religiousPersonKeys.options(kind), queryFn: () => religiousPersonService.options(kind), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** The photo file (only when the person has one); the page turns it into an object URL. */
export const useReligiousPersonPhoto = (kind: ReligiousKind, id: number | undefined, hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: religiousPersonKeys.photo(kind, id ?? 0), queryFn: () => religiousPersonService.photo(kind, id ?? 0), enabled: id !== undefined && hasPhoto === true, retry: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists of the page refetch. */
export function useCreateReligiousPerson(kind: ReligiousKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ReligiousPersonInput): Promise<ApiResult<number>> => religiousPersonService.create(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: religiousPersonKeys.all(kind) }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists of the page refetch. */
export function useUpdateReligiousPerson(kind: ReligiousKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ReligiousPersonUpdateInput): Promise<ApiResult<null>> => religiousPersonService.update(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: religiousPersonKeys.all(kind) }),
  })
}

/** A photo upload answers with the `ApiResult`; the photo is read again (the person is not, so unsaved edits of the open form stay). */
export function useUploadReligiousPhoto(kind: ReligiousKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, photo }: { id: number; photo: File }): Promise<ApiResult<null>> => religiousPersonService.uploadPhoto(kind, id, photo),
    onSuccess: (_result, { id }) => client.resetQueries({ queryKey: religiousPersonKeys.photo(kind, id) }),
  })
}

/** A photo removal answers with the `ApiResult`; the cached photo is dropped (the person is not read again, so unsaved edits of the open form stay). */
export function useRemoveReligiousPhoto(kind: ReligiousKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => religiousPersonService.removePhoto(kind, id),
    onSuccess: (_result, id) => { client.removeQueries({ queryKey: religiousPersonKeys.photo(kind, id) }) },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists of the page refetch. */
export function useDeleteReligiousPerson(kind: ReligiousKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => religiousPersonService.remove(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: religiousPersonKeys.all(kind) }),
  })
}
