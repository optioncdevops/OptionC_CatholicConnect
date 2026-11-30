import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { staffService } from '../services/staffService'
import type { StaffInput, StaffQuery, StaffUpdateInput } from '../types/Staff.types'

/** Query keys of the Staff module: one place, so a mutation invalidates the lists, the rows and the photos. The list key holds the whole query. */
export const staffKeys = {
  all: ['staff'] as const,
  list: (query: StaffQuery) => ['staff', 'list', query] as const,
  detail: (id: number) => ['staff', 'detail', id] as const,
  options: ['staff', 'options'] as const,
  photo: (id: number) => ['staff', 'photo', id] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useStaffList = (query: StaffQuery) =>
  useQuery({ queryKey: staffKeys.list(query), queryFn: () => staffService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The staff member of the edit form with the roles held, read from the API every time the form opens (never from a cache). */
export const useStaffMember = (id: number | undefined) =>
  useQuery({ queryKey: staffKeys.detail(id ?? 0), queryFn: () => staffService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The lists of the staff form: read when the form opens and kept. */
export const useStaffOptions = () =>
  useQuery({ queryKey: staffKeys.options, queryFn: () => staffService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** The photo file (only when the staff member has one); the page turns it into an object URL. */
export const useStaffPhoto = (id: number | undefined, hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: staffKeys.photo(id ?? 0), queryFn: () => staffService.photo(id ?? 0), enabled: id !== undefined && hasPhoto === true, retry: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: StaffInput): Promise<ApiResult<number>> => staffService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch and the photo is dropped (it may have changed). */
export function useUpdateStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: StaffUpdateInput): Promise<ApiResult<null>> => staffService.update(input),
    onSuccess: (_result, input) => {
      client.removeQueries({ queryKey: staffKeys.photo(input.id) })
      void client.invalidateQueries({ queryKey: staffKeys.all })
    },
  })
}

/** An archive answers with the `ApiResult` for the page's toast; the staff and archived lists refetch. */
export function useArchiveStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => staffService.archive(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: staffKeys.all })
      void client.invalidateQueries({ queryKey: ['archived-staff'] })
    },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => staffService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: staffKeys.all }),
  })
}
