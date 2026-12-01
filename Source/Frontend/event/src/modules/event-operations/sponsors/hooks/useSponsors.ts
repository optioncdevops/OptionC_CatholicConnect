import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { inKindGiftService } from '@modules/event-operations/in-kind-gifts'
import { sponsorService } from '../services/sponsorService'
import type { SponsorInput, SponsorQuery } from '../types/Sponsor.types'

/** Query keys of the sponsors module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const sponsorKeys = {
  lists: ['sponsors', 'list'] as const,
  list: (query: SponsorQuery) => ['sponsors', 'list', query] as const,
  details: ['sponsors', 'detail'] as const,
  detail: (eventId: number, id: number) => ['sponsors', 'detail', eventId, id] as const,
  types: (eventId: number) => ['sponsors', 'types', eventId] as const,
  inKindItems: (eventId: number) => ['sponsors', 'inKindItems', eventId] as const,
  logo: (eventId: number, id: number, fileName: string) => ['sponsors', 'logo', eventId, id, fileName] as const,
}

/** Refetches the lists and the open sponsor after a change; a logo file is never refetched (a new logo has a new key). */
const invalidateSponsors = async (client: QueryClient): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: sponsorKeys.lists }), client.invalidateQueries({ queryKey: sponsorKeys.details })])
}

/** One page of the sponsors of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useSponsorList = (query: SponsorQuery) =>
  useQuery({ queryKey: sponsorKeys.list(query), queryFn: () => sponsorService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The types of sponsorship of the organisation for the type dropdown (the Sponsorship Types list). No event, no call. */
export const useSponsorshipTypes = (eventId: number) =>
  useQuery({ queryKey: sponsorKeys.types(eventId), queryFn: () => sponsorService.types(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** The in-kind items of the event with their required and received counts, for the item dropdown of an In Kind Gifts donation. Off while the donation is an amount. */
export const useInKindItemOptions = (eventId: number, enabled: boolean) =>
  useQuery({ queryKey: sponsorKeys.inKindItems(eventId), queryFn: () => inKindGiftService.list(eventId), select: (result) => result.data.items, enabled: enabled && eventId > 0, retry: false })

/** The sponsor of the edit form, read from the API every time the page opens (never from a cache). No id, no call. */
export const useSponsor = (eventId: number, id: number | undefined) =>
  useQuery({
    queryKey: sponsorKeys.detail(eventId, id ?? 0),
    queryFn: () => sponsorService.get(eventId, id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The logo file of a sponsor. The stored file name is part of the key, so a replaced logo is fetched again; no logo, no call. */
export const useSponsorLogo = (eventId: number, id: number, fileName: string | null) =>
  useQuery({
    queryKey: sponsorKeys.logo(eventId, id, fileName ?? ''),
    queryFn: () => sponsorService.logo(eventId, id),
    enabled: Boolean(fileName),
    staleTime: Infinity,
    retry: false,
  })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateSponsor() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: SponsorInput }): Promise<ApiResult<number>> => sponsorService.create(eventId, input),
    onSuccess: () => invalidateSponsors(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the sponsors refetch. */
export function useUpdateSponsor() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: SponsorInput }): Promise<ApiResult<null>> => sponsorService.update(eventId, id, input),
    onSuccess: () => invalidateSponsors(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the sponsors refetch. */
export function useDeleteSponsor() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => sponsorService.remove(eventId, id),
    onSuccess: () => invalidateSponsors(client),
  })
}

/** A logo upload answers with the `ApiResult` for the page's toast; the sponsors refetch (the logo file name changes). */
export function useUploadSponsorLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, file }: { eventId: number; id: number; file: File }): Promise<ApiResult<null>> => sponsorService.uploadLogo(eventId, id, file),
    onSuccess: () => invalidateSponsors(client),
  })
}

/** A logo removal answers with the `ApiResult` for the page's toast; the sponsors refetch. */
export function useDeleteSponsorLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => sponsorService.removeLogo(eventId, id),
    onSuccess: () => invalidateSponsors(client),
  })
}
