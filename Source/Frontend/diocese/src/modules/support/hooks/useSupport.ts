import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { supportService } from '../services/supportService'
import type { SupportMessageInput } from '../types/Support.types'

/** Query keys of the Support page (it reads nothing; the key names the mutation). */
export const supportKeys = {
  all: ['support'] as const,
  send: () => ['support', 'send'] as const,
}

/** Sends one support message; answers the `ApiResult` for the page's toast. */
export const useSendSupportMessage = () =>
  useMutation({ mutationKey: supportKeys.send(), mutationFn: (input: SupportMessageInput): Promise<ApiResult<null>> => supportService.send(input) })
