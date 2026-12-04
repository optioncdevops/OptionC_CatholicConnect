import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type { ChangePasswordInput, ContactInput } from '../types/Profile.types'

/** Query keys of the profile module: one place, so a save invalidates the profile and a photo change the photo. */
export const profileKeys = {
  all: ['profile'] as const,
  profile: ['profile', 'detail'] as const,
  options: ['profile', 'options'] as const,
  photo: ['profile', 'photo'] as const,
  signature: ['profile', 'signature'] as const,
  /** The header avatar of the shared layout (`useAccountPhoto`, key `['account-photo', userId]`): a photo change refreshes it. */
  headerPhoto: ['account-photo'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** The profile of the signed-in user as the API knows it now. */
export const useProfile = () => useQuery({ queryKey: profileKeys.profile, queryFn: () => profileService.get(), select: (result) => result.data })

/** The countries and states of the Contact Details dialog (about 232 countries): fetched when the dialog opens and kept. */
export const useProfileOptions = (enabled: boolean) =>
  useQuery({ queryKey: profileKeys.options, queryFn: () => profileService.options(), select: (result) => result.data, enabled, staleTime: FIVE_MINUTES_MS })

/** The photo file (only when the profile says there is one); the page turns it into an object URL. */
export const useProfilePhoto = (hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: profileKeys.photo, queryFn: () => profileService.photo(), enabled: hasPhoto === true, retry: false })

/** A contact save answers with the `ApiResult` for the page's toast; the profile refetches. */
export function useUpdateContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ContactInput): Promise<ApiResult<null>> => profileService.updateContact(input),
    onSuccess: () => client.invalidateQueries({ queryKey: profileKeys.profile }),
  })
}

/** A photo upload answers with the `ApiResult` for the page's toast; the profile and the photo refetch. */
export function useUploadPhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (photo: File): Promise<ApiResult<null>> => profileService.uploadPhoto(photo),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: profileKeys.all })
      await client.invalidateQueries({ queryKey: profileKeys.headerPhoto })
    },
  })
}

/** A photo removal answers with the `ApiResult` for the page's toast; the photo is dropped and the profile refetches. */
export function useRemovePhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => profileService.removePhoto(),
    onSuccess: () => {
      client.removeQueries({ queryKey: profileKeys.photo })
      void client.resetQueries({ queryKey: profileKeys.headerPhoto })
      void client.invalidateQueries({ queryKey: profileKeys.profile })
    },
  })
}

/** The signature file, or `null` when the user has none; the card turns it into an object URL. */
export const useProfileSignature = () =>
  useQuery({ queryKey: profileKeys.signature, queryFn: () => profileService.signature(), retry: false, staleTime: Infinity })

/** A signature upload answers with the `ApiResult` for the card's toast; the signature refetches. */
export function useUploadSignature() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (image: File): Promise<ApiResult<null>> => profileService.uploadSignature(image),
    onSuccess: () => client.invalidateQueries({ queryKey: profileKeys.signature }),
  })
}

/** A signature removal answers with the `ApiResult` for the card's toast; the card then shows no signature. */
export function useRemoveSignature() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => profileService.removeSignature(),
    onSuccess: () => { client.setQueryData(profileKeys.signature, null) },
  })
}

/** Changes the signed-in user's password; the answer's message is shown in the toast. */
export const useChangePassword = () =>
  useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => profileService.changePassword(input) })
