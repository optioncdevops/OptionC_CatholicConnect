import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { brandingKeys } from '@app/hooks/useBranding'
import { dioceseSettingService } from '../services/dioceseSettingService'
import type { DioceseSettingInput, DioceseTimeZoneInput } from '../types/GeneralSetting.types'

/** Query keys of the General Settings module: one place, so a save invalidates the settings and an image change its image. */
export const generalSettingKeys = {
  all: ['general-settings'] as const,
  setting: ['general-settings', 'setting'] as const,
  banner: (id: number) => ['general-settings', 'banner', id] as const,
  logo: ['general-settings', 'logo'] as const,
  timeZone: ['general-settings', 'time-zone'] as const,
}

/** The settings and banners of the diocese. They never refetch on focus: the form holds unsaved values that a refetch must not replace. */
export const useDioceseSetting = () =>
  useQuery({ queryKey: generalSettingKeys.setting, queryFn: () => dioceseSettingService.get(), select: (result) => result.data, refetchOnWindowFocus: false })

/** The image file of one banner; the tile turns it into an object URL. A banner never changes, so it is kept while the page lives. */
export const useBannerImage = (id: number) =>
  useQuery({ queryKey: generalSettingKeys.banner(id), queryFn: () => dioceseSettingService.banner(id), staleTime: Infinity, retry: false })

/** The logo file, fetched only when the diocese has one. */
export const useLogoImage = (hasLogo: boolean) =>
  useQuery({ queryKey: generalSettingKeys.logo, queryFn: () => dioceseSettingService.logo(), enabled: hasLogo, staleTime: Infinity, retry: false })

/** A save answers with the `ApiResult` for the page's toast; the settings refetch. */
export function useSaveDioceseSetting() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseSettingInput): Promise<ApiResult<null>> => dioceseSettingService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: generalSettingKeys.setting }),
  })
}

/** An upload answers with the `ApiResult` (and the new id) for the page's toast; the settings (with the banners) and the branding (the dashboard carousel) refetch. */
export function useUploadBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (image: File): Promise<ApiResult<number>> => dioceseSettingService.uploadBanner(image),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: generalSettingKeys.setting })
      await client.invalidateQueries({ queryKey: brandingKeys.details })
    },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the settings and the branding refetch and the image of the banner is dropped from both. */
export function useDeleteBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => dioceseSettingService.removeBanner(id),
    onSuccess: (_, id) => {
      client.removeQueries({ queryKey: generalSettingKeys.banner(id) })
      client.removeQueries({ queryKey: brandingKeys.banner(id) })
      void client.invalidateQueries({ queryKey: generalSettingKeys.setting })
      void client.invalidateQueries({ queryKey: brandingKeys.details })
    },
  })
}

/** The logo upload answers with the `ApiResult`; the settings (HasLogo), the logo image and the branding (the header logo) refetch. */
export function useUploadLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (image: File): Promise<ApiResult<null>> => dioceseSettingService.uploadLogo(image),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: generalSettingKeys.logo })
      await client.invalidateQueries({ queryKey: generalSettingKeys.setting })
      await client.invalidateQueries({ queryKey: brandingKeys.details })
    },
  })
}

/** The logo removal answers with the `ApiResult`; the logo image is dropped and the settings (HasLogo) and the branding (the header logo) refetch. */
export function useDeleteLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => dioceseSettingService.removeLogo(),
    onSuccess: async () => {
      client.removeQueries({ queryKey: generalSettingKeys.logo })
      await client.invalidateQueries({ queryKey: generalSettingKeys.setting })
      await client.invalidateQueries({ queryKey: brandingKeys.details })
    },
  })
}

/** The time zone of the diocese. It never refetches on focus: the dropdown holds an unsaved choice. */
export const useDioceseTimeZone = () =>
  useQuery({ queryKey: generalSettingKeys.timeZone, queryFn: () => dioceseSettingService.timeZone(), select: (result) => result.data, refetchOnWindowFocus: false })

/** A time zone save answers with the `ApiResult` for the page's toast; the time zone and every Bishop's Message screen (which shows dates in it) refetch. */
export function useSaveDioceseTimeZone() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseTimeZoneInput): Promise<ApiResult<null>> => dioceseSettingService.saveTimeZone(input),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: generalSettingKeys.timeZone })
      await client.invalidateQueries({ queryKey: ['bishop-message'] })
    },
  })
}