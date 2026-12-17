import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { dioceseSettingService } from '../services/dioceseSettingService'
import type { DioceseSettingInput, DioceseTimeZoneInput } from '../types/GeneralSetting.types'

/** Query keys of the General Settings module: one place, so a save invalidates the settings and an image change its image. */
export const generalSettingKeys = {
  all: ['general-settings'] as const,
  setting: ['general-settings', 'setting'] as const,
  banner: (id: number) => ['general-settings', 'banner', id] as const,
  logo: ['general-settings', 'logo'] as const,
  timeZone: ['general-settings', 'time-zone'] as const,
  signature: ['general-settings', 'signature'] as const,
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

/** The digital signature file, fetched only when the diocese has one. */
export const useSignatureImage = (hasSignature: boolean) =>
  useQuery({ queryKey: generalSettingKeys.signature, queryFn: () => dioceseSettingService.signature(), enabled: hasSignature, staleTime: Infinity, retry: false })

/** A save answers with the `ApiResult` for the page's toast; the settings refetch. */
export function useSaveDioceseSetting() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseSettingInput): Promise<ApiResult<null>> => dioceseSettingService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: generalSettingKeys.setting }),
  })
}

/** An upload answers with the `ApiResult` (and the new id) for the page's toast; the settings (with the banners) refetch. */
export function useUploadBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (image: File): Promise<ApiResult<number>> => dioceseSettingService.uploadBanner(image),
    onSuccess: () => client.invalidateQueries({ queryKey: generalSettingKeys.setting }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the settings refetch and the image of the banner is dropped. */
export function useDeleteBanner() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => dioceseSettingService.removeBanner(id),
    onSuccess: (_, id) => {
      client.removeQueries({ queryKey: generalSettingKeys.banner(id) })
      void client.invalidateQueries({ queryKey: generalSettingKeys.setting })
    },
  })
}

/** The logo upload answers with the `ApiResult`; the settings (HasLogo) and the logo image refetch. */
export function useUploadLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (image: File): Promise<ApiResult<null>> => dioceseSettingService.uploadLogo(image),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: generalSettingKeys.logo })
      await client.invalidateQueries({ queryKey: generalSettingKeys.setting })
    },
  })
}

/** The signature upload answers with the `ApiResult`; the settings (HasSignature) and the signature image refetch. */
export function useUploadSignature() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (image: File): Promise<ApiResult<null>> => dioceseSettingService.uploadSignature(image),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: generalSettingKeys.signature })
      await client.invalidateQueries({ queryKey: generalSettingKeys.setting })
    },
  })
}

/** The logo removal answers with the `ApiResult`; the logo image is dropped and the settings (HasLogo) refetch. */
export function useDeleteLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => dioceseSettingService.removeLogo(),
    onSuccess: async () => {
      client.removeQueries({ queryKey: generalSettingKeys.logo })
      await client.invalidateQueries({ queryKey: generalSettingKeys.setting })
    },
  })
}

/** The signature removal answers with the `ApiResult`; the signature image is dropped and the settings (HasSignature) refetch. */
export function useDeleteSignature() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => dioceseSettingService.removeSignature(),
    onSuccess: async () => {
      client.removeQueries({ queryKey: generalSettingKeys.signature })
      await client.invalidateQueries({ queryKey: generalSettingKeys.setting })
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