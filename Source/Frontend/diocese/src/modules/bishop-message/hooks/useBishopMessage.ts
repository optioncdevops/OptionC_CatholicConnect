import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { bishopMessageService } from '../services/bishopMessageService'
import type { BishopMessageInput } from '../types/BishopMessage.types'

/** Query keys of the Bishop's Message: one place, so a save refetches the message. */
export const bishopMessageKeys = {
  all: ['bishop-message'] as const,
}

/** The current message as the API knows it now. */
export const useBishopMessage = () =>
  useQuery({ queryKey: bishopMessageKeys.all, queryFn: () => bishopMessageService.get(), select: (result) => result.data })

/** A save answers with the `ApiResult` for the page's toast; the message refetches. */
export function useSaveBishopMessage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: BishopMessageInput) => bishopMessageService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: bishopMessageKeys.all }),
  })
}
