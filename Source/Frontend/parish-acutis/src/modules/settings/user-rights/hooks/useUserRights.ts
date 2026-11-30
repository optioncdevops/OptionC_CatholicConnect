import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { toLoginResult } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { userRightService } from '../services/userRightService'
import type { RightDiocesesQuery, RightParishesQuery, RightRolesQuery, RightsQuery, SaveRightsInput } from '../types/UserRight.types'

/** Query keys of the User Rights module: one place, so a save invalidates exactly the trees. Each key holds the whole query. */
export const userRightKeys = {
  roles: (query: RightRolesQuery) => ['user-rights', 'roles', query] as const,
  dioceses: (query: RightDiocesesQuery) => ['user-rights', 'dioceses', query] as const,
  parishes: (query: RightParishesQuery) => ['user-rights', 'parishes', query] as const,
  trees: ['user-rights', 'tree'] as const,
  tree: (query: RightsQuery) => ['user-rights', 'tree', query] as const,
}

/** The roles of the portal (and diocese or parish); the previous list stays while the next one loads, so the Role select never shows a raw id. */
export const useRightRoles = (query: RightRolesQuery, enabled: boolean) =>
  useQuery({ queryKey: userRightKeys.roles(query), queryFn: () => userRightService.roles(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** One page of the diocese selector, bound to the server by the debounced search text. */
export const useRightDioceses = (query: RightDiocesesQuery, enabled: boolean) =>
  useQuery({ queryKey: userRightKeys.dioceses(query), queryFn: () => userRightService.dioceses(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** One page of the parish selector, bound to the server by the debounced search text. */
export const useRightParishes = (query: RightParishesQuery, enabled: boolean) =>
  useQuery({ queryKey: userRightKeys.parishes(query), queryFn: () => userRightService.parishes(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The feature tree of a role. It never refetches on focus: the grid holds unsaved choices that a refetch must not replace. */
export const useRights = (query: RightsQuery, enabled: boolean) =>
  useQuery({ queryKey: userRightKeys.tree(query), queryFn: () => userRightService.rights(query), select: (result) => result.data, enabled, refetchOnWindowFocus: false })

/**
 * Reads the session again and stores it, so the menu and rights of the signed-in user follow a save that changed their own role. A failed read keeps
 * the stored session (the next sign-in or the 401 redirect fixes it); it never fails the save.
 */
const refreshOwnSession = async (): Promise<void> => {
  const token = useSession.getState().token
  if (!token) return
  try {
    const session = await userRightService.session()
    const next = toLoginResult({ ...session.data, token, expiresAt: '' })
    useSession.getState().login(token, next.user, next.roles, next.menu)
  } catch {
    // The saved rights stay saved; only the local copy of the menu is not refreshed.
  }
}

/** A save answers with the `ApiResult` for the page's toast; the trees refetch and the own session is read again before it resolves. */
export function useSaveRights() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SaveRightsInput): Promise<ApiResult<number>> => userRightService.save(input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: userRightKeys.trees }), refreshOwnSession()])
    },
  })
}
