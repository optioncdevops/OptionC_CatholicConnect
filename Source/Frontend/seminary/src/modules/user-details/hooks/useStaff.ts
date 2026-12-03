import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { staffService } from '../services/staffService'
import type { StaffAddInput, StaffQuery, StaffUpdateInput } from '../types/Staff.types'

/**
 * The query keys of the staff. The root `staff-rights` is the one the User Rights matrix (Administration > Staff Rights) keys its rows under, so a change of
 * a staff member also refreshes the matrix (a new role brings new default ticks) without one module importing the other.
 */
export const staffKeys = {
  all: ['staff-rights'] as const,
  list: (seminaryId: number, query: StaffQuery) => ['staff-rights', 'list', seminaryId, query] as const,
  detail: (seminaryId: number, id: number) => ['staff-rights', 'detail', seminaryId, id] as const,
}

const useSeminaryId = () => useSession((state) => state.user?.dioceseId) ?? 0

export function useStaffList(query: StaffQuery) {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: staffKeys.list(seminaryId, query), queryFn: () => staffService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
}

export function useStaff(id: number | null) {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: staffKeys.detail(seminaryId, id ?? 0), queryFn: () => staffService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

/** Every change of a staff member refreshes the staff list and the User Rights matrix. */
function useStaffMutation<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: staffKeys.all }) } })
}

export const useAddStaff = () => useStaffMutation((input: StaffAddInput) => staffService.add(input))
export const useUpdateStaff = () => useStaffMutation((input: StaffUpdateInput) => staffService.update(input))
export const useEndAccess = () => useStaffMutation((id: number) => staffService.endAccess(id))
