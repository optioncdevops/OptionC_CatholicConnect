import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { donationService } from '../services/donationService'
import type { ChequeStatusInput, DonationListQuery, DonorDonationsQuery, InHandCreated, InHandInput, OnlineHistoryQuery, PaymentReversed, ReversalKind } from '../types/Donation.types'

/** Query keys of the donation module: one place, so a mutation invalidates exactly what it changed. */
export const donationKeys = {
  all: ['donations'] as const,
  online: (query: DonationListQuery) => ['donations', 'online', query] as const,
  onlineHistory: (query: OnlineHistoryQuery | undefined) => ['donations', 'online-history', query] as const,
  reversal: (donationId: number) => ['donations', 'reversal', donationId] as const,
  inHand: (query: DonationListQuery) => ['donations', 'in-hand', query] as const,
  cheques: (query: DonationListQuery) => ['donations', 'cheques', query] as const,
  donor: (query: DonorDonationsQuery) => ['donations', 'donor', query] as const,
  /** Outside `all`, so a save does not fetch the photo again. */
  donorPhoto: (donorId: number) => ['donation-donor-photo', donorId] as const,
  formData: ['donations', 'form-data'] as const,
  groupMembers: (groupId: number) => ['donations', 'group-members', groupId] as const,
  eventItems: (eventId: number) => ['donations', 'event-items', eventId] as const,
  events: ['donations', 'events'] as const,
}

/** The Online Cash list; `enabled` false keeps it idle while another tab is shown. The previous page stays while the next loads. */
export const useOnlineDonations = (query: DonationListQuery, enabled = true) =>
  useQuery({ queryKey: donationKeys.online(query), queryFn: () => donationService.online(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** The Donation History of one Online Cash row; idle while no row is chosen. */
export const useOnlineHistory = (query: OnlineHistoryQuery | undefined) =>
  useQuery({
    queryKey: donationKeys.onlineHistory(query),
    queryFn: () => donationService.onlineHistory(query ?? { donorTypeId: 1, donorId: 0, eventId: 0 }),
    select: (result) => result.data,
    enabled: query !== undefined,
  })

/** What can be reversed of an online donation; idle without one, always read fresh. */
export const useReversal = (donationId: number | undefined) =>
  useQuery({
    queryKey: donationKeys.reversal(donationId ?? 0),
    queryFn: () => donationService.reversal(donationId ?? 0),
    select: (result) => result.data,
    enabled: Boolean(donationId),
    staleTime: 0,
    retry: false,
  })

export const useInHandDonations = (query: DonationListQuery, enabled = true) =>
  useQuery({ queryKey: donationKeys.inHand(query), queryFn: () => donationService.inHand(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useCheques = (query: DonationListQuery, enabled = true) =>
  useQuery({ queryKey: donationKeys.cheques(query), queryFn: () => donationService.cheques(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One donor and a page of the donor's donations; idle without a donor. */
export const useDonorDonations = (query: DonorDonationsQuery) =>
  useQuery({ queryKey: donationKeys.donor(query), queryFn: () => donationService.donorDonations(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled: query.donorId > 0 })

/** A donor's photo (only when the donor has one); the page turns it into an object URL. */
export const useDonationDonorPhoto = (donorId: number | undefined, hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: donationKeys.donorPhoto(donorId ?? 0), queryFn: () => donationService.donorPhoto(donorId ?? 0), enabled: Boolean(donorId) && hasPhoto === true, retry: false })

/** The pickers of the in-hand form and of the list filters. */
export const useInHandFormData = () =>
  useQuery({ queryKey: donationKeys.formData, queryFn: () => donationService.formData(), select: (result) => result.data })

/** The joined members of a group; idle without a group. */
export const useInHandGroupMembers = (groupId: number | undefined) =>
  useQuery({ queryKey: donationKeys.groupMembers(groupId ?? 0), queryFn: () => donationService.groupMembers(groupId ?? 0), select: (result) => result.data, enabled: Boolean(groupId) })

/** The offered items of an event; idle without an event. */
export const useInHandEventItems = (eventId: number | undefined) =>
  useQuery({ queryKey: donationKeys.eventItems(eventId ?? 0), queryFn: () => donationService.eventItems(eventId ?? 0), select: (result) => result.data, enabled: Boolean(eventId) })

/** The events of the list filter, deleted ones included. */
export const useDonationEvents = () =>
  useQuery({ queryKey: donationKeys.events, queryFn: () => donationService.eventPicker(), select: (result) => result.data })

/** Every mutation of the module refetches the donation queries it may have changed. */
function useDonationMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: donationKeys.all }) })
}

export const useSetChequeStatus = () => useDonationMutation((input: ChequeStatusInput) => donationService.setChequeStatus(input))
export const useCreateInHand = () => useDonationMutation((input: InHandInput): Promise<ApiResult<InHandCreated>> => donationService.createInHand(input))
export const useReversePayment = () => useDonationMutation(({ kind, donationId }: { kind: ReversalKind; donationId: number }): Promise<ApiResult<PaymentReversed>> => donationService.reverse(kind, donationId))
