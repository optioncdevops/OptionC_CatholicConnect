import { notFoundAsNull } from '@app/api/notFoundAsNull'
import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ChangeEmailInput, ChangePasswordInput, ContactInput, DirectoryListing, DirectoryListingInput, MemberContactInput, MobileInput, MyMemberProfile, Profile, ProfileOptions, SendEmailChangeCodeInput } from '../types/Profile.types'

const profileRoute = (action: string) => apiPath('parish', 'Profile', action)
const memberProfileRoute = (action: string) => apiPath('parish', 'MemberProfile', action)
const authenticationRoute = (action: string) => apiPath('parish', 'Authentication', action)
const directoryRoute = (action: string) => apiPath('parish', 'CommunityDirectory', action)

/**
 * My Profile (Parish API, `ProfileController` and `Authentication/ChangePassword`): the signed-in user's own account, contact details, photo,
 * signature and password. The user is never sent: the API takes it from the token. The contact details are JSON, the photo and signature uploads
 * are multipart with the one file. Every method returns an `ApiResult` with the API's message (rule F-11), except `photo` and `signature`, which
 * are the image file itself.
 */
export const profileService = {
  get: async (): Promise<ApiResult<Profile>> => unwrapEnvelope(await httpClient.get<ApiResponse<Profile>>(profileRoute('GetProfile'))),

  /** The countries (with whether they have states) and the states of the Contact Details dialog, in one call. */
  options: async (): Promise<ApiResult<ProfileOptions>> => unwrapEnvelope(await httpClient.get<ApiResponse<ProfileOptions>>(profileRoute('GetProfileOptions'))),

  /** The photo as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a user without a photo is a 404. */
  photo: async (): Promise<Blob> => await httpClient.get<Blob>(profileRoute('GetPhoto'), { responseType: 'blob' }),

  updateContact: async (input: ContactInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(profileRoute('UpdateContact'), input)),

  /** Saves only the mobile number (the Communication Center's Change Number dialog). */
  updateMobile: async (input: MobileInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(profileRoute('UpdateMobile'), input)),

  /** Mails a six-digit code to the new sign-in email; an email another account uses is a 409, the current email or a resend within a minute a 422, each with the API's text. */
  sendEmailChangeCode: async (input: SendEmailChangeCodeInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(profileRoute('SendEmailChangeCode'), input)),

  /** Changes the sign-in email with the code mailed to it; a wrong, expired or exhausted code is a 422, an email another account uses a 409, each with the API's text. */
  changeEmail: async (input: ChangeEmailInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(profileRoute('ChangeEmail'), input)),

  /** Uploads the photo (PNG or JPEG, at most 1 MB); the previous one is replaced. */
  uploadPhoto: async (photo: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(profileRoute('UploadPhoto'), toFormData({ photo }))),

  removePhoto: async (): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(profileRoute('RemovePhoto'))),

  /** The signature as an image (it needs the bearer token), or `null` when the user has none (the API answers 404). It is printed on certificates; a member is refused (403). */
  signature: async (): Promise<Blob | null> => await notFoundAsNull(httpClient.get<Blob>(profileRoute('GetMySignature'), { responseType: 'blob' })),

  /** Uploads the signature (PNG or JPEG, at most 1 MB) as the multipart field `image`; the previous one is replaced. */
  uploadSignature: async (image: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(profileRoute('UploadMySignature'), toFormData({ image }))),

  removeSignature: async (): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(profileRoute('RemoveMySignature'))),

  /** The member linked to the account with the family's members (script 885); the member view of My Profile for the Member role, or `null` when the account is not linked to a member (the API answers 404). */
  memberProfile: async (): Promise<ApiResult<MyMemberProfile> | null> => {
    const response = await notFoundAsNull(httpClient.get<ApiResponse<MyMemberProfile>>(memberProfileRoute('GetMyMemberProfile')))
    return response === null ? null : unwrapEnvelope(response)
  },

  /** The member's own mobile number and e-mail; refused (403) when General Settings does not allow it. */
  updateMemberContact: async (input: MemberContactInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(memberProfileRoute('UpdateMyMemberContact'), input)),

  /** The photo of the member or of a member of the family as an image (it needs the bearer token), or `null` when there is none (the API answers 404). */
  memberPhoto: async (memberId: number): Promise<Blob | null> =>
    await notFoundAsNull(httpClient.get<Blob>(memberProfileRoute('GetMyMemberPhoto'), { params: { memberId }, responseType: 'blob' })),

  /** Uploads the member's own photo (PNG or JPEG, at most 1 MB) as the multipart field `photo`; the previous one is replaced. Never required. */
  uploadMemberPhoto: async (photo: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(memberProfileRoute('UploadMyMemberPhoto'), toFormData({ photo }))),

  removeMemberPhoto: async (): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(memberProfileRoute('RemoveMyMemberPhoto'))),

  /** A wrong current password, or a new one equal to the current one, is a 422 with the API's text. */
  changePassword: async (input: ChangePasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(authenticationRoute('ChangePassword'), input)),

  /** The Community Directory listing of the user's household (Privacy Settings), or null when the user belongs to no family of the parish. */
  directoryListing: async (): Promise<ApiResult<DirectoryListing | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DirectoryListing | null>>(directoryRoute('GetMyDirectoryListing'))),

  /** Saves the listing of the user's household (the family is the token's user's, never sent). */
  saveDirectoryListing: async (input: DirectoryListingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(directoryRoute('SaveMyDirectoryListing'), input)),
}
