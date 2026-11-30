import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { staffNoteService } from '../services/staffNoteService'
import type { StaffNoteInput, StaffNoteUpdateInput } from '../types/Staff.types'

/** Query keys of the Notes card: one place, so a mutation invalidates the notes of the staff member. */
export const staffNoteKeys = {
  all: ['staff-notes'] as const,
  list: (staffId: number) => ['staff-notes', 'list', staffId] as const,
  detail: (id: number) => ['staff-notes', 'detail', id] as const,
}

/** The notes of a staff member, latest first (the Notes card of the staff form). */
export const useStaffNotes = (staffId: number | undefined) =>
  useQuery({ queryKey: staffNoteKeys.list(staffId ?? 0), queryFn: () => staffNoteService.list(staffId ?? 0), select: (result) => result.data, enabled: staffId !== undefined })

/** The note of the edit dialog, read from the API every time the dialog opens (never from a cache, so the dialog always shows what is stored). */
export const useStaffNote = (id: number | undefined) =>
  useQuery({ queryKey: staffNoteKeys.detail(id ?? 0), queryFn: () => staffNoteService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the card's toast; the notes refetch. */
export function useCreateStaffNote() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: StaffNoteInput): Promise<ApiResult<number>> => staffNoteService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: staffNoteKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the card's toast; the notes refetch. */
export function useUpdateStaffNote() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: StaffNoteUpdateInput): Promise<ApiResult<null>> => staffNoteService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: staffNoteKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the card's toast; the notes refetch. */
export function useDeleteStaffNote() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => staffNoteService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: staffNoteKeys.all }),
  })
}
