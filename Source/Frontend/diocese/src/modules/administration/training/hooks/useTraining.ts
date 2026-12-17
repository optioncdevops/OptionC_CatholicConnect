import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { trainingService } from '../services/trainingService'
import type { CertificationPeriodInput, RegisterUsersInput, TrainingEventInput, UpdateAttendanceInput, UpdateRegistrationInput, UpdateRegistrationSchoolInput } from '../types/Training.types'
import {
  toCertificationPeriods,
  toCertificationSchoolOptions,
  toStaffOptions,
  toSubCategoryOptions,
  toTrainingAttendance,
  toTrainingEventDetails,
  toTrainingEvents,
  toTrainingRegistrations,
} from '../utils/trainingUtils'

/** Query keys of the Training screens: one place, so a mutation invalidates exactly what it changed. */
export const trainingKeys = {
  all: ['training'] as const,
  list: (monthsBack: number) => ['training', 'list', monthsBack] as const,
  details: (id: number) => ['training', 'details', id] as const,
  subCategories: (categoryId: number) => ['training', 'sub-categories', categoryId] as const,
  registrations: (eventId: number) => ['training', 'registrations', eventId] as const,
  staffLookup: () => ['training', 'staff-lookup'] as const,
  attendance: (sessionId: number) => ['training', 'attendance', sessionId] as const,
  certificationSchools: () => ['training', 'certification-schools'] as const,
  certificationLists: ['training', 'certification-list'] as const,
  certificationList: (organizationId: number) => ['training', 'certification-list', organizationId] as const,
}

/** Five minutes: the staff of the diocese's schools change seldom, and the lookup is the largest legacy answer here. */
const STAFF_LOOKUP_STALE_MS = 5 * 60 * 1000

/**
 * The events of the diocese, all or of the last months. The legacy API cannot page, so the list comes whole (up to about a thousand
 * events) and the table pages, sorts and searches in the browser; the previous list stays while another period loads.
 */
export const useTrainingEvents = (monthsBack: number) =>
  useQuery({ queryKey: trainingKeys.list(monthsBack), queryFn: () => trainingService.list(monthsBack), select: (result) => toTrainingEvents(result.data), placeholderData: keepPreviousData })

/** The event (none for an add, `undefined` id) and the lookups of the add or edit page; `enabled` false asks nothing (the event is not known yet). */
export const useTrainingEventDetails = (id: number | undefined, enabled = true) =>
  useQuery({ queryKey: trainingKeys.details(id ?? 0), queryFn: () => trainingService.details(id), select: (result) => toTrainingEventDetails(result.data), enabled })

/** The sub categories of the chosen category; nothing is asked until a category is chosen. */
export const useTrainingSubCategories = (categoryId: number | undefined) =>
  useQuery({ queryKey: trainingKeys.subCategories(categoryId ?? 0), queryFn: () => trainingService.subCategories(categoryId ?? 0), select: (result) => toSubCategoryOptions(result.data), enabled: Boolean(categoryId) })

/** An add or an update; answers the `ApiResult` for the page's toast. */
export function useSaveTrainingEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: TrainingEventInput): Promise<ApiResult<null>> => trainingService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: trainingKeys.all }),
  })
}

export function useDeleteTrainingEvent() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => trainingService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: trainingKeys.all }),
  })
}

/** The registrants of an event (the legacy API answers them all, up to a few hundred). */
export const useTrainingRegistrations = (eventId: number | undefined) =>
  useQuery({ queryKey: trainingKeys.registrations(eventId ?? 0), queryFn: () => trainingService.registrations(eventId ?? 0), select: (result) => toTrainingRegistrations(result.data), enabled: Boolean(eventId) })

/** Every enabled staff member of the diocese's schools, for the "add individual staff" select (searched in the browser). */
export const useStaffLookup = (enabled: boolean) =>
  useQuery({ queryKey: trainingKeys.staffLookup(), queryFn: () => trainingService.staffLookup(), select: (result) => toStaffOptions(result.data), enabled, staleTime: STAFF_LOOKUP_STALE_MS })

export function useRegisterUsers() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: RegisterUsersInput): Promise<ApiResult<null>> => trainingService.registerUsers(input),
    onSuccess: () => client.invalidateQueries({ queryKey: trainingKeys.all }),
  })
}

export function useUpdateRegistration() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: UpdateRegistrationInput): Promise<ApiResult<null>> => trainingService.updateRegistration(input),
    onSuccess: () => client.invalidateQueries({ queryKey: trainingKeys.all }),
  })
}

export function useUpdateRegistrationSchool() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: UpdateRegistrationSchoolInput): Promise<ApiResult<null>> => trainingService.updateRegistrationSchool(input),
    onSuccess: () => client.invalidateQueries({ queryKey: trainingKeys.all }),
  })
}

/** The registrants of a session and whether each attended. */
export const useTrainingAttendance = (sessionId: number | undefined) =>
  useQuery({ queryKey: trainingKeys.attendance(sessionId ?? 0), queryFn: () => trainingService.attendance(sessionId ?? 0), select: (result) => toTrainingAttendance(result.data), enabled: Boolean(sessionId) })

export function useUpdateAttendance() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: UpdateAttendanceInput): Promise<ApiResult<null>> => trainingService.updateAttendance(input),
    onSuccess: () => client.invalidateQueries({ queryKey: trainingKeys.all }),
  })
}

/** The School filter of the certification tab ("All Schools" first). */
export const useCertificationSchools = () =>
  useQuery({ queryKey: trainingKeys.certificationSchools(), queryFn: () => trainingService.certificationSchools(), select: (result) => toCertificationSchoolOptions(result.data) })

/**
 * The staff's certification periods of every school (-1) or one. The legacy API cannot page, so the list comes whole (up to about 1,400
 * people) and the table works in the browser; the previous list stays while another school loads.
 */
export const useCertificationPeriods = (organizationId: number) =>
  useQuery({ queryKey: trainingKeys.certificationList(organizationId), queryFn: () => trainingService.certificationList(organizationId), select: (result) => toCertificationPeriods(result.data), placeholderData: keepPreviousData })

export function useUpdateCertificationPeriod() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CertificationPeriodInput): Promise<ApiResult<null>> => trainingService.updateCertificationPeriod(input),
    onSuccess: () => client.invalidateQueries({ queryKey: trainingKeys.certificationLists }),
  })
}
