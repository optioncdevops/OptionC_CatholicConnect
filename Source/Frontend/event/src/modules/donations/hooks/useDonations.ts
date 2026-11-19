import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { donationService } from '../services/donationService'
import type { DonationEventPickQuery, DonationInput, DonationQuery } from '../types/Donation.types'

/** Query keys of the donations module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const donationKeys = {
  lists: ['donations', 'list'] as const,
  list: (query: DonationQuery) => ['donations', 'list', query] as const,
  pledgeLists: ['donations', 'pledges'] as const,
  pledgeList: (query: DonationQuery) => ['donations', 'pledges', query] as const,
  details: ['donations', 'detail'] as const,
  detail: (eventId: number, id: number) => ['donations', 'detail', eventId, id] as const,
  events: (query: DonationEventPickQuery) => ['donations', 'events', query] as const,
}

/** Refetches the lists and the open donation after a change (the total of the event changes with every donation). */
const invalidateDonations = async (client: QueryClient): Promise<void> => {
  await Promise.all([
    client.invalidateQueries({ queryKey: donationKeys.lists }),
    client.invalidateQueries({ queryKey: donationKeys.details }),
  ])
}

/** One page of the donations of the event with the total; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useDonationList = (query: DonationQuery) =>
  useQuery({ queryKey: donationKeys.list(query), queryFn: () => donationService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The donation form (`id` 0 is the blank add form), read from the API every time the dialog opens (never from a cache). No event, no call. */
export const useDonationForm = (eventId: number, id: number) =>
  useQuery({
    queryKey: donationKeys.detail(eventId, id),
    queryFn: () => donationService.get(eventId, id),
    select: (result) => result.data,
    enabled: eventId > 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useDonationEventPicks = (query: DonationEventPickQuery) =>
  useQuery({ queryKey: donationKeys.events(query), queryFn: () => donationService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the donations refetch. */
export function useCreateDonation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: DonationInput }): Promise<ApiResult<number>> => donationService.create(eventId, input),
    onSuccess: () => invalidateDonations(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the donations refetch. */
export function useUpdateDonation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: DonationInput }): Promise<ApiResult<null>> => donationService.update(eventId, id, input),
    onSuccess: () => invalidateDonations(client),
  })
}

/** One page of the pledges visitors made to the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const usePledgeList = (query: DonationQuery) =>
  useQuery({ queryKey: donationKeys.pledgeList(query), queryFn: () => donationService.pledges(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** A pledge delete answers with the `ApiResult` for the page's toast; the pledges refetch. */
export function useDeletePledge() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => donationService.removePledge(eventId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: donationKeys.pledgeLists }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the donations refetch. */
export function useDeleteDonation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => donationService.remove(eventId, id),
    onSuccess: () => invalidateDonations(client),
  })
}
