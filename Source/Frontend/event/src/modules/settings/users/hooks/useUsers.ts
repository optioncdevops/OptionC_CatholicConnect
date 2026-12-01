import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { userService } from '../services/userService'
import type { UserCreateInput, UserPasswordInput, UserQuery, UserUpdateInput } from '../types/User.types'

/** Query keys of the users module: one place, so a mutation invalidates exactly what it changed. The list key holds the whole query. */
export const userKeys = {
  lists: ['users', 'list'] as const,
  list: (query: UserQuery) => ['users', 'list', query] as const,
  details: ['users', 'detail'] as const,
  detail: (id: number) => ['users', 'detail', id] as const,
  roles: ['users', 'roles'] as const,
}

/** Refetches the list and the open user after a change. */
const invalidateUsers = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: userKeys.lists }), client.invalidateQueries({ queryKey: userKeys.details })])
}

/** One page of the staff users of the organisation; the previous rows stay on screen while the next page loads. */
export const useUserList = (query: UserQuery) =>
  useQuery({ queryKey: userKeys.list(query), queryFn: () => userService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One user for the edit form, read from the API every time the page opens (never from a cache); `id` 0 reads nothing (the add form). */
export const useUserForm = (id: number) =>
  useQuery({
    queryKey: userKeys.detail(id),
    queryFn: () => userService.get(id),
    select: (result) => result.data,
    enabled: id > 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The roles of the organisation for the Role field; always read again when the form opens, so a role added a moment ago is there. */
export const useUserRoles = () =>
  useQuery({ queryKey: userKeys.roles, queryFn: () => userService.roles(), select: (result) => result.data, staleTime: 0, refetchOnWindowFocus: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the list refetches. */
export function useCreateUser() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: UserCreateInput): Promise<ApiResult<number>> => userService.create(input),
    onSuccess: () => invalidateUsers(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the list refetches. */
export function useUpdateUser() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: UserUpdateInput }): Promise<ApiResult<null>> => userService.update(id, input),
    onSuccess: () => invalidateUsers(client),
  })
}

/** A password change answers with the `ApiResult` for the dialog's toast; nothing is cached from it. */
export function useSetUserPassword() {
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: UserPasswordInput }): Promise<ApiResult<null>> => userService.setPassword(id, input),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the list refetches. */
export function useDeleteUser() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => userService.remove(id),
    onSuccess: () => invalidateUsers(client),
  })
}
