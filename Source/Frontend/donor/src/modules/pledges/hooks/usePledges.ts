import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { pledgeService } from '../services/pledgeService'
import type { PledgeConfirmInput, PledgeConfirmRouteState, PledgeConfirmed, PledgeListQuery, PledgeStatusQuery } from '../types/Pledge.types'

/** The query when no pledge was chosen (the confirmation query stays idle with it). */
const NO_PLEDGE: PledgeConfirmRouteState = { donorId: 0, eventId: 0, donorTypeId: 1 }

/** Query keys of the pledge module: one place, so a mutation invalidates exactly what it changed. */
export const pledgeKeys = {
  all: ['pledges'] as const,
  list: (query: PledgeListQuery) => ['pledges', 'list', query] as const,
  status: (query: PledgeStatusQuery) => ['pledges', 'status', query] as const,
  confirmation: (query: PledgeConfirmRouteState | undefined) => ['pledges', 'confirmation', query] as const,
  events: ['pledges', 'events'] as const,
  /** Outside `all`, so a confirm does not fetch the files again. */
  donorPhoto: (donorId: number) => ['pledge-donor-photo', donorId] as const,
  eventImage: (eventId: number, imageId: number) => ['pledge-event-images', eventId, imageId] as const,
}

/** The Pledges tab; the previous page stays while the next loads. */
export const usePledgeList = (query: PledgeListQuery) =>
  useQuery({ queryKey: pledgeKeys.list(query), queryFn: () => pledgeService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The Pledge Status tab; the previous page stays while the next loads. */
export const usePledgeStatus = (query: PledgeStatusQuery) =>
  useQuery({ queryKey: pledgeKeys.status(query), queryFn: () => pledgeService.status(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Confirm Donation; idle without a pledge. */
export const usePledgeConfirmation = (query: PledgeConfirmRouteState | undefined) =>
  useQuery({
    queryKey: pledgeKeys.confirmation(query),
    queryFn: () => pledgeService.confirmation(query ?? NO_PLEDGE),
    select: (result) => result.data,
    enabled: query !== undefined,
  })

/** The events of the filters, deleted ones included. */
export const usePledgeEvents = () =>
  useQuery({ queryKey: pledgeKeys.events, queryFn: () => pledgeService.eventPicker(), select: (result) => result.data })

/** A donor's photo (only when the donor has one); the page turns it into an object URL. */
export const usePledgeDonorPhoto = (donorId: number | undefined, hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: pledgeKeys.donorPhoto(donorId ?? 0), queryFn: () => pledgeService.donorPhoto(donorId ?? 0), enabled: Boolean(donorId) && hasPhoto === true, retry: false })

/** An image file of an event; kept once fetched (an image never changes). */
export const usePledgeEventImage = (eventId: number, imageId: number) =>
  useQuery({ queryKey: pledgeKeys.eventImage(eventId, imageId), queryFn: () => pledgeService.eventImage(eventId, imageId), retry: false, staleTime: Infinity })

/** Confirms received pledges and refetches the pledge queries. */
export const useConfirmPledges = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PledgeConfirmInput): Promise<ApiResult<PledgeConfirmed>> => pledgeService.confirm(input),
    onSuccess: () => client.invalidateQueries({ queryKey: pledgeKeys.all }),
  })
}
