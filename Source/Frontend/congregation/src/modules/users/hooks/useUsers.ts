import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { userService } from '../services/userService'
import type { PortalUserInput, PortalUserQuery } from '../types/User.types'

/** Query keys of the Users page; a write invalidates `all`. */
export const userKeys = {
  all: ['portal-users'] as const,
  list: (query: PortalUserQuery) => ['portal-users', 'list', query] as const,
  detail: (id: number) => ['portal-users', 'detail', id] as const,
  houses: ['portal-users', 'houses'] as const,
}

/** One page of the users. */
export const useUsers = (query: PortalUserQuery) =>
  useQuery({ queryKey: userKeys.list(query), queryFn: () => userService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One user for the edit dialog; nothing is read for an invitation. */
export const useUser = (id: number | undefined) =>
  useQuery({ queryKey: userKeys.detail(id ?? 0), queryFn: () => userService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** Every house of the scope (the House select). */
export const useUserHouses = () =>
  useQuery({ queryKey: userKeys.houses, queryFn: () => userService.houseOptions(), select: (result) => result.data.houses })

/** Invites (`id` undefined) or updates a Local Superior. */
export function useSaveUser(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PortalUserInput): Promise<ApiResult<number | null>> => (id === undefined ? userService.create(input) : userService.update(id, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: userKeys.all }),
  })
}

export function useDeactivateUser() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => userService.deactivate(id),
    onSuccess: () => client.invalidateQueries({ queryKey: userKeys.all }),
  })
}

export const useResetUserPassword = () => useMutation({ mutationFn: (id: number) => userService.resetPassword(id) })
