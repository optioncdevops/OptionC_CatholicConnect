import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { congregationService } from '../services/congregationService'
import type {
  CongregationDocumentInput,
  CongregationDocumentQuery,
  CongregationHouseFields,
  CongregationHouseQuery,
  CongregationParishFields,
  CongregationParishQuery,
  CongregationPresenceUpdateInput,
  CongregationMemberFields,
  CongregationMemberQuery,
  CongregationFormationQuery,
  CongregationAbsenceFields,
  CongregationAbsenceQuery,
  CongregationAssignmentFields,
  CongregationAssignmentQuery,
  CongregationInstitutionQuery,
} from '../types/Congregation.types'
import type { CongregationKindConfig } from '../utils/congregationUtils'
import { congregationKeys } from './useCongregations'

/**
 * Query keys of the Congregation Details page, under the kind's root key (`congregationKeys.all`): a write on a tab invalidates the presence (its counts), the list (its
 * Houses column) and that tab, and nothing of the other menu.
 */
export const congregationDetailKeys = {
  presence: (kind: CongregationKindConfig, id: number) => ['congregations', kind.key, 'presence', id] as const,
  houses: (kind: CongregationKindConfig, presenceId: number) => ['congregations', kind.key, 'houses', presenceId] as const,
  houseList: (kind: CongregationKindConfig, query: CongregationHouseQuery) => ['congregations', kind.key, 'houses', query.presenceId, 'list', query] as const,
  house: (kind: CongregationKindConfig, id: number) => ['congregations', kind.key, 'house', id] as const,
  houseOptions: (kind: CongregationKindConfig, presenceId: number) => ['congregations', kind.key, 'houses', presenceId, 'options'] as const,
  parishes: (kind: CongregationKindConfig, presenceId: number) => ['congregations', kind.key, 'parishes', presenceId] as const,
  parishList: (kind: CongregationKindConfig, query: CongregationParishQuery) => ['congregations', kind.key, 'parishes', query.presenceId, 'list', query] as const,
  parishOptions: (kind: CongregationKindConfig, presenceId: number | undefined, search: string) => ['congregations', kind.key, 'parishOptions', presenceId ?? 0, search] as const,
  documents: (kind: CongregationKindConfig, presenceId: number) => ['congregations', kind.key, 'documents', presenceId] as const,
  documentList: (kind: CongregationKindConfig, query: CongregationDocumentQuery) => ['congregations', kind.key, 'documents', query.presenceId, 'list', query] as const,
  documentTypes: (kind: CongregationKindConfig) => ['congregations', kind.key, 'documentTypes'] as const,
  memberList: (kind: CongregationKindConfig, query: CongregationMemberQuery) => ['congregations', kind.key, 'members', query.presenceId, 'list', query] as const,
  member: (kind: CongregationKindConfig, id: number) => ['congregations', kind.key, 'member', id] as const,
  personOptions: (kind: CongregationKindConfig, search: string) => ['congregations', kind.key, 'personOptions', search] as const,
  formationList: (kind: CongregationKindConfig, query: CongregationFormationQuery) => ['congregations', kind.key, 'formation', query.presenceId, 'list', query] as const,
  memberFormation: (kind: CongregationKindConfig, id: number) => ['congregations', kind.key, 'memberFormation', id] as const,
  formationStages: (kind: CongregationKindConfig) => ['congregations', kind.key, 'formationStages'] as const,
  assignmentList: (kind: CongregationKindConfig, query: CongregationAssignmentQuery) => ['congregations', kind.key, 'assignments', query] as const,
  assignmentOptions: (kind: CongregationKindConfig, presenceId: number, assignmentKind: number, search: string) => ['congregations', kind.key, 'assignmentOptions', presenceId, assignmentKind, search] as const,
  presenceAssignmentOptions: (kind: CongregationKindConfig, presenceId: number) => ['congregations', kind.key, 'assignmentOptions', presenceId] as const,
  assignmentJobRoles: (kind: CongregationKindConfig, presenceId: number, institutionId: number) => ['congregations', kind.key, 'assignmentJobRoles', presenceId, institutionId] as const,
  absenceList: (kind: CongregationKindConfig, query: CongregationAbsenceQuery) => ['congregations', kind.key, 'absences', query] as const,
  absenceOptions: (kind: CongregationKindConfig) => ['congregations', kind.key, 'absenceOptions'] as const,
  institutionList: (kind: CongregationKindConfig, query: CongregationInstitutionQuery) => ['congregations', kind.key, 'institutions', query.sponsorPresenceId, 'list', query] as const,
}

/** One presence; nothing is read without an id. */
export const useCongregationPresence = (kind: CongregationKindConfig, id: number | undefined) =>
  useQuery({ queryKey: congregationDetailKeys.presence(kind, id ?? 0), queryFn: () => congregationService.get(kind, id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export function useUpdateCongregation(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationPresenceUpdateInput) => congregationService.update(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export const useCongregationHouses = (kind: CongregationKindConfig, query: CongregationHouseQuery) =>
  useQuery({ queryKey: congregationDetailKeys.houseList(kind, query), queryFn: () => congregationService.houses(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One house for the edit dialog; nothing is read for a new house. */
export const useCongregationHouse = (kind: CongregationKindConfig, id: number | undefined) =>
  useQuery({ queryKey: congregationDetailKeys.house(kind, id ?? 0), queryFn: () => congregationService.house(kind, id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The house types and the houses of the presence (house and document dialogs). */
export const useCongregationHouseOptions = (kind: CongregationKindConfig, presenceId: number) =>
  useQuery({ queryKey: congregationDetailKeys.houseOptions(kind, presenceId), queryFn: () => congregationService.houseOptions(kind, presenceId), select: (result) => result.data })

/** Adds (`id` undefined) or updates a house; the answer carries the API message. */
export function useSaveCongregationHouse(kind: CongregationKindConfig, presenceId: number, id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (fields: CongregationHouseFields): Promise<ApiResult<number | null>> =>
      id === undefined ? congregationService.createHouse(kind, presenceId, fields) : congregationService.updateHouse(kind, id, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

/**
 * Adds a house from the + of a House select (Upload Document, Add Assignment): the presence's houses and its assignment places are read again before the call returns, so the
 * new house can be selected at once; the rest of the kind is only marked stale (not read again), so the open form keeps its unsaved edits.
 */
export function useCreateCongregationHouse(kind: CongregationKindConfig, presenceId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (fields: CongregationHouseFields): Promise<ApiResult<number>> => congregationService.createHouse(kind, presenceId, fields),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: congregationKeys.all(kind), refetchType: 'none' })
      await Promise.all([
        client.invalidateQueries({ queryKey: congregationDetailKeys.houses(kind, presenceId) }),
        client.invalidateQueries({ queryKey: congregationDetailKeys.presenceAssignmentOptions(kind, presenceId) }),
      ])
    },
  })
}

export function useDeleteCongregationHouse(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.removeHouse(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export const useCongregationParishes = (kind: CongregationKindConfig, query: CongregationParishQuery) =>
  useQuery({ queryKey: congregationDetailKeys.parishList(kind, query), queryFn: () => congregationService.parishes(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The parish search, on the server as the user types; `presenceId` leaves out the parishes the presence already links. */
export const useCongregationParishOptions = (kind: CongregationKindConfig, presenceId: number | undefined, search: string, enabled = true) =>
  useQuery({
    queryKey: congregationDetailKeys.parishOptions(kind, presenceId, search),
    queryFn: () => congregationService.parishOptions(kind, presenceId, search || undefined),
    select: (result) => result.data ?? [],
    placeholderData: keepPreviousData,
    enabled,
  })

/** Links (`id` undefined, with the parish) or updates a parish link. */
export function useSaveCongregationParish(kind: CongregationKindConfig, presenceId: number, id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ parishId, fields }: { parishId: number; fields: CongregationParishFields }): Promise<ApiResult<number | null>> =>
      id === undefined ? congregationService.createParish(kind, presenceId, parishId, fields) : congregationService.updateParish(kind, id, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useEndCongregationParish(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, endedOn }: { id: number; endedOn: string }) => congregationService.endParish(kind, id, endedOn),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useDeleteCongregationParish(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.removeParish(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export const useCongregationDocuments = (kind: CongregationKindConfig, query: CongregationDocumentQuery) =>
  useQuery({ queryKey: congregationDetailKeys.documentList(kind, query), queryFn: () => congregationService.documents(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useCongregationDocumentTypes = (kind: CongregationKindConfig) =>
  useQuery({ queryKey: congregationDetailKeys.documentTypes(kind), queryFn: () => congregationService.documentTypes(kind), select: (result) => result.data ?? [] })

export function useUploadCongregationDocument(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationDocumentInput) => congregationService.createDocument(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useDeleteCongregationDocument(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.removeDocument(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

/** Downloads one document as a file; the tab saves it with `downloadBlob`. */
export const useDownloadCongregationDocument = (kind: CongregationKindConfig) =>
  useMutation({ mutationFn: (id: number): Promise<Blob> => congregationService.downloadDocument(kind, id) })

export const useCongregationMembers = (kind: CongregationKindConfig, query: CongregationMemberQuery) =>
  useQuery({ queryKey: congregationDetailKeys.memberList(kind, query), queryFn: () => congregationService.members(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One member for the Member Details page; nothing is read without an id. */
export const useCongregationMember = (kind: CongregationKindConfig, id: number | undefined) =>
  useQuery({ queryKey: congregationDetailKeys.member(kind, id ?? 0), queryFn: () => congregationService.member(kind, id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The person search of the Add Member dialog, on the server as the user types. */
export const useCongregationPersonOptions = (kind: CongregationKindConfig, search: string) =>
  useQuery({
    queryKey: congregationDetailKeys.personOptions(kind, search),
    queryFn: () => congregationService.personOptions(kind, search || undefined),
    select: (result) => result.data ?? [],
    placeholderData: keepPreviousData,
  })

/** Adds a member; a write invalidates the kind's root key (the list's Members column, the tab, the person lists' search). */
export function useAddCongregationMember(kind: CongregationKindConfig, presenceId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ person, fields }: { person: { religiousPersonId: number | null; userId: number | null }; fields: CongregationMemberFields }) =>
      congregationService.createMember(kind, presenceId, person, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useUpdateCongregationMember(kind: CongregationKindConfig, id: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (fields: CongregationMemberFields) => congregationService.updateMember(kind, id, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useDeleteCongregationMember(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.removeMember(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

/** The Formation tab of Congregation Details: one page of the members in formation. */
export const useCongregationFormation = (kind: CongregationKindConfig, query: CongregationFormationQuery) =>
  useQuery({ queryKey: congregationDetailKeys.formationList(kind, query), queryFn: () => congregationService.formation(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The Formation tab of Member Details: the member's formation rows; nothing is read without an id. */
export const useCongregationMemberFormation = (kind: CongregationKindConfig, id: number) =>
  useQuery({ queryKey: congregationDetailKeys.memberFormation(kind, id), queryFn: () => congregationService.memberFormation(kind, id), select: (result) => result.data, enabled: id > 0 })

/** The formation stages of the menu's type (the stage filter). */
export const useCongregationFormationStages = (kind: CongregationKindConfig) =>
  useQuery({ queryKey: congregationDetailKeys.formationStages(kind), queryFn: () => congregationService.formationStages(kind), select: (result) => result.data ?? [] })

/** An Assignments tab: one page of the assignments of a presence or of a member. */
export const useCongregationAssignments = (kind: CongregationKindConfig, query: CongregationAssignmentQuery) =>
  useQuery({ queryKey: congregationDetailKeys.assignmentList(kind, query), queryFn: () => congregationService.assignments(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The places, roles and countries of one kind for the assignment dialog; the parish institutions and parishes are searched on the server as the user types. */
export const useCongregationAssignmentOptions = (kind: CongregationKindConfig, presenceId: number, assignmentKind: number, search: string) =>
  useQuery({
    queryKey: congregationDetailKeys.assignmentOptions(kind, presenceId, assignmentKind, search),
    queryFn: () => congregationService.assignmentOptions(kind, presenceId, assignmentKind, search || undefined),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    enabled: assignmentKind > 0,
  })

/** The active job roles of the chosen institution (kind 2 Institution); nothing is read before an institution is chosen. */
export const useCongregationAssignmentJobRoles = (kind: CongregationKindConfig, presenceId: number, institutionId: number) =>
  useQuery({
    queryKey: congregationDetailKeys.assignmentJobRoles(kind, presenceId, institutionId),
    queryFn: () => congregationService.assignmentJobRoles(kind, presenceId, institutionId),
    select: (result) => result.data,
    enabled: institutionId > 0,
  })

/** Adds (`id` undefined, with the member) or updates an assignment; a write invalidates the kind's root key (the Members tab's House column, the Houses tab's Residents). */
export function useSaveCongregationAssignment(kind: CongregationKindConfig, id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ memberId, fields }: { memberId: number; fields: CongregationAssignmentFields }): Promise<ApiResult<number | null>> =>
      id === undefined ? congregationService.createAssignment(kind, memberId, fields) : congregationService.updateAssignment(kind, id, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useEndCongregationAssignment(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, endDate }: { id: number; endDate: string }) => congregationService.endAssignment(kind, id, endDate),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useDeleteCongregationAssignment(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.removeAssignment(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

/** An Away & Abroad tab: one page of the absences of a presence or of a member. */
export const useCongregationAbsences = (kind: CongregationKindConfig, query: CongregationAbsenceQuery) =>
  useQuery({ queryKey: congregationDetailKeys.absenceList(kind, query), queryFn: () => congregationService.absences(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The purposes, countries and the diocese's country of the absence dialog. */
export const useCongregationAbsenceOptions = (kind: CongregationKindConfig) =>
  useQuery({ queryKey: congregationDetailKeys.absenceOptions(kind), queryFn: () => congregationService.absenceOptions(kind), select: (result) => result.data })

/** Records (`id` undefined, with the member) or updates an absence; a write invalidates the kind's root key (the Away columns). */
export function useSaveCongregationAbsence(kind: CongregationKindConfig, id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ memberId, fields }: { memberId: number; fields: CongregationAbsenceFields }): Promise<ApiResult<number | null>> =>
      id === undefined ? congregationService.createAbsence(kind, memberId, fields) : congregationService.updateAbsence(kind, id, fields),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useRecordCongregationReturn(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, returnDate }: { id: number; returnDate: string }) => congregationService.recordReturn(kind, id, returnDate),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useDeleteCongregationAbsence(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.removeAbsence(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

/** One page of the institutions of a presence (IN1, the Institutions tab, read only). */
export const useCongregationInstitutions = (kind: CongregationKindConfig, query: CongregationInstitutionQuery) =>
  useQuery({ queryKey: congregationDetailKeys.institutionList(kind, query), queryFn: () => congregationService.institutions(query), select: (result) => result.data, placeholderData: keepPreviousData })
