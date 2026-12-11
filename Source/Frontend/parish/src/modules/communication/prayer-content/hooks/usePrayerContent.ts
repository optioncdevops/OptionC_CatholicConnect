import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { prayerContentService } from '../services/prayerContentService'
import type { AdorationHourInput, DailyReadingInput, LiturgicalDayInput, LivestreamEventInput, NovenaInput, ParishVideoInput, PrayerContentQuery, ReadingPlanInput, ResourceInput, ContentPeopleQuery, RosaryGatheringInput } from '../types/PrayerContent.types'

/** Query keys of the Prayer Content module; a list key holds the whole query. */
export const prayerContentKeys = {
  events: ['prayer-content', 'events'] as const,
  eventList: (query: PrayerContentQuery) => ['prayer-content', 'events', query] as const,
  videos: ['prayer-content', 'videos'] as const,
  videoList: (query: PrayerContentQuery) => ['prayer-content', 'videos', query] as const,
  hours: ['prayer-content', 'hours'] as const,
  hourList: (query: PrayerContentQuery) => ['prayer-content', 'hours', query] as const,
  readings: ['prayer-content', 'readings'] as const,
  readingList: (query: PrayerContentQuery) => ['prayer-content', 'readings', query] as const,
  plans: ['prayer-content', 'plans'] as const,
  planList: (query: PrayerContentQuery) => ['prayer-content', 'plans', query] as const,
  plan: (id: number) => ['prayer-content', 'plan', id] as const,
  novenas: ['prayer-content', 'novenas'] as const,
  novenaList: (query: PrayerContentQuery) => ['prayer-content', 'novenas', query] as const,
  days: ['prayer-content', 'days'] as const,
  dayList: (query: PrayerContentQuery) => ['prayer-content', 'days', query] as const,
  resources: ['prayer-content', 'resources'] as const,
  resourceList: (query: PrayerContentQuery) => ['prayer-content', 'resources', query] as const,
  gatherings: ['prayer-content', 'gatherings'] as const,
  gatheringList: (query: PrayerContentQuery) => ['prayer-content', 'gatherings', query] as const,
  novenaMembers: (query: ContentPeopleQuery) => ['prayer-content', 'novena-members', query] as const,
  adorers: (query: ContentPeopleQuery) => ['prayer-content', 'adorers', query] as const,
}

/** One page of the broadcasts; the previous rows stay on screen while the next page loads. */
export const useLivestreamEvents = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.eventList(query), queryFn: () => prayerContentService.listEvents(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the videos. */
export const useParishVideos = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.videoList(query), queryFn: () => prayerContentService.listVideos(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the adoration hours. */
export const useAdorationHours = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.hourList(query), queryFn: () => prayerContentService.listHours(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useSaveLivestreamEvent() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: LivestreamEventInput): Promise<ApiResult<number>> => prayerContentService.saveEvent(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.events }) })
}

export function useDeleteLivestreamEvent() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeEvent(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.events }) })
}

export function useSaveParishVideo() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: ParishVideoInput): Promise<ApiResult<number>> => prayerContentService.saveVideo(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.videos }) })
}

export function useDeleteParishVideo() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeVideo(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.videos }) })
}

export function useSaveAdorationHour() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: AdorationHourInput): Promise<ApiResult<number>> => prayerContentService.saveHour(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.hours }) })
}

export function useDeleteAdorationHour() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeHour(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.hours }) })
}

/** One page of the daily readings. */
export const useDailyReadings = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.readingList(query), queryFn: () => prayerContentService.listReadings(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useSaveDailyReading() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: DailyReadingInput): Promise<ApiResult<number>> => prayerContentService.saveReading(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.readings }) })
}

export function useDeleteDailyReading() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeReading(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.readings }) })
}

/** One page of the reading plans. */
export const useReadingPlans = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.planList(query), queryFn: () => prayerContentService.listPlans(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useSaveReadingPlan() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: ReadingPlanInput): Promise<ApiResult<number>> => prayerContentService.savePlan(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.plans }) })
}

export function useDeleteReadingPlan() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removePlan(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.plans }) })
}

/** One reading plan with its passages, loaded when the Edit dialog opens (always fresh). */
export const useReadingPlan = (id: number) =>
  useQuery({ queryKey: prayerContentKeys.plan(id), queryFn: () => prayerContentService.getPlan(id), select: (result) => result.data, gcTime: 0, enabled: id > 0 })

/** One page of the novenas. */
export const useNovenas = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.novenaList(query), queryFn: () => prayerContentService.listNovenas(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useSaveNovena() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: NovenaInput): Promise<ApiResult<number>> => prayerContentService.saveNovena(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.novenas }) })
}

export function useDeleteNovena() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeNovena(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.novenas }) })
}

/** One page of the liturgical days. */
export const useLiturgicalDays = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.dayList(query), queryFn: () => prayerContentService.listDays(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useSaveLiturgicalDay() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: LiturgicalDayInput): Promise<ApiResult<number>> => prayerContentService.saveDay(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.days }) })
}

export function useDeleteLiturgicalDay() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeDay(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.days }) })
}

/** One page of the resources. */
export const useResources = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.resourceList(query), queryFn: () => prayerContentService.listResources(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useSaveResource() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: ResourceInput): Promise<ApiResult<number>> => prayerContentService.saveResource(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.resources }) })
}

export function useDeleteResource() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeResource(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.resources }) })
}

/** Sends the file of a resource; the member Resources list is refreshed too. */
export function useUploadResourceFile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: { id: number; file: File }): Promise<ApiResult<null>> => prayerContentService.uploadResourceFile(input.id, input.file),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: prayerContentKeys.resources }), client.invalidateQueries({ queryKey: ['resources'] })]),
  })
}

export function useRemoveResourceFile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeResourceFile(id),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: prayerContentKeys.resources }), client.invalidateQueries({ queryKey: ['resources'] })]),
  })
}

/** One page of the rosary gatherings. */
export const useRosaryGatherings = (query: PrayerContentQuery) =>
  useQuery({ queryKey: prayerContentKeys.gatheringList(query), queryFn: () => prayerContentService.listGatherings(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useSaveRosaryGathering() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: RosaryGatheringInput): Promise<ApiResult<number>> => prayerContentService.saveGathering(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.gatherings }) })
}

export function useDeleteRosaryGathering() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerContentService.removeGathering(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.gatherings }) })
}

/** Tells the members who asked to be told that a broadcast is live. */
export function useGoLiveLivestream() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number>> => prayerContentService.goLive(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerContentKeys.events }) })
}

/** One page of the members of a novena. */
export const useNovenaMembers = (query: ContentPeopleQuery) =>
  useQuery({ queryKey: prayerContentKeys.novenaMembers(query), queryFn: () => prayerContentService.listNovenaMembers(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the adorers of an adoration hour. */
export const useAdorationAdorers = (query: ContentPeopleQuery) =>
  useQuery({ queryKey: prayerContentKeys.adorers(query), queryFn: () => prayerContentService.listAdorers(query), select: (result) => result.data, placeholderData: keepPreviousData })
