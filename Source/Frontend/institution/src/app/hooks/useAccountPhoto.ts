import { useQuery } from '@tanstack/react-query'
import { apiPath, type ApiService } from '@app/config/apiRoutes'
import { appConfig } from '@app/config/app.config'
import { httpClient } from '@app/config/httpClient'
import { useSession } from '@app/stores/sessionStore'
import { useObjectUrl } from './useObjectUrl'

/** Where the signed-in user's own photo is served: a controller action of the API that issued the sign-in token. */
export interface AccountPhotoSource {
  controller: string
  action: string
}

/** The API path of the account photo (`/parish-acutis/api/v1/Authentication/GetMyPhoto`), or `undefined` when the app has no sign-in API or serves no photo. */
export const accountPhotoPath = (authApi: ApiService | null, source: AccountPhotoSource | null): string | undefined =>
  authApi && source ? apiPath(authApi, source.controller, source.action) : undefined

/**
 * An object URL for the signed-in user's photo, for the header avatar, or `undefined` while it loads, when the user has none (the API
 * answers 404) or when the app serves no photo (`appConfig.accountPhoto` is null): the avatar then shows the initials. It is fetched once
 * per user and kept; the photo needs the bearer token, so an `<img src>` could not fetch it.
 */
export function useAccountPhoto(): string | undefined {
  const userId = useSession((state) => state.user?.id)
  const path = accountPhotoPath(appConfig.authApi, appConfig.accountPhoto)
  const photo = useQuery({
    queryKey: ['account-photo', userId],
    queryFn: () => httpClient.get<Blob>(path ?? '', { responseType: 'blob', skipRetry: true }),
    enabled: Boolean(path && userId),
    retry: false,
    staleTime: Infinity,
  })
  return useObjectUrl(photo.data)
}
