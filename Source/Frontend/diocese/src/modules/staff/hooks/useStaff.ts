import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { staffService } from '../services/staffService'
import type { StaffImportCommitResult, StaffImportPasswordValues, StaffImportResult, StaffInput, StaffQuery } from '../types/Staff.types'

/** Query keys of the staff module: one place, so a mutation invalidates exactly what it changed. */
export const staffKeys = {
  all: ['staff'] as const,
  list: (query: StaffQuery) => ['staff', 'list', query] as const,
  detail: (id: number) => ['staff', 'detail', id] as const,
  options: ['staff', 'options'] as const,
  photo: (id: number) => ['staff', 'photo', id] as const,
}

export const useStaffList = (query: StaffQuery) =>
  useQuery({ queryKey: staffKeys.list(query), queryFn: () => staffService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useStaffMember = (id: number | undefined) =>
  useQuery({ queryKey: staffKeys.detail(id ?? 0), queryFn: () => staffService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useStaffOptions = () => useQuery({ queryKey: staffKeys.options, queryFn: () => staffService.options(), select: (result) => result.data })

/** The photo file, fetched only when the staff member has one. */
export const useStaffPhoto = (id: number | undefined, hasPhoto: boolean) =>
  useQuery({ queryKey: staffKeys.photo(id ?? 0), queryFn: () => staffService.photo(id ?? 0), enabled: Boolean(id) && hasPhoto, staleTime: Infinity, retry: false })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveStaff(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: StaffInput): Promise<ApiResult<number | null>> => (id ? staffService.update(id, input) : staffService.create(input)),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: staffKeys.all })
    },
  })
}

export function useDeleteStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => staffService.remove(id),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: staffKeys.all })
    },
  })
}

/** Uploads the photo of a staff member; the staff member (hasPhoto) and the photo refetch. */
export function useUploadStaffPhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, image }: { id: number; image: File }): Promise<ApiResult<null>> => staffService.uploadPhoto(id, image),
    onSuccess: async (_result, { id }) => {
      await Promise.all([client.invalidateQueries({ queryKey: staffKeys.detail(id) }), client.invalidateQueries({ queryKey: staffKeys.photo(id) })])
    },
  })
}

/** Removes the photo of a staff member. */
export function useRemoveStaffPhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => staffService.removePhoto(id),
    onSuccess: async (_result, id) => {
      client.removeQueries({ queryKey: staffKeys.photo(id) })
      await client.invalidateQueries({ queryKey: staffKeys.detail(id) })
    },
  })
}

/** Downloads the import template; the page saves the returned file. */
export const useDownloadStaffTemplate = () =>
  useMutation({ mutationFn: (): Promise<Blob> => staffService.importTemplate() })

/** Checks the workbook on the server without saving anything. */
export const useValidateStaffImport = () =>
  useMutation({ mutationFn: (file: File): Promise<ApiResult<StaffImportResult>> => staffService.importValidate(file) })

/** Saves the workbook (all rows or none) with the default password; the staff list refetches. */
export function useCommitStaffImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ file, password }: { file: File; password: StaffImportPasswordValues }): Promise<ApiResult<StaffImportCommitResult>> =>
      staffService.importCommit(file, password.defaultPassword, password.confirmPassword),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: staffKeys.all })
    },
  })
}
