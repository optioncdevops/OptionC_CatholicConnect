import { useQueries, useQuery } from '@tanstack/react-query'
import { unwrapEnvelope, type ApiResponse } from '@app/api/unwrapEnvelope'
import { apiPath, type ApiService } from '@app/config/apiRoutes'
import { appConfig } from '@app/config/app.config'
import { httpClient } from '@app/config/httpClient'
import { useSession } from '@app/stores/sessionStore'
import { toImageDataUrl } from '@app/utilities/imageData'

/** Where the sign-in API serves the organization's branding: the action that answers the logo and the banner list, and the action that answers one banner image by `id`. */
export interface BrandingSource {
  controller: string
  action: string
  bannerAction: string
}

/** One banner image of the organization: its id, the name it was uploaded under and its position. */
export interface BrandingBanner {
  id: number
  originalFileName: string
  sortOrder: number
}

/** The branding answer: the logo as base64 with its media type (both null when there is none) and the banners by position. */
export interface Branding {
  logo: string | null
  logoContentType: string | null
  banners: BrandingBanner[]
}

/** One banner ready for a carousel: a stable key, the image file (`undefined` while it loads) and its accessible name. */
export interface BrandingBannerImage {
  key: string
  image: Blob | undefined
  alt: string
}

/**
 * The API path of a branding action (`/diocese/api/v1/DioceseBranding/GetBranding`), or `undefined` when the app has no sign-in API or serves no branding. The
 * source is a typed argument, so an app whose `appConfig.branding` is the literal `null` still type-checks.
 */
const brandingPath = (authApi: ApiService | null, source: BrandingSource | null, action: 'action' | 'bannerAction'): string | undefined =>
  authApi && source ? apiPath(authApi, source.controller, source[action]) : undefined

/**
 * Query keys of the branding. A page that changes the logo or the banner list invalidates `brandingKeys.details`, so the header, the prints and the dashboard follow at
 * once; a removed banner also drops its image (`brandingKeys.banner(id)`).
 */
export const brandingKeys = {
  details: ['branding', 'detail'] as const,
  detail: (userId: string | undefined) => ['branding', 'detail', userId] as const,
  banner: (id: number) => ['branding', 'banner', id] as const,
}

/**
 * The branding of the signed-in user's organization (the logo and the banner list), or `undefined` while it loads, when the call fails (the header and prints then simply
 * show no logo) or when the app serves none (`appConfig.branding` is null). It is read once per user and kept until a page invalidates `brandingKeys.details`.
 */
export function useBranding(): Branding | undefined {
  const userId = useSession((state) => state.user?.id)
  const path = brandingPath(appConfig.authApi, appConfig.branding, 'action')
  const branding = useQuery({
    queryKey: brandingKeys.detail(userId),
    queryFn: async () => unwrapEnvelope(await httpClient.get<ApiResponse<Branding>>(path ?? '', { skipRetry: true })),
    select: (result) => result.data,
    enabled: Boolean(path && userId),
    retry: false,
    staleTime: Infinity,
  })
  return branding.data
}

/** The organization's logo as a `data:` URL for an `img` (the header, a printed letterhead), or `undefined` when there is none. */
export function useBrandingLogo(): string | undefined {
  const branding = useBranding()
  return toImageDataUrl(branding?.logo, branding?.logoContentType)
}

/** The organization's banners by position, each with its image file once it has loaded; an empty list when there are none. Each image is fetched once and kept. */
export function useBrandingBanners(): BrandingBannerImage[] {
  const branding = useBranding()
  const path = brandingPath(appConfig.authApi, appConfig.branding, 'bannerAction')
  const banners = branding?.banners ?? []
  const images = useQueries({
    queries: banners.map((banner) => ({
      queryKey: brandingKeys.banner(banner.id),
      queryFn: () => httpClient.get<Blob>(path ?? '', { params: { id: banner.id }, responseType: 'blob', skipRetry: true }),
      enabled: Boolean(path),
      retry: false,
      staleTime: Infinity,
    })),
  })
  return banners.map((banner, index) => ({ key: String(banner.id), image: images[index]?.data, alt: banner.originalFileName }))
}
