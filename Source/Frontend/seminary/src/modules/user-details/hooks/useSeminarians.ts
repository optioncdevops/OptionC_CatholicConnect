import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { seminariansService } from '../services/seminariansService'
import type { ChangeStatusInput, SeminarianQuery } from '../types/Seminarians.types'

/** The person and the seminary are part of each key: a Formator never sees the Admin's cached list after "View As". */
export const seminariansKeys = {
  all: ['seminarians'] as const,
  list: (userId: string, seminaryId: number, query: SeminarianQuery) => ['seminarians', 'list', userId, seminaryId, query] as const,
  profile: (userId: string, seminaryId: number, id: number) => ['seminarians', 'profile', userId, seminaryId, id] as const,
  lookups: (seminaryId: number) => ['seminarians', 'lookups', seminaryId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useSeminarians(query: SeminarianQuery) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: seminariansKeys.list(userId, seminaryId, query), queryFn: () => seminariansService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
}

export function useSeminarianProfile(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: seminariansKeys.profile(userId, seminaryId, id ?? 0), queryFn: () => seminariansService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), retry: false })
}

export function useSeminarianLookups() {
  const { seminaryId } = useScope()
  return useQuery({ queryKey: seminariansKeys.lookups(seminaryId), queryFn: () => seminariansService.lookups(), select: (result) => result.data })
}

/** A change refreshes the list and the open profile (the History tab, the stage, the status). */
export function useChangeStatus() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: ChangeStatusInput) => seminariansService.changeStatus(input), onSuccess: async () => { await client.invalidateQueries({ queryKey: seminariansKeys.all }) } })
}

/** Downloads one paper of a seminarian; the page saves it with `downloadBlob`. */
export const useSeminarianDocument = () => useMutation({ mutationFn: ({ id, documentId }: { id: number; documentId: number }) => seminariansService.document(id, documentId) })
