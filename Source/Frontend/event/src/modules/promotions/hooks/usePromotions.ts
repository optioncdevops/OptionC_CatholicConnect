import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { promotionService } from '../services/promotionService'
import type { InvitationInput, InvitationQuery, InvitationSendResult, PromotionEventPickQuery } from '../types/Promotion.types'

/** Query keys of the promotions module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const promotionKeys = {
  shareLinks: (eventId: number) => ['promotions', 'share-links', eventId] as const,
  invitations: ['promotions', 'invitations'] as const,
  invitationList: (query: InvitationQuery) => ['promotions', 'invitations', query] as const,
  events: (query: PromotionEventPickQuery) => ['promotions', 'events', query] as const,
}

/** The share links of the event. No event, no call. */
export const useShareLinks = (eventId: number | undefined) =>
  useQuery({ queryKey: promotionKeys.shareLinks(eventId ?? 0), queryFn: () => promotionService.shareLinks(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined })

/** One page of the invitation history of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useInvitationList = (query: InvitationQuery) =>
  useQuery({ queryKey: promotionKeys.invitationList(query), queryFn: () => promotionService.invitations(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const usePromotionEventPicks = (query: PromotionEventPickQuery) =>
  useQuery({ queryKey: promotionKeys.events(query), queryFn: () => promotionService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** A send answers with the `ApiResult` (and the counts) for the page's toast; the history refetches. */
export function useSendInvitation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: InvitationInput }): Promise<ApiResult<InvitationSendResult>> => promotionService.send(eventId, input),
    onSuccess: () => client.invalidateQueries({ queryKey: promotionKeys.invitations }),
  })
}
