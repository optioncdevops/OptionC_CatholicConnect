import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { seminariansService } from '../services/seminariansService'
import type { ChangeStatusInput } from '../types/Seminarians.types'

/** The person and the seminary are part of each key: a Formator never sees the Admin's cached list after "View As". */
export const seminariansKeys = {
  all: ['seminarians'] as const,
  list: (userId: string, seminaryId: number) => ['seminarians', 'list', userId, seminaryId] as const,
  profile: (userId: string, seminaryId: number, id: number) => ['seminarians', 'profile', userId, seminaryId, id] as const,
  lookups: (seminaryId: number) => ['seminarians', 'lookups', seminaryId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useSeminarians() {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: seminariansKeys.list(userId, seminaryId), queryFn: () => seminariansService.list(), select: (result) => result.data })
}

export function useSeminarianProfile(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: seminariansKeys.profile(userId, seminaryId, id ?? 0), queryFn: () => seminariansService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), retry: false })
}

export function useSeminarianLookups() {
  const { seminaryId } = useScope()
  return useQuery({ queryKey: seminariansKeys.lookups(seminaryId), queryFn: () => seminariansService.lookups(), select: (result) => result.data })
}

/** Every change refreshes the list and the open profile (the History tab, the stage, the status). */
function useSeminarianChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: seminariansKeys.all }) } })
}

export const useChangeStatus = () => useSeminarianChange(({ id, input }: { id: number; input: ChangeStatusInput }) => seminariansService.changeStatus(id, input))
export const useSimulateLeaveApproved = () => useSeminarianChange((id: number) => seminariansService.simulateLeaveApproved(id))
export const useOpenSeminarianDocument = () => useSeminarianChange(({ id, key }: { id: number; key: string }) => seminariansService.openDocument(id, key))
