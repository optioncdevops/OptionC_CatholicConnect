import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import type { LoginResult } from '@app/services/authService'
import { autoLoginService } from '../services/autoLoginService'
import type { ConsumeLoginTransferInput } from '../types/AutoLogin.types'

/** Exchanges the transfer id for a session; the page stores the session through the shared session store, as the sign-in page does. */
export const useConsumeLoginTransfer = () =>
  useMutation({ mutationFn: (input: ConsumeLoginTransferInput): Promise<ApiResult<LoginResult>> => autoLoginService.consume(input) })
