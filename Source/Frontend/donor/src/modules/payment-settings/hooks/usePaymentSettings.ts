import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { paymentSettingsService } from '../services/paymentSettingsService'
import type { PaymentSettingsInput } from '../types/PaymentSettings.types'

/** Query keys of Payment Settings. */
export const paymentSettingsKeys = {
  all: ['payment-settings'] as const,
}

/** The organisation's MattMoney settings. */
export const usePaymentSettings = () =>
  useQuery({ queryKey: paymentSettingsKeys.all, queryFn: () => paymentSettingsService.get(), select: (result) => result.data })

/** Saves the settings; `gcTime` 0 drops the mutation (whose variables hold the typed key) as soon as the page resets it. */
export const useSavePaymentSettings = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: PaymentSettingsInput) => paymentSettingsService.save(input), gcTime: 0, onSettled: () => client.invalidateQueries({ queryKey: paymentSettingsKeys.all }) })
}
