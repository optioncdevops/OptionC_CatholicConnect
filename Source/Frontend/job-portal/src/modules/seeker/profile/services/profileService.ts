import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  ProfileBadgesInput, ProfileCertificationsInput, ProfileEducationInput, ProfileExperiencesInput, ProfileLanguagesInput, ProfileOptions, ProfileSkillsInput, ProfileSummaryInput,
  SeekerProfile,
} from '../types/Profile.types'

const route = (action: string) => apiPath('jobPortal', 'Profile', action)

/**
 * The signed-in Job Seeker's own profile (Job Portal API, `ProfileController`, Job Seeker accounts only; the account is the token's, never sent): the whole
 * profile with its badges and completeness, the lookups of the forms, and one save per section, each replacing that section as a whole.
 */
export const profileService = {
  get: async (): Promise<ApiResult<SeekerProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeekerProfile>>(route('GetMyProfile'))),

  options: async (): Promise<ApiResult<ProfileOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ProfileOptions>>(route('GetProfileOptions'))),

  saveSummary: async (input: ProfileSummaryInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveProfileSummary'), input)),

  saveExperiences: async (input: ProfileExperiencesInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveExperiences'), input)),

  saveEducation: async (input: ProfileEducationInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveEducation'), input)),

  saveCertifications: async (input: ProfileCertificationsInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveCertifications'), input)),

  saveSkills: async (input: ProfileSkillsInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveSkills'), input)),

  saveLanguages: async (input: ProfileLanguagesInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveLanguages'), input)),

  saveBadges: async (input: ProfileBadgesInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveBadges'), input)),
}
