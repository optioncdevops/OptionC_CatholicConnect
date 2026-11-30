import { useQuery } from '@tanstack/react-query'
import { catholicSchoolService } from '../services/catholicSchoolService'
import type { DirectoryKind } from '../types/CatholicSchool.types'
import { toCatholicSchoolDetails, toCatholicSchoolList, toDirectoryContacts, toEnrollmentYears, toStudentHits, toUsDioceses } from '../utils/catholicSchoolUtils'

/** Query keys of the Catholic Schools pages: one place, so every page reads the same cache. */
export const catholicSchoolKeys = {
  all: ['catholic-schools'] as const,
  list: () => ['catholic-schools', 'list'] as const,
  details: (schoolId: number) => ['catholic-schools', 'details', schoolId] as const,
  chart: (schoolId: number) => ['catholic-schools', 'chart', schoolId] as const,
  directorySchools: () => ['catholic-schools', 'directory-schools'] as const,
  contacts: (schoolId: number, kind: DirectoryKind) => ['catholic-schools', 'contacts', schoolId, kind] as const,
  students: (searchString: string) => ['catholic-schools', 'students', searchString] as const,
  dioceseDirectory: () => ['catholic-schools', 'diocese-directory'] as const,
}

/** The school list and its totals. The legacy API cannot page, so the list comes whole: one row per Catholic school of the diocese. */
export const useCatholicSchoolList = () =>
  useQuery({ queryKey: catholicSchoolKeys.list(), queryFn: () => catholicSchoolService.list(), select: (result) => toCatholicSchoolList(result.data) })

/** One school and its current enrolment by grade. */
export const useCatholicSchoolDetails = (schoolId: number | undefined) =>
  useQuery({ queryKey: catholicSchoolKeys.details(schoolId ?? 0), queryFn: () => catholicSchoolService.details(schoolId ?? 0), select: (result) => toCatholicSchoolDetails(result.data), enabled: Boolean(schoolId) })

/** One school's students per school year; asked for only when the school shares its data (`enabled`). */
export const useEnrollmentChart = (schoolId: number | undefined, enabled: boolean) =>
  useQuery({ queryKey: catholicSchoolKeys.chart(schoolId ?? 0), queryFn: () => catholicSchoolService.enrollmentChart(schoolId ?? 0), select: (result) => toEnrollmentYears(result.data), enabled: Boolean(schoolId) && enabled })

/** The schools of the directory's school select. */
export const useDirectorySchools = () =>
  useQuery({ queryKey: catholicSchoolKeys.directorySchools(), queryFn: () => catholicSchoolService.directorySchools(), select: (result) => result.data })

/** The people of one kind at one school; nothing is asked until a school is chosen. */
export const useDirectoryContacts = (schoolId: number | undefined, kind: DirectoryKind) =>
  useQuery({ queryKey: catholicSchoolKeys.contacts(schoolId ?? 0, kind), queryFn: () => catholicSchoolService.contacts(schoolId ?? 0, kind), select: (result) => toDirectoryContacts(result.data), enabled: Boolean(schoolId) })

/** The students that match a submitted search; nothing is asked until a valid search is submitted (`searchString` undefined). */
export const useStudentSearch = (searchString: string | undefined) =>
  useQuery({ queryKey: catholicSchoolKeys.students(searchString ?? ''), queryFn: () => catholicSchoolService.searchStudents(searchString ?? ''), select: (result) => toStudentHits(result.data), enabled: searchString !== undefined })

/** Every U.S. diocese (reference data, a few hundred rows that seldom change: kept for an hour). */
export const useDioceseDirectory = () =>
  useQuery({ queryKey: catholicSchoolKeys.dioceseDirectory(), queryFn: () => catholicSchoolService.dioceseDirectory(), select: (result) => toUsDioceses(result.data), staleTime: 60 * 60 * 1000 })
