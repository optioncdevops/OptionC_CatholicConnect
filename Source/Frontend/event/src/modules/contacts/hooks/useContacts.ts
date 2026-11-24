import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { contactService } from '../services/contactService'
import type { ContactEventPickQuery, ContactInput, ContactQuery } from '../types/Contact.types'

/** Query keys of the contacts module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const contactKeys = {
  lists: ['contacts', 'list'] as const,
  list: (query: ContactQuery) => ['contacts', 'list', query] as const,
  details: ['contacts', 'detail'] as const,
  detail: (id: number) => ['contacts', 'detail', id] as const,
  events: (query: ContactEventPickQuery) => ['contacts', 'events', query] as const,
}

/** Refetches the contacts and the open contact after a change. */
const invalidateContacts = async (client: QueryClient): Promise<void> => {
  await Promise.all([
    client.invalidateQueries({ queryKey: contactKeys.lists }),
    client.invalidateQueries({ queryKey: contactKeys.details }),
  ])
}

/** One page of the contacts of the parish; the previous rows stay on screen while the next page loads. */
export const useContactList = (query: ContactQuery) =>
  useQuery({ queryKey: contactKeys.list(query), queryFn: () => contactService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The contact form (`id` 0 is the blank add form), read from the API every time the page opens (never from a cache). */
export const useContactForm = (id: number) =>
  useQuery({
    queryKey: contactKeys.detail(id),
    queryFn: () => contactService.get(id),
    select: (result) => result.data,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ContactInput): Promise<ApiResult<number>> => contactService.create(input),
    onSuccess: () => invalidateContacts(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: ContactInput }): Promise<ApiResult<null>> => contactService.update(id, input),
    onSuccess: () => invalidateContacts(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => contactService.remove(id),
    onSuccess: () => invalidateContacts(client),
  })
}

/** The favourite toggle of a contact answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useSetContactFavourite() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, isFavourite }: { id: number; isFavourite: boolean }): Promise<ApiResult<null>> => contactService.setContactFavourite(id, isFavourite),
    onSuccess: () => invalidateContacts(client),
  })
}

/** One page of the events of the parish for the event picker; the previous rows stay while the search changes. */
export const useContactEventPicks = (query: ContactEventPickQuery) =>
  useQuery({ queryKey: contactKeys.events(query), queryFn: () => contactService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })
