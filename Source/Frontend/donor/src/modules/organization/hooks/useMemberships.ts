import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { membershipService } from '../services/membershipService'
import type { MembershipQuery, MembershipRespondInput } from '../types/Membership.types'

/** Query keys of the organisation view: one place, so the answer to an invitation refetches both lists. */
export const membershipKeys = {
  all: ['memberships'] as const,
  list: (query: MembershipQuery) => ['memberships', 'list', query] as const,
}

export const useMemberships = (query: MembershipQuery) =>
  useQuery({ queryKey: membershipKeys.list(query), queryFn: () => membershipService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useRespondToMembership = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: MembershipRespondInput) => membershipService.respond(input), onSuccess: () => client.invalidateQueries({ queryKey: membershipKeys.all }) })
}
