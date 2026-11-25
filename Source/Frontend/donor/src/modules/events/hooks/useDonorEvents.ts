import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { donorEventService } from '../services/donorEventService'
import type { DonorEventQuery, EventSettingSaveInput, ShareByEmailInput, ShareToGroupsInput, SocialChannel } from '../types/DonorEvent.types'

/** Query keys of the phase 4 event screens: one place, so a mutation invalidates exactly what it changed. */
export const donorEventKeys = {
  all: ['donor-events'] as const,
  cards: (query: DonorEventQuery) => ['donor-events', 'cards', query] as const,
  details: (eventId: number) => ['donor-events', 'details', eventId] as const,
  upcoming: (query: PageQuery) => ['donor-events', 'upcoming', query] as const,
  settings: (query: PageQuery) => ['donor-events', 'settings', query] as const,
  shareGroups: (eventId: number) => ['donor-events', 'share-groups', eventId] as const,
  /** Outside `all`, so a write does not fetch the image files again (an image never changes). */
  image: (eventId: number, imageId: number) => ['donor-event-images', eventId, imageId] as const,
}

/** One page of the event cards (paged on the server); the previous page stays while the next loads. */
export const useDonorEventCards = (query: DonorEventQuery) =>
  useQuery({ queryKey: donorEventKeys.cards(query), queryFn: () => donorEventService.cards(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The details of an event; idle without one. */
export const useDonorEventDetails = (eventId: number | undefined) =>
  useQuery({ queryKey: donorEventKeys.details(eventId ?? 0), queryFn: () => donorEventService.details(eventId ?? 0), select: (result) => result.data, enabled: Boolean(eventId) })

/** An image file of an event; the page turns it into an object URL. An image never changes, so it is kept once fetched. */
export const useDonorEventImage = (eventId: number, imageId: number) =>
  useQuery({ queryKey: donorEventKeys.image(eventId, imageId), queryFn: () => donorEventService.image(eventId, imageId), retry: false, staleTime: Infinity })

/** Upcoming Events (paged on the server). */
export const useUpcomingEvents = (query: PageQuery) =>
  useQuery({ queryKey: donorEventKeys.upcoming(query), queryFn: () => donorEventService.upcoming(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Event Settings (paged on the server). */
export const useEventSettings = (query: PageQuery) =>
  useQuery({ queryKey: donorEventKeys.settings(query), queryFn: () => donorEventService.settings(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The group picker of a share; only while the group form is open. */
export const useShareGroups = (eventId: number, enabled: boolean) =>
  useQuery({ queryKey: donorEventKeys.shareGroups(eventId), queryFn: () => donorEventService.shareGroups(eventId), select: (result) => result.data, enabled })

/** Interested: adds an event to My Wishlist (the wishlist page reads it again when it opens). */
export const useAddToWishlist = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (eventId: number) => donorEventService.addToWishlist(eventId), onSuccess: () => client.invalidateQueries({ queryKey: ['wishlist'] }) })
}

/** A filled heart clicked: removes the event from My Wishlist (the wishlist and the event lists read it again). */
export const useRemoveFromWishlist = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (wishlistId: number) => donorEventService.removeFromWishlist(wishlistId), onSuccess: () => client.invalidateQueries({ queryKey: ['wishlist'] }) })
}

/** Saves the Event Settings switches and reads the screens again. */
export const useSaveEventSettings = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: EventSettingSaveInput) => donorEventService.saveSettings(input), onSuccess: () => client.invalidateQueries({ queryKey: donorEventKeys.all }) })
}

/** Creates a social share link. */
export const useCreateShareLink = () => useMutation({ mutationFn: ({ eventId, channel }: { eventId: number; channel: SocialChannel }) => donorEventService.createLink(eventId, channel) })

/** Shares an event by e-mail (also Invite Donors). */
export const useShareByEmail = () => useMutation({ mutationFn: (input: ShareByEmailInput) => donorEventService.shareByEmail(input) })

/** Shares an event in groups; the picker of the event is read again. */
export const useShareToGroups = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: ShareToGroupsInput) => donorEventService.shareToGroups(input), onSuccess: (_result, input) => client.invalidateQueries({ queryKey: donorEventKeys.shareGroups(input.eventId) }) })
}
