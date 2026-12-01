import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { pastorMessageService } from '../services/pastorMessageService'

/** Query keys of the Pastor Message module. */
export const pastorMessageKeys = { all: ['pastor-message'] as const }

/** The message of the parish. */
export const usePastorMessage = () =>
  useQuery({ queryKey: pastorMessageKeys.all, queryFn: () => pastorMessageService.get(), select: (result) => result.data })

/** A save answers with the `ApiResult` for the page's toast; the message refetches. */
export function useSavePastorMessage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (message: string): Promise<ApiResult<null>> => pastorMessageService.save(message),
    onSuccess: () => client.invalidateQueries({ queryKey: pastorMessageKeys.all }),
  })
}