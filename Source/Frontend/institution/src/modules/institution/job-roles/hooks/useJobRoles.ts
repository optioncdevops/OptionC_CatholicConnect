import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { jobRoleService } from '../services/jobRoleService'
import type { JobRoleInput, JobRoleQuery, JobRoleUpdateInput } from '../types/JobRole.types'

/** Query keys of the Job Roles module; the list key holds the whole query. */
export const jobRoleKeys = {
  all: ['job-roles'] as const,
  list: (query: JobRoleQuery) => ['job-roles', 'list', query] as const,
  row: (id: number) => ['job-roles', 'row', id] as const,
  categories: ['job-roles', 'categories'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the job roles; the previous rows stay on screen while the next page loads. */
export const useJobRoleList = (query: JobRoleQuery) =>
  useQuery({ queryKey: jobRoleKeys.list(query), queryFn: () => jobRoleService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The role of the edit dialog, read every time the dialog opens. */
export const useJobRoleRow = (id: number | undefined) =>
  useQuery({ queryKey: jobRoleKeys.row(id ?? 0), queryFn: () => jobRoleService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), gcTime: 0 })

/** The categories of the Category select (ten fixed rows), read once and kept. */
export const useJobRoleCategories = () =>
  useQuery({ queryKey: jobRoleKeys.categories, queryFn: () => jobRoleService.categories(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** An add answers with the `ApiResult` for the toast; the list refetches. */
export function useCreateJobRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: JobRoleInput): Promise<ApiResult<number>> => jobRoleService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: jobRoleKeys.all }),
  })
}

/** A change answers with the `ApiResult` for the toast; the list refetches. */
export function useUpdateJobRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: JobRoleUpdateInput): Promise<ApiResult<null>> => jobRoleService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: jobRoleKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the toast; the list refetches. */
export function useDeleteJobRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => jobRoleService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: jobRoleKeys.all }),
  })
}
