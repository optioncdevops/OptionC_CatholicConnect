import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { checklistService } from '../services/checklistService'
import type { ChecklistEventPickQuery, ChecklistOrderInput, ChecklistTaskInput } from '../types/Checklist.types'

/** Query keys of the checklist module: one place, so a mutation invalidates exactly what it changed. */
export const checklistKeys = {
  lists: ['checklist', 'list'] as const,
  list: (eventId: number) => ['checklist', 'list', eventId] as const,
  details: ['checklist', 'detail'] as const,
  detail: (eventId: number, id: number) => ['checklist', 'detail', eventId, id] as const,
  events: (query: ChecklistEventPickQuery) => ['checklist', 'events', query] as const,
}

/** Refetches the checklist and the open task after a change. */
const invalidateChecklist = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: checklistKeys.lists }), client.invalidateQueries({ queryKey: checklistKeys.details })])
}

/** The whole checklist of the event (at most 500 tasks). No event (id 0), no call. */
export const useChecklist = (eventId: number) =>
  useQuery({ queryKey: checklistKeys.list(eventId), queryFn: () => checklistService.list(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** The task form (`id` 0 is the blank add form), read from the API every time the dialog opens (never from a cache). */
export const useTaskForm = (eventId: number, id: number) =>
  useQuery({
    queryKey: checklistKeys.detail(eventId, id),
    queryFn: () => checklistService.get(eventId, id),
    select: (result) => result.data,
    enabled: eventId > 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useChecklistEventPicks = (query: ChecklistEventPickQuery) =>
  useQuery({ queryKey: checklistKeys.events(query), queryFn: () => checklistService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the checklist refetches. */
export function useCreateTask() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: ChecklistTaskInput }): Promise<ApiResult<number>> => checklistService.create(eventId, input),
    onSuccess: () => invalidateChecklist(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the checklist refetches. */
export function useUpdateTask() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: ChecklistTaskInput }): Promise<ApiResult<null>> => checklistService.update(eventId, id, input),
    onSuccess: () => invalidateChecklist(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the checklist refetches. */
export function useDeleteTask() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => checklistService.remove(eventId, id),
    onSuccess: () => invalidateChecklist(client),
  })
}

/** The completion toggle answers with the `ApiResult` for the page's toast; the checklist refetches. */
export function useSetTaskCompleted() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, isCompleted }: { eventId: number; id: number; isCompleted: boolean }): Promise<ApiResult<null>> => checklistService.setCompleted(eventId, id, isCompleted),
    onSuccess: () => invalidateChecklist(client),
  })
}

/** The important toggle answers with the `ApiResult` for the page's toast; the checklist refetches. */
export function useSetTaskImportant() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, isImportant }: { eventId: number; id: number; isImportant: boolean }): Promise<ApiResult<null>> => checklistService.setImportant(eventId, id, isImportant),
    onSuccess: () => invalidateChecklist(client),
  })
}

/** The status dropdown of a row answers with the `ApiResult` for the page's toast; the checklist refetches. */
export function useSetTaskStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, taskStatus }: { eventId: number; id: number; taskStatus: number }): Promise<ApiResult<null>> => checklistService.setStatus(eventId, id, taskStatus),
    onSuccess: () => invalidateChecklist(client),
  })
}

/** The save of the order answers with the `ApiResult` for the page's toast; the checklist refetches. */
export function useSaveTaskOrder() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: ChecklistOrderInput }): Promise<ApiResult<null>> => checklistService.saveOrder(eventId, input),
    onSuccess: () => invalidateChecklist(client),
  })
}
