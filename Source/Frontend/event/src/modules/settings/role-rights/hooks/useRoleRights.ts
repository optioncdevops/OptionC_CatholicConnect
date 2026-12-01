import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { roleRightService } from '../services/roleRightService'
import type { RoleRightInput } from '../types/RoleRight.types'

/** Query keys of the role rights module: one place, so a save invalidates exactly what it changed. */
export const roleRightKeys = {
  all: ['role-rights'] as const,
  roles: ['role-rights', 'roles'] as const,
  rights: (roleId: number) => ['role-rights', 'rights', roleId] as const,
}

/** The roles whose rights can be edited. */
export const useRoleRightRoles = () => useQuery({ queryKey: roleRightKeys.roles, queryFn: () => roleRightService.roles(), select: (result) => result.data, staleTime: 0, refetchOnWindowFocus: false })

/** The effective access of one role to every page, read from the API every time (never from a cache, so the grid always shows what is stored). */
export const useRoleRights = (roleId: number | undefined) =>
  useQuery({
    queryKey: roleRightKeys.rights(roleId ?? 0),
    queryFn: () => roleRightService.rights(roleId ?? 0),
    select: (result) => result.data,
    enabled: roleId !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** A save answers with the `ApiResult` for the page's toast; the grid refetches. */
export function useUpdateRoleRights() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: RoleRightInput): Promise<ApiResult<null>> => roleRightService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: roleRightKeys.all }),
  })
}
