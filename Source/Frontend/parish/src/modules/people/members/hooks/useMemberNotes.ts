import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { memberNoteService } from '../services/memberNoteService'
import type { MemberNoteInput, MemberNoteUpdateInput } from '../types/Member.types'

/** Query keys of the Notes card: one place, so a mutation invalidates the notes of the member. */
export const memberNoteKeys = {
  all: ['member-notes'] as const,
  list: (memberId: number) => ['member-notes', 'list', memberId] as const,
  detail: (id: number) => ['member-notes', 'detail', id] as const,
}

/** The notes of a member, latest first (the Notes card of the member form). */
export const useMemberNotes = (memberId: number | undefined) =>
  useQuery({ queryKey: memberNoteKeys.list(memberId ?? 0), queryFn: () => memberNoteService.list(memberId ?? 0), select: (result) => result.data, enabled: memberId !== undefined })

/** The note of the edit dialog, read from the API every time the dialog opens (never from a cache, so the dialog always shows what is stored). */
export const useMemberNote = (id: number | undefined) =>
  useQuery({ queryKey: memberNoteKeys.detail(id ?? 0), queryFn: () => memberNoteService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the card's toast; the notes refetch. */
export function useCreateMemberNote() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MemberNoteInput): Promise<ApiResult<number>> => memberNoteService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: memberNoteKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the card's toast; the notes refetch. */
export function useUpdateMemberNote() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MemberNoteUpdateInput): Promise<ApiResult<null>> => memberNoteService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: memberNoteKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the card's toast; the notes refetch. */
export function useDeleteMemberNote() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => memberNoteService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: memberNoteKeys.all }),
  })
}
