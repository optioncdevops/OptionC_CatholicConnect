import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { schoolGroupService } from '../services/schoolGroupService'
import type { SchoolGroupInput } from '../types/SchoolGroup.types'
import { toSchoolGroupDetails, toSchoolGroups } from '../utils/schoolGroupUtils'

/** Query keys of the School Group pages. */
export const schoolGroupKeys = {
  all: ['school-groups'] as const,
  list: () => ['school-groups', 'list'] as const,
  details: (id: number) => ['school-groups', 'details', id] as const,
}

/** The groups of the diocese (at most a few dozen, so the list comes whole). */
export const useSchoolGroupList = () =>
  useQuery({ queryKey: schoolGroupKeys.list(), queryFn: () => schoolGroupService.list(), select: (result) => toSchoolGroups(result.data) })

/** The group and the option lists of the add (`undefined` id) or edit page. */
export const useSchoolGroupDetails = (id: number | undefined) =>
  useQuery({ queryKey: schoolGroupKeys.details(id ?? 0), queryFn: () => schoolGroupService.details(id), select: (result) => toSchoolGroupDetails(result.data) })

/** An add (no id) or an update; answers the `ApiResult` for the page's toast. */
export function useSaveSchoolGroup(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SchoolGroupInput): Promise<ApiResult<null>> => (id ? schoolGroupService.update(input) : schoolGroupService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: schoolGroupKeys.all }),
  })
}

export function useDeleteSchoolGroup() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => schoolGroupService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: schoolGroupKeys.all }),
  })
}
