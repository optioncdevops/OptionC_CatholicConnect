import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { academicsService } from '../services/academicsService'
import type { CourseInput, CourseQuery, EnrollInput, GradeInput, SemesterInput } from '../types/Academics.types'

/** The person and the seminary are part of every key: a Faculty member and an Admin never share a cached course list. */
export const academicsKeys = {
  all: ['academics'] as const,
  lookups: (userId: string, seminaryId: number) => ['academics', 'lookups', userId, seminaryId] as const,
  courses: (userId: string, seminaryId: number, query: CourseQuery) => ['academics', 'courses', userId, seminaryId, query] as const,
  course: (userId: string, seminaryId: number, id: number) => ['academics', 'course', userId, seminaryId, id] as const,
  lockPreview: (seminaryId: number, semesterId: number) => ['academics', 'lock-preview', seminaryId, semesterId] as const,
  transcripts: (userId: string, seminaryId: number, query: PageQuery) => ['academics', 'transcripts', userId, seminaryId, query] as const,
  transcript: (seminaryId: number, seminarianId: number) => ['academics', 'transcript', seminaryId, seminarianId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useAcademicsLookups() {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: academicsKeys.lookups(userId, seminaryId), queryFn: () => academicsService.lookups(), select: (result) => result.data })
}

export function useCourses(query: CourseQuery) {
  const { userId, seminaryId } = useScope()
  return useQuery({
    queryKey: academicsKeys.courses(userId, seminaryId, query), queryFn: () => academicsService.courses(query), select: (result) => result.data,
    enabled: query.semesterId > 0, placeholderData: keepPreviousData,
  })
}

export function useCourse(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: academicsKeys.course(userId, seminaryId, id ?? 0), queryFn: () => academicsService.course(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

export function useLockPreview(semesterId: number | undefined, enabled: boolean) {
  const { seminaryId } = useScope()
  return useQuery({ queryKey: academicsKeys.lockPreview(seminaryId, semesterId ?? 0), queryFn: () => academicsService.lockPreview(semesterId ?? 0), select: (result) => result.data, enabled: enabled && Boolean(semesterId) })
}

export function useTranscripts(query: PageQuery) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: academicsKeys.transcripts(userId, seminaryId, query), queryFn: () => academicsService.transcripts(query), select: (result) => result.data, placeholderData: keepPreviousData })
}

export function useTranscript(seminarianId: number | undefined) {
  const { seminaryId } = useScope()
  return useQuery({ queryKey: academicsKeys.transcript(seminaryId, seminarianId ?? 0), queryFn: () => academicsService.transcript(seminarianId ?? 0), select: (result) => result.data, enabled: Boolean(seminarianId) })
}

/** Every change in Academics refreshes the semesters, courses, grades and transcripts (a lock changes the transcripts). */
function useAcademicsChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: academicsKeys.all }) } })
}

export const useAddSemester = () => useAcademicsChange((input: SemesterInput) => academicsService.addSemester(input))
export const useSaveCourse = () => useAcademicsChange(({ id, input }: { id: number | null; input: CourseInput }) => academicsService.saveCourse(id, input))
export const useEnroll = () => useAcademicsChange((input: EnrollInput) => academicsService.enroll(input))
export const useRemoveEnrollment = () => useAcademicsChange(({ courseId, seminarianId }: { courseId: number; seminarianId: number }) => academicsService.removeEnrollment(courseId, seminarianId))
export const useSaveGrades = () => useAcademicsChange(({ id, rows, submit }: { id: number; rows: GradeInput[]; submit: boolean }) => academicsService.saveGrades(id, rows, submit))
export const useLockSemester = () => useAcademicsChange(({ semesterId, markIncomplete }: { semesterId: number; markIncomplete: boolean }) => academicsService.lockSemester(semesterId, markIncomplete))
export const useReleaseTranscript = () => useAcademicsChange((seminarianId: number) => academicsService.releaseTranscript(seminarianId))
