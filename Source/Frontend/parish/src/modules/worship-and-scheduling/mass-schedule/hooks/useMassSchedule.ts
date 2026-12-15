import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { massScheduleService } from '../services/massScheduleService'
import type { MassScheduleInput, MassScheduleUpdateInput } from '../types/MassSchedule.types'

/** Query keys of the Mass Schedule module: one place, so a mutation refreshes the churches, the schedules, the places and the options. */
export const massScheduleKeys = {
  all: ['mass-schedule'] as const,
  churches: ['mass-schedule', 'churches'] as const,
  schedule: (churchId: number) => ['mass-schedule', 'schedule', churchId] as const,
  detail: (id: number) => ['mass-schedule', 'detail', id] as const,
  options: ['mass-schedule', 'options'] as const,
  places: ['mass-schedule', 'places'] as const,
}

/** The churches with their schedule counts as the API answers them (the parish and its mission parishes; the page keeps the parish's own). */
export const useMassChurches = () =>
  useQuery({ queryKey: massScheduleKeys.churches, queryFn: () => massScheduleService.churches(), select: (result) => result.data })

/** The schedule of one church, one row per time. */
export const useMassScheduleRows = (churchId: number) =>
  useQuery({ queryKey: massScheduleKeys.schedule(churchId), queryFn: () => massScheduleService.schedule(churchId), select: (result) => result.data })

/** One schedule of the form, read from the API every time the form opens. */
export const useMassSchedule = (id: number | undefined) =>
  useQuery({ queryKey: massScheduleKeys.detail(id ?? 0), queryFn: () => massScheduleService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The lists of the form. */
export const useMassScheduleOptions = () =>
  useQuery({ queryKey: massScheduleKeys.options, queryFn: () => massScheduleService.options(), select: (result) => result.data })

/** The places of the parish with their usage. */
export const useMassPlaces = () =>
  useQuery({ queryKey: massScheduleKeys.places, queryFn: () => massScheduleService.places(), select: (result) => result.data })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; everything refetches. */
export function useCreateMassSchedule() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MassScheduleInput): Promise<ApiResult<number>> => massScheduleService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: massScheduleKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; everything refetches. */
export function useUpdateMassSchedule() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MassScheduleUpdateInput): Promise<ApiResult<null>> => massScheduleService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: massScheduleKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; everything refetches. */
export function useDeleteMassSchedule() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => massScheduleService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: massScheduleKeys.all }),
  })
}

/** A place add or rename answers with the `ApiResult`; everything refetches. */
export function useSaveMassPlace() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, name }: { id: number; name: string }): Promise<ApiResult<number | null>> => massScheduleService.savePlace(id, name),
    onSuccess: () => client.invalidateQueries({ queryKey: massScheduleKeys.all }),
  })
}

/**
 * A place added from the + of the Add Time dialog: only the place lists refetch (the form options and the Places card), before it answers, so the dialog can select the
 * new place; the schedule being edited is not fetched again, which would reset the form and lose the times not saved yet.
 */
export function useCreateMassPlace() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (name: string): Promise<ApiResult<number | null>> => massScheduleService.savePlace(0, name),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: massScheduleKeys.options }), client.invalidateQueries({ queryKey: massScheduleKeys.places })]),
  })
}

/** A place delete answers with the `ApiResult`; everything refetches. */
export function useDeleteMassPlace() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => massScheduleService.removePlace(id),
    onSuccess: () => client.invalidateQueries({ queryKey: massScheduleKeys.all }),
  })
}