import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { cfrLaunchService } from '../services/cfrLaunchService'
import type { CfrLaunchInput, CfrLaunchOutcome } from '../types/CfrLaunch.types'

/** Signs in with the one-time code of a CFR launch; the page keeps the session and the widget values. */
export const useCfrLaunch = () =>
  useMutation({ mutationFn: (input: CfrLaunchInput): Promise<ApiResult<CfrLaunchOutcome>> => cfrLaunchService.launch(input) })
