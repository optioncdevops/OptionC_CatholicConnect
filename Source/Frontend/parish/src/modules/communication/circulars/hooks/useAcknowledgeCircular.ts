import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { circularService } from '../services/circularService'
import { useCircularRefresh } from './useCircular'

/** Acknowledges a diocese circular for the whole parish (Parish portal only); the list and the view are read again afterwards. */
export function useAcknowledgeCircular() {
  const refresh = useCircularRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => circularService.acknowledge(id), onSuccess: refresh })
}
