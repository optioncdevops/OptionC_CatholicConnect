import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { feedbackService } from '../services/feedbackService'
import type { FeedbackListQuery, FeedbackReplyInput, FeedbackSaveInput, MyFeedbackQuery } from '../types/Feedback.types'

/** Query keys of the feedback screens: one place, so a save or a reply reads every list again. */
export const feedbackKeys = {
  all: ['feedback'] as const,
  organizations: () => ['feedback', 'organizations'] as const,
  events: (organizationId: number | undefined) => ['feedback', 'events', organizationId ?? 0] as const,
  mine: (query: MyFeedbackQuery) => ['feedback', 'mine', query] as const,
  donorSummary: (query: FeedbackListQuery) => ['feedback', 'donor-summary', query] as const,
  list: (query: FeedbackListQuery) => ['feedback', 'list', query] as const,
  donors: () => ['feedback', 'donors'] as const,
}

/** The donor's organisations with his feedback counts. */
export const useFeedbackOrganizations = () =>
  useQuery({ queryKey: feedbackKeys.organizations(), queryFn: () => feedbackService.myOrganizations(), select: (result) => result.data })

/** The events of the Events select: the donor's chosen organisation (idle without one), or the Admin's organisation (`organizationId` undefined). */
export const useFeedbackEvents = (organizationId: number | undefined, enabled: boolean) =>
  useQuery({ queryKey: feedbackKeys.events(organizationId), queryFn: () => feedbackService.events(organizationId), select: (result) => result.data, enabled })

/** One page of the donor's feedback of one organisation; idle while the section is closed. */
export const useMyFeedback = (query: MyFeedbackQuery, enabled: boolean) =>
  useQuery({ queryKey: feedbackKeys.mine(query), queryFn: () => feedbackService.mine(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One page of the donor cards of the Admin page. */
export const useFeedbackDonorSummary = (query: FeedbackListQuery) =>
  useQuery({ queryKey: feedbackKeys.donorSummary(query), queryFn: () => feedbackService.donorSummary(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of one donor's feedback (Admin); idle while the card is closed. */
export const useFeedbackList = (query: FeedbackListQuery, enabled: boolean) =>
  useQuery({ queryKey: feedbackKeys.list(query), queryFn: () => feedbackService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** The donors of the Donor List filter (Admin). */
export const useFeedbackDonors = () =>
  useQuery({ queryKey: feedbackKeys.donors(), queryFn: () => feedbackService.donors(), select: (result) => result.data })

/** Posts a feedback and reads the counts and lists again. */
export const useSaveFeedback = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: FeedbackSaveInput) => feedbackService.save(input), onSuccess: () => client.invalidateQueries({ queryKey: feedbackKeys.all }) })
}

/** Replies to a feedback and reads the counts and lists again. */
export const useReplyFeedback = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: FeedbackReplyInput) => feedbackService.reply(input), onSuccess: () => client.invalidateQueries({ queryKey: feedbackKeys.all }) })
}
