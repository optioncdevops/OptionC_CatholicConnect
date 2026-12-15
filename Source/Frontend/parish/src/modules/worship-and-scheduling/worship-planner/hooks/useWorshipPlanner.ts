import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import {
  rehearsalService, worshipItemService, worshipRoleService, worshipServiceService, worshipSettingService, worshipTeamService, worshipTemplateService,
} from '../services/worshipPlannerService'
import type {
  RehearsalInput, RehearsalUpdateInput, WorshipItemInput, WorshipItemUpdateInput, WorshipServiceCloneInput, WorshipServiceInput, WorshipServiceQuery,
  WorshipServiceUpdateInput, WorshipSettingInput, WorshipTeamBaseInput, WorshipTeamUpdateInput,
} from '../types/WorshipPlanner.types'

/** Query keys of the worship planner: one root, so a save refreshes every list of the planner (services, templates, teams, items, rehearsals, roles). */
export const worshipKeys = {
  all: ['worship-planner'] as const,
  services: (query: WorshipServiceQuery) => ['worship-planner', 'services', query] as const,
  templates: (query: WorshipServiceQuery) => ['worship-planner', 'templates', query] as const,
  service: (id: number) => ['worship-planner', 'service', id] as const,
  defaults: ['worship-planner', 'defaults'] as const,
  setting: ['worship-planner', 'setting'] as const,
  items: (serviceId: number) => ['worship-planner', 'items', serviceId] as const,
  item: (id: number) => ['worship-planner', 'item', id] as const,
  itemOptions: (serviceId: number) => ['worship-planner', 'item-options', serviceId] as const,
  rehearsals: (serviceId: number) => ['worship-planner', 'rehearsals', serviceId] as const,
  rehearsalOptions: (serviceId: number) => ['worship-planner', 'rehearsal-options', serviceId] as const,
  teams: (serviceId: number | undefined) => ['worship-planner', 'teams', serviceId ?? 0] as const,
  team: (serviceId: number | undefined, id: number) => ['worship-planner', 'team', serviceId ?? 0, id] as const,
  teamOptions: (serviceId: number | undefined) => ['worship-planner', 'team-options', serviceId ?? 0] as const,
  teamUsers: (serviceId: number | undefined, roleId: number | undefined) => ['worship-planner', 'team-users', serviceId ?? 0, roleId ?? 0] as const,
  roles: ['worship-planner', 'roles'] as const,
}

/** Refreshes every list of the planner after a save. */
const useInvalidateAll = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: worshipKeys.all })
}

//#region Services and templates
/** One page of the services; the previous rows stay on screen while the next page loads. */
export const useWorshipServices = (query: WorshipServiceQuery) =>
  useQuery({ queryKey: worshipKeys.services(query), queryFn: () => worshipServiceService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the templates. */
export const useWorshipTemplates = (query: WorshipServiceQuery) =>
  useQuery({ queryKey: worshipKeys.templates(query), queryFn: () => worshipTemplateService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One service of the form (the edited service, or the source of a copy), read from the API every time the form opens. */
export const useWorshipService = (id: number | undefined) =>
  useQuery({ queryKey: worshipKeys.service(id ?? 0), queryFn: () => worshipServiceService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The default times of the parish for the service form and the rehearsal dialog (P48). */
export const useWorshipDefaults = () =>
  useQuery({ queryKey: worshipKeys.defaults, queryFn: () => worshipServiceService.options(), select: (result) => result.data })

export function useCreateWorshipService() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (input: WorshipServiceInput): Promise<ApiResult<number>> => worshipServiceService.create(input), onSuccess: invalidate })
}

export function useUpdateWorshipService() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (input: WorshipServiceUpdateInput): Promise<ApiResult<null>> => worshipServiceService.update(input), onSuccess: invalidate })
}

export function useCloneWorshipService() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (input: WorshipServiceCloneInput): Promise<ApiResult<number>> => worshipServiceService.clone(input), onSuccess: invalidate })
}

export function useDeleteWorshipService() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => worshipServiceService.remove(id), onSuccess: invalidate })
}

export function useRemoveWorshipTemplate() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => worshipTemplateService.remove(id), onSuccess: invalidate })
}
//#endregion

//#region Settings
/** The settings of the parish (feature 89). */
export const useWorshipSetting = () =>
  useQuery({ queryKey: worshipKeys.setting, queryFn: () => worshipSettingService.get(), select: (result) => result.data })

export function useSaveWorshipSetting() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (input: WorshipSettingInput): Promise<ApiResult<null>> => worshipSettingService.save(input), onSuccess: invalidate })
}
//#endregion

//#region Schedule items and rehearsals
export const useWorshipItems = (serviceId: number) =>
  useQuery({ queryKey: worshipKeys.items(serviceId), queryFn: () => worshipItemService.list(serviceId), select: (result) => result.data })

/** One item of the dialog, read every time the dialog opens. */
export const useWorshipItem = (id: number | undefined) =>
  useQuery({ queryKey: worshipKeys.item(id ?? 0), queryFn: () => worshipItemService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export const useWorshipItemOptions = (serviceId: number) =>
  useQuery({ queryKey: worshipKeys.itemOptions(serviceId), queryFn: () => worshipItemService.options(serviceId), select: (result) => result.data })

export function useSaveWorshipItem() {
  const invalidate = useInvalidateAll()
  return useMutation({
    mutationFn: (input: { id?: number; create: WorshipItemInput }): Promise<ApiResult<number | null>> =>
      input.id === undefined ? worshipItemService.create(input.create) : worshipItemService.update({ ...input.create, id: input.id } satisfies WorshipItemUpdateInput),
    onSuccess: invalidate,
  })
}

export function useDeleteWorshipItem() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => worshipItemService.remove(id), onSuccess: invalidate })
}

export const useRehearsals = (serviceId: number) =>
  useQuery({ queryKey: worshipKeys.rehearsals(serviceId), queryFn: () => rehearsalService.list(serviceId), select: (result) => result.data })

export const useRehearsalOptions = (serviceId: number) =>
  useQuery({ queryKey: worshipKeys.rehearsalOptions(serviceId), queryFn: () => rehearsalService.options(serviceId), select: (result) => result.data })

export function useSaveRehearsal() {
  const invalidate = useInvalidateAll()
  return useMutation({
    mutationFn: (input: { id?: number; create: RehearsalInput }): Promise<ApiResult<number | null>> =>
      input.id === undefined ? rehearsalService.create(input.create) : rehearsalService.update({ ...input.create, id: input.id } satisfies RehearsalUpdateInput),
    onSuccess: invalidate,
  })
}

export function useDeleteRehearsal() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => rehearsalService.remove(id), onSuccess: invalidate })
}
//#endregion

//#region Teams and roles
/** The teams of the parish (`serviceId` undefined) or of one service. */
export const useWorshipTeams = (serviceId: number | undefined) =>
  useQuery({ queryKey: worshipKeys.teams(serviceId), queryFn: () => worshipTeamService.list(serviceId), select: (result) => result.data })

/** One team of the form, read every time the form opens. */
export const useWorshipTeam = (serviceId: number | undefined, id: number | undefined) =>
  useQuery({
    queryKey: worshipKeys.team(serviceId, id ?? 0),
    queryFn: () => worshipTeamService.get(serviceId, id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
  })

export const useWorshipTeamOptions = (serviceId: number | undefined) =>
  useQuery({ queryKey: worshipKeys.teamOptions(serviceId), queryFn: () => worshipTeamService.options(serviceId), select: (result) => result.data })

/** The active users of the parish for the member dialog, filtered on the server by the sign-in role. */
export const useWorshipTeamUsers = (serviceId: number | undefined, roleId: number | undefined) =>
  useQuery({ queryKey: worshipKeys.teamUsers(serviceId, roleId), queryFn: () => worshipTeamService.users(serviceId, roleId), select: (result) => result.data })

export function useSaveWorshipTeam() {
  const invalidate = useInvalidateAll()
  return useMutation({
    mutationFn: (input: { id?: number; body: WorshipTeamBaseInput }): Promise<ApiResult<number | null>> =>
      input.id === undefined ? worshipTeamService.create(input.body) : worshipTeamService.update({ ...input.body, id: input.id } satisfies WorshipTeamUpdateInput),
    onSuccess: invalidate,
  })
}

export function useDeleteWorshipTeam(serviceId: number | undefined) {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => worshipTeamService.remove(serviceId, id), onSuccess: invalidate })
}

export const useWorshipRoles = () =>
  useQuery({ queryKey: worshipKeys.roles, queryFn: () => worshipRoleService.list(), select: (result) => result.data })

export function useSaveWorshipRole() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: ({ id, name }: { id: number; name: string }): Promise<ApiResult<number | null>> => worshipRoleService.save(id, name), onSuccess: invalidate })
}

/**
 * A role added from the + of the Add Member dialog: only the role lists refetch (the Roles card and the team form options), before it answers, so the dialog can select
 * the new role; the team being edited is not fetched again, which would reset the form and lose the members not saved yet.
 */
export function useCreateWorshipRole() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (name: string): Promise<ApiResult<number | null>> => worshipRoleService.save(0, name),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: worshipKeys.roles }), client.invalidateQueries({ queryKey: ['worship-planner', 'team-options'] })]),
  })
}

export function useDeleteWorshipRole() {
  const invalidate = useInvalidateAll()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => worshipRoleService.remove(id), onSuccess: invalidate })
}
//#endregion