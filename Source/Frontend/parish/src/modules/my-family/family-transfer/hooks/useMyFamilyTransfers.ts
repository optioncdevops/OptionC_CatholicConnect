import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { myFamilyTransferService } from '../services/myFamilyTransferService'
import type { MyFamilyTransferDestinationQuery, MyFamilyTransferInput, MyFamilyTransferItemInput, MyFamilyTransferUpdateInput } from '../types/MyFamilyTransfer.types'

/** Query keys of the member's Family Transfer module. */
export const myFamilyTransferKeys = {
  all: ['my-family-transfers'] as const,
  list: ['my-family-transfers', 'list'] as const,
  details: (id: number) => ['my-family-transfers', 'details', id] as const,
  destinations: (query: MyFamilyTransferDestinationQuery) => ['my-family-transfers', 'destinations', query] as const,
}

/** The requests of the member's family (a bounded list, latest first). */
export const useMyFamilyTransferList = () =>
  useQuery({ queryKey: myFamilyTransferKeys.list, queryFn: () => myFamilyTransferService.list(), select: (result) => result.data })

/** The details of a request; off until a request is chosen. */
export const useMyFamilyTransferDetails = (id: number | undefined) =>
  useQuery({ queryKey: myFamilyTransferKeys.details(id ?? 0), queryFn: () => myFamilyTransferService.details(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** One page of the destination search of the request dialog. */
export const useMyFamilyTransferDestinations = (query: MyFamilyTransferDestinationQuery) =>
  useQuery({ queryKey: myFamilyTransferKeys.destinations(query), queryFn: () => myFamilyTransferService.destinations(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A new request; refetches the module. */
export const useCreateMyFamilyTransfer = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MyFamilyTransferInput) => myFamilyTransferService.create(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: myFamilyTransferKeys.all })
    },
  })
}

/** The correction of a returned request; refetches the module. */
export const useUpdateMyFamilyTransfer = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MyFamilyTransferUpdateInput) => myFamilyTransferService.update(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: myFamilyTransferKeys.all })
    },
  })
}

/** The cancel of a request pending at the source or returned; refetches the module. */
export const useCancelMyFamilyTransfer = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MyFamilyTransferItemInput) => myFamilyTransferService.cancel(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: myFamilyTransferKeys.all })
    },
  })
}
