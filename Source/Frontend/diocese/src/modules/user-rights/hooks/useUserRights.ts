import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { userRightService } from '../services/userRightService'
import type { RightsQuery, SaveRightsInput } from '../types/UserRight.types'

/** Query keys of the User Rights module: one place, so a save invalidates exactly the trees. Each key holds the whole query. */
export const userRightKeys = {
  roles: ['user-rights', 'roles'] as const,
  trees: ['user-rights', 'tree'] as const,
  tree: (query: RightsQuery) => ['user-rights', 'tree', query] as const,
}

/** The roles the signed-in user's diocese can edit. */
export const useRightRoles = () => useQuery({ queryKey: userRightKeys.roles, queryFn: () => userRightService.roles(), select: (result) => result.data })

/** The feature tree of a role. It never refetches on focus: the grid holds unsaved choices that a refetch must not replace. */
export const useRights = (query: RightsQuery, enabled: boolean) =>
  useQuery({ queryKey: userRightKeys.tree(query), queryFn: () => userRightService.rights(query), select: (result) => result.data, enabled, refetchOnWindowFocus: false })

/** A save answers with the `ApiResult` for the page's toast; the trees refetch before it resolves. */
export function useSaveRights() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SaveRightsInput): Promise<ApiResult<number>> => userRightService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: userRightKeys.trees }),
  })
}
