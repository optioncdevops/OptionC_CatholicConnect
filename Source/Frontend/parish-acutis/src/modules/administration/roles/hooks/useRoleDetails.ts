import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { invalidateRoleLists } from '@app/config/crossModuleCache'
import { roleService } from '../services/roleService'
import type { RoleInput, RoleQuery, RoleUpdateInput } from '../types/Role.types'

/** Query keys of the Role Details module: one place, so a mutation invalidates exactly what it changed. The list key holds the whole query. */
export const roleKeys = {
  all: ['roles'] as const,
  list: (query: RoleQuery) => ['roles', 'list', query] as const,
  row: (id: number) => ['roles', 'row', id] as const,
}

/** One page of the roles; the previous rows stay on screen while the next page loads. */
export const useRoleList = (query: RoleQuery) =>
  useQuery({ queryKey: roleKeys.list(query), queryFn: () => roleService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The role of the edit form, read from the API every time the dialog opens (never from a cache, so the form always shows what is stored). */
export const useRoleRow = (id: number | undefined) =>
  useQuery({ queryKey: roleKeys.row(id ?? 0), queryFn: () => roleService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the list and the role selects of the other pages are read again. */
export function useCreateRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: RoleInput): Promise<ApiResult<number>> => roleService.create(input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: roleKeys.all }), invalidateRoleLists(client)])
    },
  })
}

/** An update answers with the `ApiResult` for the page's toast; the list and the role selects of the other pages are read again. */
export function useUpdateRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: RoleUpdateInput): Promise<ApiResult<null>> => roleService.update(input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: roleKeys.all }), invalidateRoleLists(client)])
    },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the list and the role selects of the other pages are read again. */
export function useDeleteRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => roleService.remove(id),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: roleKeys.all }), invalidateRoleLists(client)])
    },
  })
}
