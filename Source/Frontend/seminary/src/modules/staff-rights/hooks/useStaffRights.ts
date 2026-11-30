import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { staffRightsService } from '../services/staffRightsService'
import type { StaffInput, UserRightInput } from '../types/StaffRights.types'

export const staffRightsKeys = {
  all: ['staff-rights'] as const,
  list: (seminaryId: number) => ['staff-rights', 'list', seminaryId] as const,
  rights: (seminaryId: number) => ['staff-rights', 'rights', seminaryId] as const,
  directory: ['staff-rights', 'directory'] as const,
}

const useSeminaryId = () => useSession((state) => state.user?.dioceseId) ?? 0

export function useStaffList() {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: staffRightsKeys.list(seminaryId), queryFn: () => staffRightsService.list(), select: (result) => result.data })
}

export const useDirectory = () => useQuery({ queryKey: staffRightsKeys.directory, queryFn: () => staffRightsService.directory(), select: (result) => result.data })

export function useUserRights() {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: staffRightsKeys.rights(seminaryId), queryFn: () => staffRightsService.rights(), select: (result) => result.data })
}

/** Every change of a staff member refreshes the list and the rights matrix (a new role brings new default ticks). */
function useStaffMutation<TInput, TData>(call: (input: TInput) => Promise<{ data: TData; statusCode: number; statusMessage: string }>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: staffRightsKeys.all }) } })
}

export const useSaveStaff = () => useStaffMutation(({ id, input }: { id: number | null; input: StaffInput }) => staffRightsService.save(id, input))
export const useEndAccess = () => useStaffMutation((id: number) => staffRightsService.endAccess(id))
export const useResendInvitation = () => useMutation({ mutationFn: (id: number) => staffRightsService.resendInvitation(id) })
export const useSaveUserRights = () => useStaffMutation((rows: UserRightInput[]) => staffRightsService.saveRights(rows))
