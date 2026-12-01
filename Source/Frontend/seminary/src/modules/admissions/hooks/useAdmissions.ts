import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { admissionsService } from '../services/admissionsService'
import type { AcceptInput, ApplicationInput, ChecklistChange, DuplicateMatch } from '../types/Admissions.types'

export const admissionsKeys = {
  all: ['admissions'] as const,
  list: (seminaryId: number) => ['admissions', 'list', seminaryId] as const,
  detail: (seminaryId: number, id: number) => ['admissions', 'detail', seminaryId, id] as const,
  lookups: (seminaryId: number) => ['admissions', 'lookups', seminaryId] as const,
}

const useSeminaryId = () => useSession((state) => state.user?.dioceseId) ?? 0

export function useApplications() {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: admissionsKeys.list(seminaryId), queryFn: () => admissionsService.list(), select: (result) => result.data })
}

export function useApplication(id: number | undefined) {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: admissionsKeys.detail(seminaryId, id ?? 0), queryFn: () => admissionsService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

export function useAdmissionLookups() {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: admissionsKeys.lookups(seminaryId), queryFn: () => admissionsService.lookups(), select: (result) => result.data })
}

/** Every change of an application refreshes the list and the open application (the status follows the checklist). */
function useAdmissionsChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: admissionsKeys.all }) } })
}

export const useFindDuplicates = () => useMutation({ mutationFn: (input: ApplicationInput) => admissionsService.findDuplicates(input) })
export const useCreateApplication = () => useAdmissionsChange(({ input, linkedTo }: { input: ApplicationInput; linkedTo: DuplicateMatch | null }) => admissionsService.create(input, linkedTo))
export const useUpdateChecklist = () => useAdmissionsChange(({ id, key, change }: { id: number; key: string; change: ChecklistChange }) => admissionsService.updateChecklist(id, key, change))
export const useOpenDocument = () => useAdmissionsChange(({ id, key }: { id: number; key: string }) => admissionsService.openDocument(id, key))
export const useAcceptApplication = () => useAdmissionsChange(({ id, input }: { id: number; input: AcceptInput }) => admissionsService.accept(id, input))
export const useReturnApplication = () => useAdmissionsChange(({ id, reason }: { id: number; reason: string }) => admissionsService.returnToSponsor(id, reason))
