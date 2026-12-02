import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { userService } from '../services/userService'
import type { UserCreateInput, UserPasswordInput, UserStatusInput, UserSummary, UserUpdateInput } from '../types/User.types'

/** Query keys of the user module: one place, so a mutation invalidates exactly what it changed. */
export const userKeys = {
  all: ['users'] as const,
  list: (query: PageQuery) => ['users', 'list', query] as const,
  detail: (id: number) => ['users', 'detail', id] as const,
  roles: ['users', 'roles'] as const,
  photo: (id: number) => ['users', 'photo', id] as const,
}

export const useUserList = (query: PageQuery) =>
  useQuery({ queryKey: userKeys.list(query), queryFn: () => userService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useUser = (id: number | undefined) =>
  useQuery({ queryKey: userKeys.detail(id ?? 0), queryFn: () => userService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The roles of the Role select: the API's list, never a hard-coded one. */
export const useRoles = () => useQuery({ queryKey: userKeys.roles, queryFn: () => userService.roles(), select: (result) => result.data, staleTime: 5 * 60_000 })

/** The photo file of a user (only when the user has one); the page turns it into an object URL. */
export const useUserPhoto = (id: number | undefined, hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: userKeys.photo(id ?? 0), queryFn: () => userService.photo(id ?? 0), enabled: Boolean(id) && hasPhoto === true, retry: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists and details refetch. */
export function useCreateUser() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: UserCreateInput): Promise<ApiResult<number>> => userService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: userKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the photo of the user refetches too. */
export function useUpdateUser(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: UserUpdateInput): Promise<ApiResult<null>> => userService.update(id ?? 0, input),
    onSuccess: () => client.invalidateQueries({ queryKey: userKeys.all }),
  })
}

/** Activates or deactivates a user; the list refetches so the row shows the new status. */
export function useSetUserStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: UserStatusInput): Promise<ApiResult<null>> => userService.setStatus(input),
    onSuccess: () => client.invalidateQueries({ queryKey: userKeys.all }),
  })
}

/** Sets a new password of another user; nothing refetches (no list column shows it). */
export function useResetUserPassword() {
  return useMutation({
    mutationFn: (input: UserPasswordInput): Promise<ApiResult<null>> => userService.resetPassword(input),
  })
}

export function useDeleteUser() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => userService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: userKeys.all }),
  })
}

/** Every user that matches the current search and sort, for the export of the whole filtered list (all pages, 100 rows at a time). */
export const loadAllUsers = (query: PageQuery): Promise<UserSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await userService.list({ ...query, pageNumber, pageSize })).data)
