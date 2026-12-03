import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { admissionsService } from '../services/admissionsService'
import type { AcceptInput, ApplicationInput, ApplicationQuery, ChecklistItemInput, DuplicateQuery, ReturnInput } from '../types/Admissions.types'

export const admissionsKeys = {
  all: ['admissions'] as const,
  list: (seminaryId: number, query: ApplicationQuery) => ['admissions', 'list', seminaryId, query] as const,
  detail: (seminaryId: number, id: number) => ['admissions', 'detail', seminaryId, id] as const,
  lookups: (seminaryId: number) => ['admissions', 'lookups', seminaryId] as const,
}

const useSeminaryId = () => useSession((state) => state.user?.dioceseId) ?? 0

export function useApplications(query: ApplicationQuery) {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: admissionsKeys.list(seminaryId, query), queryFn: () => admissionsService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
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

export const useFindDuplicates = () => useMutation({ mutationFn: (query: DuplicateQuery) => admissionsService.findDuplicates(query) })
export const useCreateApplication = () => useAdmissionsChange((input: ApplicationInput) => admissionsService.create(input))
export const useUpdateChecklist = () => useAdmissionsChange((input: ChecklistItemInput) => admissionsService.updateChecklist(input))
export const useUploadDocument = () => useAdmissionsChange(({ itemId, file }: { itemId: number; file: File }) => admissionsService.uploadDocument(itemId, file))
export const useAcceptApplication = () => useAdmissionsChange((input: AcceptInput) => admissionsService.accept(input))
export const useReturnApplication = () => useAdmissionsChange((input: ReturnInput) => admissionsService.returnToSponsor(input))

/** Downloads one paper of the application; the page saves it with `downloadBlob`. */
export const useApplicationDocument = () => useMutation({ mutationFn: (documentId: number) => admissionsService.document(documentId) })
