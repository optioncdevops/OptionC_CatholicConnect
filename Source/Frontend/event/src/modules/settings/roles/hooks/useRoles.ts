import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { roleService } from '../services/roleService'
import type { RoleInput, RoleQuery } from '../types/Role.types'

/** Query keys of the roles module: one place, so a mutation invalidates exactly what it changed. The list key holds the whole query. */
export const roleKeys = {
  lists: ['roles', 'list'] as const,
  list: (query: RoleQuery) => ['roles', 'list', query] as const,
}

/** Refetches the list after a change. */
const invalidateRoles = async (client: QueryClient): Promise<void> => {
  await client.invalidateQueries({ queryKey: roleKeys.lists })
}

/** One page of the roles of the organisation; the previous rows stay on screen while the next page loads. */
export const useRoleList = (query: RoleQuery) =>
  useQuery({ queryKey: roleKeys.list(query), queryFn: () => roleService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the dialog's toast; the list refetches. */
export function useCreateRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: RoleInput): Promise<ApiResult<number>> => roleService.create(input),
    onSuccess: () => invalidateRoles(client),
  })
}

/** A rename answers with the `ApiResult` for the dialog's toast; the list refetches. */
export function useUpdateRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: RoleInput }): Promise<ApiResult<null>> => roleService.update(id, input),
    onSuccess: () => invalidateRoles(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the list refetches. */
export function useDeleteRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => roleService.remove(id),
    onSuccess: () => invalidateRoles(client),
  })
}
