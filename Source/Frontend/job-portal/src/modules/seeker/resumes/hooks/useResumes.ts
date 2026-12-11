import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { resumeService } from '../services/resumeService'
import type { ResumeRenameInput, ResumeUploadAnswer, ResumeUploadInput } from '../types/Resume.types'

/** Query keys of the résumés module. */
export const resumeKeys = {
  all: ['seeker-resumes'] as const,
  list: ['seeker-resumes', 'list'] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: resumeKeys.all })
}

/** The résumé library (at most five rows). */
export const useResumes = () =>
  useQuery({ queryKey: resumeKeys.list, queryFn: resumeService.list, select: (result) => result.data })

export function useUploadResume() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ResumeUploadInput): Promise<ApiResult<ResumeUploadAnswer | null>> => resumeService.upload(input), onSuccess: refresh })
}

export function useRenameResume() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ResumeRenameInput): Promise<ApiResult<number | null>> => resumeService.rename(input), onSuccess: refresh })
}

export function useSetDefaultResume() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => resumeService.setDefault(id), onSuccess: refresh })
}

export function useDeleteResume() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => resumeService.remove(id), onSuccess: refresh })
}

/** Downloads a résumé: the file comes back as a `Blob` for the page to save. */
export const useResumeDownload = () =>
  useMutation({ mutationFn: (id: number): Promise<Blob> => resumeService.file(id) })
