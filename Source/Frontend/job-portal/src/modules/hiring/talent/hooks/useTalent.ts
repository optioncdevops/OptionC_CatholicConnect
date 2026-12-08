import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { talentService } from '../services/talentService'
import type { InvitationInput, InviteJobQuery, NewIdAnswer, SentInvitationQuery, TalentJobQuery, TalentPlaceQuery, TalentQuery } from '../types/Talent.types'

/** Query keys of the talent module; a list key holds the whole query. */
export const talentKeys = {
  all: ['talent'] as const,
  filters: ['talent', 'filters'] as const,
  places: (query: TalentPlaceQuery) => ['talent', 'places', query] as const,
  search: (query: TalentQuery) => ['talent', 'search', query] as const,
  profile: (id: number) => ['talent', 'profile', id] as const,
  inviteJobs: (query: InviteJobQuery) => ['talent', 'inviteJobs', query] as const,
  sent: (query: SentInvitationQuery) => ['talent', 'sent', query] as const,
  jobs: (query: TalentJobQuery) => ['talent', 'jobs', query] as const,
}

/** The filters of Talent Search. */
export const useTalentFilters = () => useQuery({ queryKey: talentKeys.filters, queryFn: talentService.filters, select: (result) => result.data })

/** The places of one kind for the Where picker (only when a kind is chosen). */
export const useTalentPlaces = (query: TalentPlaceQuery | undefined) =>
  useQuery({
    queryKey: query ? talentKeys.places(query) : [...talentKeys.all, 'places', 'none'],
    queryFn: () => talentService.places(query ?? { placeKind: 0, pageNumber: 1, pageSize: 1 }),
    select: (result) => result.data.items,
    enabled: query !== undefined,
    placeholderData: keepPreviousData,
  })

/** One page of Talent Search; no retry and no read on focus (the search is rate limited per account, D7-9). */
export const useTalentSearch = (query: TalentQuery) =>
  useQuery({ queryKey: talentKeys.search(query), queryFn: () => talentService.search(query), select: (result) => result.data, placeholderData: keepPreviousData, retry: false, refetchOnWindowFocus: false })

/** One person's profile, read every time the page opens; no retry of a 404 or 429 and no read on focus (each opening is recorded, D7-9). */
export const useTalentProfile = (id: number | undefined) =>
  useQuery({
    queryKey: talentKeys.profile(id ?? 0),
    queryFn: () => talentService.profile(id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    retry: false,
    refetchOnWindowFocus: false,
    gcTime: 0,
  })

/** The invite form's jobs (only while the dialog is open); no retry and no read on focus. */
export const useInviteJobs = (query: InviteJobQuery | undefined) =>
  useQuery({
    queryKey: query ? talentKeys.inviteJobs(query) : [...talentKeys.all, 'inviteJobs', 'none'],
    queryFn: () => talentService.inviteJobs(query ?? { seekerId: 0, pageNumber: 1, pageSize: 1 }),
    select: (result) => result.data,
    enabled: query !== undefined,
    placeholderData: keepPreviousData,
    retry: false,
    refetchOnWindowFocus: false,
    gcTime: 0,
  })

/** One page of Sent Invitations. */
export const useSentInvitations = (query: SentInvitationQuery) =>
  useQuery({ queryKey: talentKeys.sent(query), queryFn: () => talentService.sent(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** The unit's jobs for the job picker. */
export const useTalentJobs = (query: TalentJobQuery) =>
  useQuery({ queryKey: talentKeys.jobs(query), queryFn: () => talentService.jobs(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: talentKeys.all })
}

/** Invites a person; the profile, the search (invited counts) and Sent Invitations are read again. */
export function useInviteToApply() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: InvitationInput): Promise<ApiResult<NewIdAnswer | null>> => talentService.invite(input), onSuccess: refresh })
}

/** Withdraws an invitation; the lists are read again also after a refusal (the invitation may have changed). */
export function useWithdrawInvitation() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => talentService.withdraw(id), onSettled: refresh })
}
