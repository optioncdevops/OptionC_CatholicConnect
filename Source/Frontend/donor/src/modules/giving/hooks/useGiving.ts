import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { givingService } from '../services/givingService'
import type { DonationInput, DonationTarget } from '../types/Giving.types'
import { targetKey } from '../utils/givingUtils'

/** Query keys of the giving module: one place, so a mutation invalidates exactly what it changed. */
export const givingKeys = {
  all: ['giving'] as const,
  form: (target: DonationTarget) => ['giving', 'form', targetKey(target)] as const,
}

/** The Make Donation form of an event or an organisation; idle without a target. */
export const useDonationForm = (target: DonationTarget | undefined) =>
  useQuery({
    queryKey: target ? givingKeys.form(target) : givingKeys.all,
    queryFn: () => givingService.form(target ?? { eventId: 0 }),
    select: (result) => result.data,
    enabled: target !== undefined,
  })

/** Saves a donation; the giving queries and the donor's pledges (a scheduled donation is a money pledge) are read again. */
export const useSaveDonation = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DonationInput) => givingService.save(input),
    onSettled: async () => {
      await client.invalidateQueries({ queryKey: givingKeys.all })
      await client.invalidateQueries({ queryKey: ['commitments'] })
    },
  })
}
