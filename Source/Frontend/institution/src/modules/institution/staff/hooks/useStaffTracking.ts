import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import type { FeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { staffTrackingService } from '../services/staffTrackingService'
import type {
  CredentialKind,
  SafeEnvironmentInput,
  SafeEnvironmentUpdateInput,
  StaffCredentialInput,
  StaffCredentialQuery,
  StaffCredentialUpdateInput,
  StaffExitInput,
  StaffExitUpdateInput,
  StaffRecognitionInput,
  StaffRecognitionQuery,
  StaffRecognitionUpdateInput,
} from '../types/StaffTracking.types'
import { staffKeys } from './useStaff'

/** Query keys of the staff tracking tabs (under the Staff keys, so a change of a staff row refreshes them too). */
export const staffTrackingKeys = {
  all: [...staffKeys.all, 'tracking'] as const,
  safeEnvironment: (staffId: number) => [...staffKeys.all, 'tracking', 'safe-environment', staffId] as const,
  credentials: (query: StaffCredentialQuery) => [...staffKeys.all, 'tracking', 'credentials', query] as const,
  credential: (id: number) => [...staffKeys.all, 'tracking', 'credential', id] as const,
  credentialTypes: (kind: CredentialKind) => ['staff-tracking', 'credential-types', kind] as const,
  serviceRecord: (staffId: number) => [...staffKeys.all, 'tracking', 'service-record', staffId] as const,
  recognitions: (query: StaffRecognitionQuery) => [...staffKeys.all, 'tracking', 'recognitions', query] as const,
  recognition: (id: number) => [...staffKeys.all, 'tracking', 'recognition', id] as const,
  exit: (staffId: number) => [...staffKeys.all, 'tracking', 'exit', staffId] as const,
  exitReasons: ['staff-tracking', 'exit-reasons'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/**
 * The right of the signed-in account on a grantable feature without a menu link (11 Safe Environment, 12 Licences And Certifications, script 742): the menu the API sends
 * holds them by id. Only hides controls: the API checks the right on every request.
 */
export function useTrackingFeatureAccess(featureId: number): FeatureAccess {
  const menu = useSession((state) => state.menu)
  if (menu.length === 0) return { canRead: true, canWrite: true }
  const entry = menu.find((item) => item.featureId === featureId)
  return { canRead: entry !== undefined, canWrite: entry?.accessRight === 1 }
}

/** The safe-environment record of the person (feature 11). */
export const useSafeEnvironment = (staffId: number, enabled: boolean) =>
  useQuery({ queryKey: staffTrackingKeys.safeEnvironment(staffId), queryFn: () => staffTrackingService.safeEnvironment(staffId), select: (result) => result.data, enabled })

/** One page of a credential list of the person (feature 12). */
export const useStaffCredentials = (query: StaffCredentialQuery) =>
  useQuery({ queryKey: staffTrackingKeys.credentials(query), queryFn: () => staffTrackingService.credentials(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One credential with its notes, read when the dialog opens. */
export const useStaffCredential = (id: number | undefined) =>
  useQuery({ queryKey: staffTrackingKeys.credential(id ?? 0), queryFn: () => staffTrackingService.credential(id ?? 0), select: (result) => result.data, enabled: Boolean(id), gcTime: 0 })

/** The active types of a kind and Other (fixed rows, read once). */
export const useCredentialTypes = (kind: CredentialKind) =>
  useQuery({ queryKey: staffTrackingKeys.credentialTypes(kind), queryFn: () => staffTrackingService.credentialTypes(kind), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** The service record of the person: years of service, role history and milestones. */
export const useServiceRecord = (staffId: number) =>
  useQuery({ queryKey: staffTrackingKeys.serviceRecord(staffId), queryFn: () => staffTrackingService.serviceRecord(staffId), select: (result) => result.data })

/** One page of the awards of the person. */
export const useStaffRecognitions = (query: StaffRecognitionQuery) =>
  useQuery({ queryKey: staffTrackingKeys.recognitions(query), queryFn: () => staffTrackingService.recognitions(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One award with its note, read when the dialog opens. */
export const useStaffRecognition = (id: number | undefined) =>
  useQuery({ queryKey: staffTrackingKeys.recognition(id ?? 0), queryFn: () => staffTrackingService.recognition(id ?? 0), select: (result) => result.data, enabled: Boolean(id), gcTime: 0 })

/** The exit of the person and what the caller may do. */
export const useStaffExit = (staffId: number) =>
  useQuery({ queryKey: staffTrackingKeys.exit(staffId), queryFn: () => staffTrackingService.exit(staffId), select: (result) => result.data })

/** The active exit reasons (fixed rows, read once). */
export const useExitReasons = () =>
  useQuery({ queryKey: staffTrackingKeys.exitReasons, queryFn: () => staffTrackingService.exitReasons(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** Downloads a copy (safe environment or credential); the page saves the blob under the client's file name. */
export const useDownloadTrackingCopy = () =>
  useMutation({ mutationFn: (input: { kind: 'safe-environment' | 'credential'; id: number }): Promise<Blob> => (input.kind === 'credential' ? staffTrackingService.credentialFile(input.id) : staffTrackingService.safeEnvironmentFile(input.id)) })

/** A mutation of a tracking tab: answers the `ApiResult` for the toast and refreshes the tabs (an exit refreshes the Staff list and the details too). */
function useTrackingMutation<TInput, TData>(mutationFn: (input: TInput) => Promise<ApiResult<TData>>, refreshStaff = false) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: refreshStaff ? staffKeys.all : staffTrackingKeys.all }) })
}

export const useSaveSafeEnvironment = () => useTrackingMutation((input: SafeEnvironmentInput) => staffTrackingService.saveSafeEnvironment(input))
export const useUpdateSafeEnvironment = () => useTrackingMutation((input: SafeEnvironmentUpdateInput) => staffTrackingService.updateSafeEnvironment(input))
export const useDeleteSafeEnvironment = () => useTrackingMutation((id: number) => staffTrackingService.deleteSafeEnvironment(id))
export const useSaveStaffCredential = () => useTrackingMutation((input: StaffCredentialInput) => staffTrackingService.saveCredential(input))
export const useUpdateStaffCredential = () => useTrackingMutation((input: StaffCredentialUpdateInput) => staffTrackingService.updateCredential(input))
export const useDeleteStaffCredential = () => useTrackingMutation((id: number) => staffTrackingService.deleteCredential(id))
export const useSaveStaffRecognition = () => useTrackingMutation((input: StaffRecognitionInput) => staffTrackingService.saveRecognition(input))
export const useUpdateStaffRecognition = () => useTrackingMutation((input: StaffRecognitionUpdateInput) => staffTrackingService.updateRecognition(input))
export const useDeleteStaffRecognition = () => useTrackingMutation((id: number) => staffTrackingService.deleteRecognition(id))
export const useSaveStaffExit = () => useTrackingMutation((input: StaffExitInput) => staffTrackingService.saveExit(input), true)
export const useUpdateStaffExit = () => useTrackingMutation((input: StaffExitUpdateInput) => staffTrackingService.updateExit(input))
