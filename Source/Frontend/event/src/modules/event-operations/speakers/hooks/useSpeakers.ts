import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { speakerService } from '../services/speakerService'
import type { ExistingUserQuery, SpeakerEventPickQuery, SpeakerInput, SpeakerQuery } from '../types/Speaker.types'

/** Query keys of the speakers module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const speakerKeys = {
  lists: ['speakers', 'list'] as const,
  list: (query: SpeakerQuery) => ['speakers', 'list', query] as const,
  details: ['speakers', 'detail'] as const,
  detail: (eventId: number, id: number) => ['speakers', 'detail', eventId, id] as const,
  users: ['speakers', 'users'] as const,
  usersPage: (query: ExistingUserQuery) => ['speakers', 'users', query] as const,
  logo: (eventId: number, id: number, fileName: string) => ['speakers', 'logo', eventId, id, fileName] as const,
  events: (query: SpeakerEventPickQuery) => ['speakers', 'events', query] as const,
}

/** Refetches the lists, the open speaker and the user picker after a change; a logo file is never refetched (a new logo has a new key). */
const invalidateSpeakers = async (client: QueryClient): Promise<void> => {
  await Promise.all([
    client.invalidateQueries({ queryKey: speakerKeys.lists }),
    client.invalidateQueries({ queryKey: speakerKeys.details }),
    client.invalidateQueries({ queryKey: speakerKeys.users }),
  ])
}

/** One page of the speakers of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useSpeakerList = (query: SpeakerQuery) =>
  useQuery({ queryKey: speakerKeys.list(query), queryFn: () => speakerService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The speaker of the edit form, read from the API every time the page opens (never from a cache). No id, no call. */
export const useSpeaker = (eventId: number, id: number | undefined) =>
  useQuery({
    queryKey: speakerKeys.detail(eventId, id ?? 0),
    queryFn: () => speakerService.get(eventId, id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The first page of the users of the parish that match the typed text, for the "Existing User" picker. Only asked while `enabled`. */
export const useExistingUsers = (query: ExistingUserQuery, enabled: boolean) =>
  useQuery({ queryKey: speakerKeys.usersPage(query), queryFn: () => speakerService.existingUsers(query), select: (result) => result.data.items, placeholderData: keepPreviousData, enabled })

/** The logo file of a speaker. The stored file name is part of the key, so a replaced logo is fetched again; no logo, no call. */
export const useSpeakerLogo = (eventId: number, id: number, fileName: string | null) =>
  useQuery({
    queryKey: speakerKeys.logo(eventId, id, fileName ?? ''),
    queryFn: () => speakerService.logo(eventId, id),
    enabled: Boolean(fileName),
    staleTime: Infinity,
    retry: false,
  })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useSpeakerEventPicks = (query: SpeakerEventPickQuery) =>
  useQuery({ queryKey: speakerKeys.events(query), queryFn: () => speakerService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateSpeaker() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: SpeakerInput }): Promise<ApiResult<number>> => speakerService.create(eventId, input),
    onSuccess: () => invalidateSpeakers(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the speakers refetch. */
export function useUpdateSpeaker() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: SpeakerInput }): Promise<ApiResult<null>> => speakerService.update(eventId, id, input),
    onSuccess: () => invalidateSpeakers(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the speakers refetch. */
export function useDeleteSpeaker() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => speakerService.remove(eventId, id),
    onSuccess: () => invalidateSpeakers(client),
  })
}

/** A logo upload answers with the `ApiResult` for the page's toast; the speakers refetch (the logo file name changes). */
export function useUploadSpeakerLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, file }: { eventId: number; id: number; file: File }): Promise<ApiResult<null>> => speakerService.uploadLogo(eventId, id, file),
    onSuccess: () => invalidateSpeakers(client),
  })
}

/** A logo removal answers with the `ApiResult` for the page's toast; the speakers refetch. */
export function useDeleteSpeakerLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => speakerService.removeLogo(eventId, id),
    onSuccess: () => invalidateSpeakers(client),
  })
}
