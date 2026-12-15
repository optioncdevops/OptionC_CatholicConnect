import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { memberService } from '../services/memberService'
import type { MemberInput, MemberQuery, MemberSupportDataInput, MemberUpdateInput } from '../types/Member.types'

/** Query keys of the Members module: one place, so a mutation invalidates the lists, the rows and the photos. The list key holds the whole query. */
export const memberKeys = {
  all: ['members'] as const,
  list: (query: MemberQuery) => ['members', 'list', query] as const,
  detail: (id: number) => ['members', 'detail', id] as const,
  options: ['members', 'options'] as const,
  photo: (id: number) => ['members', 'photo', id] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useMemberList = (query: MemberQuery) =>
  useQuery({ queryKey: memberKeys.list(query), queryFn: () => memberService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The member of the edit form with its sacrament summary, read from the API every time the form opens (never from a cache, so the form always shows what is stored). */
export const useMember = (id: number | undefined) =>
  useQuery({ queryKey: memberKeys.detail(id ?? 0), queryFn: () => memberService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The lists of the member form: read when the form opens and kept. */
export const useMemberOptions = () =>
  useQuery({ queryKey: memberKeys.options, queryFn: () => memberService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** The photo file (only when the member says there is one); the page turns it into an object URL. */
export const useMemberPhoto = (id: number | undefined, hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: memberKeys.photo(id ?? 0), queryFn: () => memberService.photo(id ?? 0), enabled: id !== undefined && hasPhoto === true, retry: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the member and family lists refetch. */
export function useCreateMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MemberInput): Promise<ApiResult<number>> => memberService.create(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: memberKeys.all })
      void client.invalidateQueries({ queryKey: ['families'] })
    },
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch and the photo is dropped (it may have changed). */
export function useUpdateMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MemberUpdateInput): Promise<ApiResult<null>> => memberService.update(input),
    onSuccess: (_result, input) => {
      client.removeQueries({ queryKey: memberKeys.photo(input.id) })
      void client.invalidateQueries({ queryKey: memberKeys.all })
      void client.invalidateQueries({ queryKey: ['families'] })
    },
  })
}

/** An archive answers with the `ApiResult` for the page's toast; the member and family lists refetch (the member left the grid). */
export function useArchiveMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => memberService.archive(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: memberKeys.all })
      void client.invalidateQueries({ queryKey: ['families'] })
      void client.invalidateQueries({ queryKey: ['archived-members'] })
    },
  })
}

/** A quick add to a list of the form: it answers once the form options are fetched again, so the page can select the new row at once. */
export function useCreateMemberSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MemberSupportDataInput): Promise<ApiResult<number>> => memberService.createSupportData(input),
    onSuccess: () => client.invalidateQueries({ queryKey: memberKeys.options }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the member and family lists refetch. */
export function useDeleteMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => memberService.remove(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: memberKeys.all })
      void client.invalidateQueries({ queryKey: ['families'] })
      void client.invalidateQueries({ queryKey: ['archived-members'] })
    },
  })
}
