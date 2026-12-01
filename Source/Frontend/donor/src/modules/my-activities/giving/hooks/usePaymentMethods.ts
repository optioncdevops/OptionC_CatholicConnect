import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { paymentMethodService } from '../services/paymentMethodService'
import type { PaymentMethodAddInput } from '../types/PaymentMethod.types'

/** Query keys of the donor's payment methods: one place, so a write reads the lists again. */
export const paymentMethodKeys = {
  all: ['payment-methods'] as const,
  list: (organizationId: number) => ['payment-methods', 'list', organizationId] as const,
}

/** The donor's saved methods of an organisation (a small bounded list, returned whole); idle without an organisation. */
export const usePaymentMethods = (organizationId: number | undefined) =>
  useQuery({
    queryKey: paymentMethodKeys.list(organizationId ?? 0),
    queryFn: () => paymentMethodService.list(organizationId ?? 0),
    select: (result) => result.data,
    enabled: Boolean(organizationId),
  })

/**
 * Every write reads the methods again. `gcTime` 0: the mutation (whose variables of Add hold the typed card or bank numbers) leaves the cache as
 * soon as the page resets it, so nothing of them stays in memory after the submit.
 */
function usePaymentMethodMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<TResult>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, gcTime: 0, onSettled: () => client.invalidateQueries({ queryKey: paymentMethodKeys.all }) })
}

/** Saves a new card or bank account. */
export const useAddPaymentMethod = () => usePaymentMethodMutation((input: PaymentMethodAddInput) => paymentMethodService.add(input))

/** Makes a method the Primary one. */
export const useSetPrimaryPaymentMethod = () => usePaymentMethodMutation((paymentMethodId: number) => paymentMethodService.setPrimary(paymentMethodId))

/** Deletes a method. */
export const useDeletePaymentMethod = () => usePaymentMethodMutation((paymentMethodId: number) => paymentMethodService.remove(paymentMethodId))
