import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type {
  ProfileBadgesInput, ProfileCertificationsInput, ProfileEducationInput, ProfileExperiencesInput, ProfileLanguagesInput, ProfileSkillsInput, ProfileSummaryInput,
} from '../types/Profile.types'

/** Query keys of the profile module. */
export const profileKeys = {
  all: ['seeker-profile'] as const,
  profile: ['seeker-profile', 'profile'] as const,
  options: ['seeker-profile', 'options'] as const,
}

/** After a section is saved the profile is read again (its completeness and the section change). */
const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: profileKeys.profile })
}

/** The whole profile, read again every time the page opens (a résumé or the preferences, saved on other pages, change its completeness). */
export const useMyProfile = () =>
  useQuery({ queryKey: profileKeys.profile, queryFn: profileService.get, select: (result) => result.data, refetchOnMount: 'always' })

/** The lookups of the profile forms. */
export const useProfileOptions = () =>
  useQuery({ queryKey: profileKeys.options, queryFn: profileService.options, select: (result) => result.data })

export function useSaveProfileSummary() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ProfileSummaryInput): Promise<ApiResult<number | null>> => profileService.saveSummary(input), onSuccess: refresh })
}

export function useSaveExperiences() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ProfileExperiencesInput): Promise<ApiResult<number | null>> => profileService.saveExperiences(input), onSuccess: refresh })
}

export function useSaveEducation() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ProfileEducationInput): Promise<ApiResult<number | null>> => profileService.saveEducation(input), onSuccess: refresh })
}

export function useSaveCertifications() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ProfileCertificationsInput): Promise<ApiResult<number | null>> => profileService.saveCertifications(input), onSuccess: refresh })
}

export function useSaveSkills() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ProfileSkillsInput): Promise<ApiResult<number | null>> => profileService.saveSkills(input), onSuccess: refresh })
}

export function useSaveLanguages() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ProfileLanguagesInput): Promise<ApiResult<number | null>> => profileService.saveLanguages(input), onSuccess: refresh })
}

export function useSaveBadges() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ProfileBadgesInput): Promise<ApiResult<number | null>> => profileService.saveBadges(input), onSuccess: refresh })
}
