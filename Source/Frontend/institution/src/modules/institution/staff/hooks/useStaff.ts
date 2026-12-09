import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { staffService } from '../services/staffService'
import type { StaffAccessInput, StaffInput, StaffPersonQuery, StaffQuery, StaffUpdateInput } from '../types/Staff.types'

/** Query keys of the Staff module; the list keys hold the whole query. */
export const staffKeys = {
  all: ['staff'] as const,
  list: (query: StaffQuery) => ['staff', 'list', query] as const,
  row: (id: number) => ['staff', 'row', id] as const,
  people: (query: StaffPersonQuery) => ['staff', 'people', query] as const,
  jobRoles: ['staff', 'job-roles'] as const,
  access: (id: number) => ['staff', 'access', id] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the staff; the previous rows stay on screen while the next page loads. */
export const useStaffList = (query: StaffQuery) =>
  useQuery({ queryKey: staffKeys.list(query), queryFn: () => staffService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One staff row and the person's role history, read every time a page opens it. */
export const useStaffRow = (id: number | undefined) =>
  useQuery({ queryKey: staffKeys.row(id ?? 0), queryFn: () => staffService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), gcTime: 0 })

/** The people of the picker; asked only with a search of at least `minLength` characters. */
export const useStaffPeople = (query: StaffPersonQuery, minLength: number) =>
  useQuery({ queryKey: staffKeys.people(query), queryFn: () => staffService.people(query), select: (result) => result.data, enabled: (query.search?.length ?? 0) >= minLength, placeholderData: keepPreviousData })

/** The active job roles of the institution (the Job Role select and filter). */
export const useStaffJobRoles = () =>
  useQuery({ queryKey: staffKeys.jobRoles, queryFn: () => staffService.jobRoles(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** The Access tab of a person (Admin only). */
export const useStaffAccess = (id: number, enabled: boolean) =>
  useQuery({ queryKey: staffKeys.access(id), queryFn: () => staffService.access(id), select: (result) => result.data, enabled, gcTime: 0 })

/** An add answers with the `ApiResult` for the toast; the lists refetch. */
export function useCreateStaff() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StaffInput): Promise<ApiResult<number>> => staffService.create(input), onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }) })
}

/** A change answers with the `ApiResult` for the toast; the lists refetch. */
export function useUpdateStaff() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StaffUpdateInput): Promise<ApiResult<number>> => staffService.update(input), onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }) })
}

/** Ends a row; the lists refetch. */
export function useEndStaff() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: { id: number; dateTo: string }): Promise<ApiResult<null>> => staffService.end(input.id, input.dateTo), onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }) })
}

/** Switches Can Sign In; the lists refetch. */
export function useSetStaffSignIn() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: { id: number; canSignIn: boolean }): Promise<ApiResult<null>> => staffService.setSignIn(input.id, input.canSignIn), onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }) })
}

/** Marks or unmarks Admin; the lists refetch. */
export function useSetStaffAdmin() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: { id: number; isPortalAdmin: boolean }): Promise<ApiResult<null>> => staffService.setAdmin(input.id, input.isPortalAdmin), onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }) })
}

/** Deletes a row; the lists refetch. */
export function useDeleteStaff() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => staffService.remove(id), onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }) })
}

/** Saves the Access tab; the access refetches. */
export function useSaveStaffAccess() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StaffAccessInput): Promise<ApiResult<null>> => staffService.saveAccess(input), onSuccess: (_result, input) => client.invalidateQueries({ queryKey: staffKeys.access(input.staffId) }) })
}

/** Downloads the import template. */
export const useDownloadStaffTemplate = () => useMutation({ mutationFn: () => staffService.importTemplate() })

/** Checks an import file (nothing is saved). */
export const useValidateStaffImport = () => useMutation({ mutationFn: (file: File) => staffService.importValidate(file) })

/** Saves the valid rows of an import file; the lists refetch. */
export function useCommitStaffImport() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (file: File) => staffService.importCommit(file), onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }) })
}
