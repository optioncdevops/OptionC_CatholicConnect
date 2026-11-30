import { keepPreviousData, useQuery } from '@tanstack/react-query'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { ministryGroupService } from '../services/ministryGroupService'

/** Query keys of the groups: one place. Every key of a group's tab carries the group id and the whole `PageQuery`. */
export const ministryGroupKeys = {
  all: ['ministry-groups'] as const,
  list: (query: PageQuery) => ['ministry-groups', 'list', query] as const,
  detail: (id: number) => ['ministry-groups', 'detail', id] as const,
  members: (id: number, query: PageQuery) => ['ministry-groups', 'members', id, query] as const,
  activities: (id: number, query: PageQuery) => ['ministry-groups', 'activities', id, query] as const,
  meetings: (id: number, query: PageQuery) => ['ministry-groups', 'meetings', id, query] as const,
}

export const useMinistryGroupList = (query: PageQuery) =>
  useQuery({ queryKey: ministryGroupKeys.list(query), queryFn: () => ministryGroupService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useMinistryGroup = (id: number | undefined) =>
  useQuery({ queryKey: ministryGroupKeys.detail(id ?? 0), queryFn: () => ministryGroupService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useMinistryGroupMembers = (id: number, query: PageQuery) =>
  useQuery({ queryKey: ministryGroupKeys.members(id, query), queryFn: () => ministryGroupService.members(id, query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useMinistryGroupActivities = (id: number, query: PageQuery) =>
  useQuery({ queryKey: ministryGroupKeys.activities(id, query), queryFn: () => ministryGroupService.activities(id, query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useMinistryGroupMeetings = (id: number, query: PageQuery) =>
  useQuery({ queryKey: ministryGroupKeys.meetings(id, query), queryFn: () => ministryGroupService.meetings(id, query), select: (result) => result.data, placeholderData: keepPreviousData })
