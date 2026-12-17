import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type { ChangeEmailInput, ContactInput, DirectoryListingInput, MemberContactInput, MobileInput, SendEmailChangeCodeInput } from '../types/Profile.types'

/** Query keys of the profile module: one place, so a save invalidates the profile and a photo change the photo. */
export const profileKeys = {
  all: ['profile'] as const,
  profile: ['profile', 'detail'] as const,
  options: ['profile', 'options'] as const,
  photo: ['profile', 'photo'] as const,
  signature: ['profile', 'signature'] as const,
  member: ['profile', 'member'] as const,
  memberPhoto: (memberId: number) => ['profile', 'member-photo', memberId] as const,
  directoryListing: ['profile', 'directoryListing'] as const,
  /** The header avatar of the shared layout (`useAccountPhoto`, key `['account-photo', userId]`): a photo change refreshes it. */
  headerPhoto: ['account-photo'] as const,
}

/** The query key of the Family Profile module (another module): its member photos and details refetch after the member changes their own. */
const FAMILY_PROFILE_KEY = ['family-profile'] as const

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

/** A mobile number save answers with the `ApiResult` for the toast; the profile refetches so the new number shows. */
export function useUpdateMobile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MobileInput): Promise<ApiResult<null>> => profileService.updateMobile(input),
    onSuccess: () => client.invalidateQueries({ queryKey: profileKeys.profile }),
  })
}

/** Mails the code to the new email; answers with the `ApiResult` for the toast. */
export const useSendEmailChangeCode = () =>
  useMutation({ mutationFn: (input: SendEmailChangeCodeInput): Promise<ApiResult<null>> => profileService.sendEmailChangeCode(input) })

/** An email change answers with the `ApiResult` for the toast; the profile refetches so the new email shows. */
export function useChangeEmail() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ChangeEmailInput): Promise<ApiResult<null>> => profileService.changeEmail(input),
    onSuccess: () => client.invalidateQueries({ queryKey: profileKeys.profile }),
  })
}

/** A photo upload answers with the `ApiResult` for the page's toast; the profile and the photo refetch. */
export function useUploadPhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (photo: File): Promise<ApiResult<null>> => profileService.uploadPhoto(photo),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: profileKeys.all })
      void client.invalidateQueries({ queryKey: profileKeys.headerPhoto })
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
      void client.invalidateQueries({ queryKey: profileKeys.profile })
      void client.resetQueries({ queryKey: profileKeys.headerPhoto })
    },
  })
}

/** The member view of My Profile: read only for the Member role. */
export const useMemberProfile = (enabled: boolean) =>
  useQuery({ queryKey: profileKeys.member, queryFn: () => profileService.memberProfile(), select: (result) => result?.data ?? null, enabled })

/** The photo of the member or of a member of the family (only when the profile says there is one); the view turns it into an object URL. */
export const useMemberPhoto = (memberId: number, hasPhoto: boolean) =>
  useQuery({ queryKey: profileKeys.memberPhoto(memberId), queryFn: () => profileService.memberPhoto(memberId), enabled: hasPhoto, retry: false, staleTime: FIVE_MINUTES_MS })

/** A member's contact save answers with the `ApiResult` for the page's toast; the member view and the Family Profile refetch. */
export function useUpdateMemberContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MemberContactInput): Promise<ApiResult<null>> => profileService.updateMemberContact(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: profileKeys.member })
      void client.invalidateQueries({ queryKey: FAMILY_PROFILE_KEY })
    },
  })
}

/** A member's photo upload answers with the `ApiResult` for the page's toast; the member view, its photos and the Family Profile refetch. */
export function useUploadMemberPhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (photo: File): Promise<ApiResult<null>> => profileService.uploadMemberPhoto(photo),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: profileKeys.all })
      void client.invalidateQueries({ queryKey: FAMILY_PROFILE_KEY })
      void client.invalidateQueries({ queryKey: profileKeys.headerPhoto })
    },
  })
}

/** A member's photo removal answers with the `ApiResult` for the page's toast; the photo is dropped and the member view and the Family Profile refetch. */
export function useRemoveMemberPhoto(memberId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => profileService.removeMemberPhoto(),
    onSuccess: () => {
      client.removeQueries({ queryKey: profileKeys.memberPhoto(memberId) })
      void client.invalidateQueries({ queryKey: profileKeys.member })
      void client.invalidateQueries({ queryKey: FAMILY_PROFILE_KEY })
      void client.resetQueries({ queryKey: profileKeys.headerPhoto })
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

/** The Community Directory listing of the user's household (null: the user belongs to no family, so Privacy Settings shows a note instead of the switches). */
export const useDirectoryListing = () =>
  useQuery({ queryKey: profileKeys.directoryListing, queryFn: () => profileService.directoryListing(), select: (result) => result.data })

/** The query key root of the Community Directory module: its lists change with what the household shares, so a listing save marks them stale. */
const COMMUNITY_DIRECTORY_QUERY_ROOT = ['communityDirectory'] as const

/** Saves the household listing; the listing and every Community Directory list are read again. */
export function useSaveDirectoryListing() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DirectoryListingInput): Promise<ApiResult<null>> => profileService.saveDirectoryListing(input),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: profileKeys.directoryListing })
      await client.invalidateQueries({ queryKey: COMMUNITY_DIRECTORY_QUERY_ROOT })
    },
  })
}
