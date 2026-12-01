import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { eventService } from '../services/eventService'
import type { ContactPickQuery, CoordinatorQuery, EventContactsInput, EventGreetingsInput, EventModuleFlags, EventInput, EventQuery } from '../types/Event.types'

/** Query keys of the events module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const eventKeys = {
  lists: ['events', 'list'] as const,
  list: (query: EventQuery) => ['events', 'list', query] as const,
  details: ['events', 'detail'] as const,
  detail: (id: number) => ['events', 'detail', id] as const,
  options: ['events', 'options'] as const,
  coordinators: (query: CoordinatorQuery) => ['events', 'coordinators', query] as const,
  contactPicks: (query: ContactPickQuery) => ['events', 'contactPicks', query] as const,
  modules: (eventId: number) => ['events', 'modules', eventId] as const,
  eventContacts: (eventId: number) => ['events', 'contacts', eventId] as const,
  image: (eventId: number, imageId: number) => ['events', 'image', eventId, imageId] as const,
  logo: (eventId: number, fileName: string) => ['events', 'logo', eventId, fileName] as const,
}

/** Refetches the lists and the open events after a change; the image and logo files are never refetched (they do not change under the same key). */
export const invalidateEvents = async (client: QueryClient): Promise<void> => {
  // The event band and the tab switches of the pages of an event hold their own copy of the event (mode, dates, status): they refetch too, so a changed event shows on its tabs at once.
  await Promise.all([
    client.invalidateQueries({ queryKey: eventKeys.lists }),
    client.invalidateQueries({ queryKey: eventKeys.details }),
    client.invalidateQueries({ queryKey: ['events', 'band'] }),
    client.invalidateQueries({ queryKey: ['events', 'switches'] }),
  ])
}

/** One page of the chosen tab; the previous rows stay on screen while the next page loads. */
export const useEventList = (query: EventQuery) =>
  useQuery({ queryKey: eventKeys.list(query), queryFn: () => eventService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The event of the form and the view page, read from the API every time the page opens (never from a cache, so the form always shows what is stored). */
export const useEvent = (id: number | undefined) =>
  useQuery({
    queryKey: eventKeys.detail(id ?? 0),
    queryFn: () => eventService.get(id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The lists of the event form (lookups of the parish and time zones). */
export const useEventOptions = (enabled = true) =>
  useQuery({ queryKey: eventKeys.options, queryFn: () => eventService.options(), select: (result) => result.data, refetchOnWindowFocus: false, enabled })

/** The first page of the coordinators that match the typed text; the previous page stays while the next one loads. */
export const useCoordinators = (query: CoordinatorQuery) =>
  useQuery({ queryKey: eventKeys.coordinators(query), queryFn: () => eventService.coordinators(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** The first page of the directory contacts that match the typed text; the previous page stays while the next one loads. */
export const useContactPicks = (query: ContactPickQuery) =>
  useQuery({ queryKey: eventKeys.contactPicks(query), queryFn: () => eventService.contactPicks(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** The contacts chosen for an event, read from the API every time the form opens. */
export const useEventContacts = (eventId: number | undefined) =>
  useQuery({ queryKey: eventKeys.eventContacts(eventId ?? 0), queryFn: () => eventService.eventContacts(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined, gcTime: 0, refetchOnWindowFocus: false })

/** The module switches of an event, read from the API every time the form opens. */
export const useEventModules = (eventId: number | undefined) =>
  useQuery({ queryKey: eventKeys.modules(eventId ?? 0), queryFn: () => eventService.modules(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined, gcTime: 0, refetchOnWindowFocus: false })

/** Saves the module switches of an event (an add or an edit of the event form). */
export function useSaveEventModules() {
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: EventModuleFlags }): Promise<ApiResult<null>> => eventService.saveModules(eventId, input),
  })
}

/** Saves the contacts of an event; answers with the `ApiResult`, and the chosen list refetches. */
export function useSaveEventContacts() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: EventContactsInput): Promise<ApiResult<null>> => eventService.saveEventContacts(input),
    onSuccess: (_result, input) => client.invalidateQueries({ queryKey: eventKeys.eventContacts(input.eventId) }),
  })
}

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: EventInput): Promise<ApiResult<number>> => eventService.create(input),
    onSuccess: () => invalidateEvents(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the events refetch. */
export function useUpdateEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: EventInput }): Promise<ApiResult<null>> => eventService.update(id, input),
    onSuccess: () => invalidateEvents(client),
  })
}

/** An archive answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useArchiveEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => eventService.archive(id),
    onSuccess: () => invalidateEvents(client),
  })
}

/** A restore answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useRestoreEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => eventService.restore(id),
    onSuccess: () => invalidateEvents(client),
  })
}

/** A copy answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCopyEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<number>> => eventService.copy(id),
    onSuccess: () => invalidateEvents(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => eventService.remove(id),
    onSuccess: () => invalidateEvents(client),
  })
}

/** A status change answers with the `ApiResult` for the page's toast; the events refetch (the event may become locked or open again). */
export function useUpdateEventStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, statusId }: { id: number; statusId: number }): Promise<ApiResult<null>> => eventService.setStatus(id, { statusId }),
    onSuccess: () => invalidateEvents(client),
  })
}

/** A greetings save answers with the `ApiResult` for the page's toast; the event refetches. */
export function useUpdateGreetings() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: EventGreetingsInput }): Promise<ApiResult<null>> => eventService.setGreetings(id, input),
    onSuccess: () => invalidateEvents(client),
  })
}

