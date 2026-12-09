import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { familyTransferService } from '../services/familyTransferService'
import type { FamilyTransferDecision, FamilyTransferDecisionInput, FamilyTransferItemInput, FamilyTransferQuery, FamilyTransferUpdateInput } from '../types/FamilyTransfer.types'

/** Query keys of the Family Transfers module. */
export const familyTransferKeys = {
  all: ['family-transfers'] as const,
  list: (query: FamilyTransferQuery) => ['family-transfers', 'list', query] as const,
  details: (id: number) => ['family-transfers', 'details', id] as const,
  destinations: (query: PageQuery) => ['family-transfers', 'destinations', query] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useFamilyTransferList = (query: FamilyTransferQuery) =>
  useQuery({ queryKey: familyTransferKeys.list(query), queryFn: () => familyTransferService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The details of a request; off until a request is chosen. */
export const useFamilyTransferDetails = (id: number | undefined) =>
  useQuery({ queryKey: familyTransferKeys.details(id ?? 0), queryFn: () => familyTransferService.details(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** One page of the destination search of the correction dialog. */
export const useFamilyTransferDestinations = (query: PageQuery) =>
  useQuery({ queryKey: familyTransferKeys.destinations(query), queryFn: () => familyTransferService.destinations(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Approve, return, reject or accept (the dialog's decision); every decision refetches the module and answers with the `ApiResult` for the page's toast. */
export const useDecideFamilyTransfer = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ decision, input }: { decision: FamilyTransferDecision; input: FamilyTransferDecisionInput }) =>
      decision === 'approve' ? familyTransferService.approve(input)
        : decision === 'return' ? familyTransferService.return(input)
          : decision === 'reject' ? familyTransferService.reject(input)
            : familyTransferService.accept(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyTransferKeys.all })
    },
  })
}

/** The correction of a returned request; refetches the module. */
export const useUpdateFamilyTransfer = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyTransferUpdateInput) => familyTransferService.update(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyTransferKeys.all })
    },
  })
}

/** The cancel of a request pending at the source or returned; refetches the module. */
export const useCancelFamilyTransfer = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyTransferItemInput) => familyTransferService.cancel(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyTransferKeys.all })
    },
  })
}
