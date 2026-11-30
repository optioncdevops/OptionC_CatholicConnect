import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { badgeService } from '../services/badgeService'
import type { BadgeEventPickQuery, BadgePeopleQuery, BadgeTemplateInput, PrintBadgesInput } from '../types/Badge.types'

/** Query keys of the badges module: one place, so a mutation invalidates exactly what it changed. The people key holds the whole query. */
export const badgeKeys = {
  people: (query: BadgePeopleQuery) => ['badges', 'people', query] as const,
  templates: ['badges', 'templates'] as const,
  templateList: (eventId: number) => ['badges', 'templates', eventId] as const,
  templateImage: (eventId: number, id: number) => ['badges', 'template-image', eventId, id] as const,
  events: (query: BadgeEventPickQuery) => ['badges', 'events', query] as const,
}

/** One page of the people of the event; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useBadgePeople = (query: BadgePeopleQuery) =>
  useQuery({ queryKey: badgeKeys.people(query), queryFn: () => badgeService.people(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The templates of the event (the system ones first) with the event header. No event (id 0), no call. */
export const useBadgeTemplates = (eventId: number) =>
  useQuery({ queryKey: badgeKeys.templateList(eventId), queryFn: () => badgeService.templates(eventId), select: (result) => result.data, enabled: eventId > 0 })

/** The background image of a template; the thumbnail turns it into an object URL. A template never changes, so it is kept while the page lives. */
export const useBadgeTemplateImage = (eventId: number, id: number, enabled: boolean) =>
  useQuery({ queryKey: badgeKeys.templateImage(eventId, id), queryFn: () => badgeService.templateImage(eventId, id), enabled, staleTime: Infinity, retry: false })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useBadgeEventPicks = (query: BadgeEventPickQuery) =>
  useQuery({ queryKey: badgeKeys.events(query), queryFn: () => badgeService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** A save answers with the `ApiResult` (and the new id) for the page's toast; the template lists refetch. */
export function useSaveBadgeTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: BadgeTemplateInput }): Promise<ApiResult<number>> => badgeService.saveTemplate(eventId, input),
    onSuccess: () => client.invalidateQueries({ queryKey: badgeKeys.templates }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the template lists refetch and the image is dropped from the cache. */
export function useDeleteBadgeTemplate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => badgeService.removeTemplate(eventId, id),
    onSuccess: (_, { eventId, id }) => {
      client.removeQueries({ queryKey: badgeKeys.templateImage(eventId, id) })
      return client.invalidateQueries({ queryKey: badgeKeys.templates })
    },
  })
}

/** The sample badge document of a template (a blob the page opens in a new tab). */
export const usePreviewBadge = () =>
  useMutation({ mutationFn: ({ eventId, templateId }: { eventId: number; templateId: number }): Promise<Blob> => badgeService.preview(eventId, templateId) })

/** The document of the chosen people (a blob the page opens in a new tab). */
export const usePrintBadges = () => useMutation({ mutationFn: (input: PrintBadgesInput): Promise<Blob> => badgeService.print(input) })
