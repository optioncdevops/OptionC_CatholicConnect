import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { familyFormationService } from '../services/familyFormationService'
import type { FamilyFormationApprovalInput, FamilyFormationInput, FamilyFormationItemInput, FamilyFormationPartnerCandidateQuery, FamilyFormationQuery, FamilyFormationRejectInput } from '../types/FamilyFormation.types'

const FIVE_MINUTES_MS = 5 * 60 * 1000

/** Query keys of the Family Formations module. */
export const familyFormationKeys = {
  all: ['family-formations'] as const,
  list: (query: FamilyFormationQuery) => ['family-formations', 'list', query] as const,
  details: (id: number) => ['family-formations', 'details', id] as const,
  candidates: (query: PageQuery) => ['family-formations', 'candidates', query] as const,
  partnerCandidates: (query: FamilyFormationPartnerCandidateQuery) => ['family-formations', 'partner-candidates', query] as const,
  parishes: (query: PageQuery) => ['family-formations', 'parishes', query] as const,
  households: (query: PageQuery) => ['family-formations', 'households', query] as const,
  options: ['family-formations', 'options'] as const,
}

/** One page of a tab; the previous rows stay on screen while the next page loads. */
export const useFamilyFormationList = (query: FamilyFormationQuery) =>
  useQuery({ queryKey: familyFormationKeys.list(query), queryFn: () => familyFormationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The details of a request; off until a request is chosen. */
export const useFamilyFormationDetails = (id: number | undefined) =>
  useQuery({ queryKey: familyFormationKeys.details(id ?? 0), queryFn: () => familyFormationService.details(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** One page of the parish's members who may take part in a formation; off while the picker is on the other parish. */
export const useFamilyFormationCandidates = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: familyFormationKeys.candidates(query), queryFn: () => familyFormationService.candidates(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One page of the other parish's members who may take part in a formation; off until the picker is on the other parish. */
export const useFamilyFormationPartnerCandidates = (query: FamilyFormationPartnerCandidateQuery, enabled: boolean) =>
  useQuery({ queryKey: familyFormationKeys.partnerCandidates(query), queryFn: () => familyFormationService.partnerCandidates(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One page of the parishes of the other-parish picker. */
export const useFamilyFormationParishes = (query: PageQuery) =>
  useQuery({ queryKey: familyFormationKeys.parishes(query), queryFn: () => familyFormationService.parishes(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the parish's active households; off until the approval needs it. */
export const useFamilyFormationHouseholds = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: familyFormationKeys.households(query), queryFn: () => familyFormationService.households(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** The lists of the request form: read when the dialog opens and kept. */
export const useFamilyFormationOptions = (enabled: boolean) =>
  useQuery({ queryKey: familyFormationKeys.options, queryFn: () => familyFormationService.options(), select: (result) => result.data, enabled, staleTime: FIVE_MINUTES_MS })

/** A new request; refetches the module. */
export const useCreateFamilyFormation = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyFormationInput) => familyFormationService.create(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyFormationKeys.all })
    },
  })
}

/** The cancel of a pending request; refetches the module. */
export const useCancelFamilyFormation = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyFormationItemInput) => familyFormationService.cancel(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyFormationKeys.all })
    },
  })
}

/** Approve or reject; refetches the module and the families (a completion creates a family and moves its members). */
export const useDecideFamilyFormation = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ approve, input }: { approve: boolean; input: FamilyFormationApprovalInput | FamilyFormationRejectInput }) =>
      approve ? familyFormationService.approve(input) : familyFormationService.reject(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyFormationKeys.all })
      void client.invalidateQueries({ queryKey: ['families'] })
      void client.invalidateQueries({ queryKey: ['members'] })
    },
  })
}
