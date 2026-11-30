import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { givingService } from '../services/givingService'
import type {
  DonationInput, DonationSurveyInput, PaymentReturnInput, DonationTarget, DonationValuesInput, FailedDonationQuery, RecurringGivingQuery, ScheduleKey, ScheduleStopInput, SingleGivingQuery,
} from '../types/Giving.types'
import { scheduleKeyText, targetKey } from '../utils/givingUtils'

/** Query keys of the giving module: one place, so a mutation invalidates exactly what it changed. */
export const givingKeys = {
  all: ['giving'] as const,
  form: (target: DonationTarget) => ['giving', 'form', targetKey(target)] as const,
  schedule: (key: ScheduleKey) => ['giving', 'schedule', scheduleKeyText(key)] as const,
  single: (query: SingleGivingQuery) => ['giving', 'single', query] as const,
  recurring: (query: RecurringGivingQuery) => ['giving', 'recurring', query] as const,
  failed: (query: FailedDonationQuery) => ['giving', 'failed', query] as const,
  eventImages: (eventId: number) => ['giving', 'event-images', eventId] as const,
  survey: (eventId: number) => ['giving', 'survey', eventId] as const,
  /** Outside `all`, so a save does not fetch the image files again (an image never changes). */
  eventImage: (eventId: number, imageId: number) => ['giving-event-image', eventId, imageId] as const,
}

/** The Make Donation form of an event or an organisation; idle without a target. */
export const useDonationForm = (target: DonationTarget | undefined) =>
  useQuery({
    queryKey: target ? givingKeys.form(target) : givingKeys.all,
    queryFn: () => givingService.form(target ?? { eventId: 0 }),
    select: (result) => result.data,
    enabled: target !== undefined,
  })

/** A schedule or money pledge opened for edit; idle without one. */
export const useSchedule = (key: ScheduleKey | undefined) =>
  useQuery({
    queryKey: key ? givingKeys.schedule(key) : givingKeys.all,
    queryFn: () => givingService.schedule(key ?? { scheduleId: 0 }),
    select: (result) => result.data,
    enabled: key !== undefined,
  })

/** My Giving, Single Transaction (paged on the server); the previous page stays while the next loads. */
export const useSingleGiving = (query: SingleGivingQuery) =>
  useQuery({ queryKey: givingKeys.single(query), queryFn: () => givingService.singleGiving(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** My Giving, Recurring Transaction: the active or inactive schedules (paged on the server). */
export const useRecurringGiving = (query: RecurringGivingQuery) =>
  useQuery({ queryKey: givingKeys.recurring(query), queryFn: () => givingService.recurringGiving(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Failed Donations, one tab (paged on the server). */
export const useFailedDonations = (query: FailedDonationQuery) =>
  useQuery({ queryKey: givingKeys.failed(query), queryFn: () => givingService.failedDonations(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Every write of the module reads the giving queries and the donor's pledges (a scheduled donation is a money pledge) again. */
function useGivingMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<TResult>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn,
    onSettled: async () => {
      await client.invalidateQueries({ queryKey: givingKeys.all })
      await client.invalidateQueries({ queryKey: ['commitments'] })
    },
  })
}

/** Saves a donation. */
export const useSaveDonation = () => useGivingMutation((input: DonationInput) => givingService.save(input))

/** Updates a schedule or money pledge in place. */
export const useUpdateSchedule = () => useGivingMutation(({ key, input }: { key: ScheduleKey; input: DonationValuesInput }) => givingService.updateSchedule(key, input))

/** Stops a schedule. */
export const useStopSchedule = () => useGivingMutation((input: ScheduleStopInput) => givingService.stopSchedule(input))

/** The images of the event of Make Donation; idle without an event. */
export const useDonationEventImages = (eventId: number | undefined) =>
  useQuery({ queryKey: givingKeys.eventImages(eventId ?? 0), queryFn: () => givingService.eventImages(eventId ?? 0), select: (result) => result.data.images, enabled: Boolean(eventId) })

/** An image file of the event; the page turns it into an object URL. */
export const useDonationEventImage = (eventId: number, imageId: number) =>
  useQuery({ queryKey: givingKeys.eventImage(eventId, imageId), queryFn: () => givingService.eventImage(eventId, imageId), retry: false, staleTime: Infinity })

/** Reads the survey an event offers after a donation, when the payment dialog is closed (always fresh: an answer removes the offer). */
export const useFetchDonationSurvey = () => {
  const client = useQueryClient()
  return (eventId: number) => client.fetchQuery({ queryKey: givingKeys.survey(eventId), queryFn: () => givingService.donationSurvey(eventId), staleTime: 0 })
}

/** Saves the answers of the post-donation survey; the donor's survey lists are read again. */
export const useSaveDonationSurvey = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: DonationSurveyInput) => givingService.saveDonationSurvey(input), onSuccess: () => client.invalidateQueries({ queryKey: ['surveys'] }) })
}

/** Records the return of the MattMoney page; My Giving, the commitments and the wishlist are read again. */
export const usePaymentReturn = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PaymentReturnInput) => givingService.paymentReturn(input),
    onSettled: async () => {
      await client.invalidateQueries({ queryKey: givingKeys.all })
      await client.invalidateQueries({ queryKey: ['wishlist'] })
    },
  })
}
