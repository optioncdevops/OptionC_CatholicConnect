import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { invitationService } from '../services/invitationService'
import type { BlockedEmployerQuery, EmployerBlockInput, InvitationDeclineInput, MyInvitationQuery } from '../types/Invitation.types'

/** Query keys of the invitations module; a list key holds the whole query. */
export const invitationKeys = {
  all: ['invitations'] as const,
  list: (query: MyInvitationQuery) => ['invitations', 'list', query] as const,
  blocked: (query: BlockedEmployerQuery) => ['invitations', 'blocked', query] as const,
}

/** One page of the invitations received (read on every opening: it marks the invitation notices read). */
export const useMyInvitations = (query: MyInvitationQuery) =>
  useQuery({ queryKey: invitationKeys.list(query), queryFn: () => invitationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** One page of the blocked employers (the table is drawn only while its tab is open). */
export const useBlockedEmployers = (query: BlockedEmployerQuery) =>
  useQuery({ queryKey: invitationKeys.blocked(query), queryFn: () => invitationService.blocked(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: invitationKeys.all })
}

/** Not Interested; both lists are read again also after a refusal (the invitation may have changed). */
export function useDeclineInvitation() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: InvitationDeclineInput): Promise<ApiResult<number | null>> => invitationService.decline(input), onSettled: refresh })
}

/** Unblock; both lists are read again. */
export function useUnblockEmployer() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: EmployerBlockInput): Promise<ApiResult<number | null>> => invitationService.unblock(input), onSettled: refresh })
}
