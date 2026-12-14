import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ResourcesData } from '../types/Resource.types'

const route = (action: string) => apiPath('parish', 'Resource', action)

/** The Catholic Resources of a member (Parish API, `ResourceController`). Every method returns an `ApiResult` with the API's message (rule F-11). */
export const resourceService = {
  /** The Catholic links and the resources of the parish. */
  getResources: async (): Promise<ApiResult<ResourcesData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ResourcesData>>(route('GetResources'))),

  /** The file of a resource, as a file. */
  getResourceFile: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetResourceFile'), { params: { id }, responseType: 'blob' }),
}
