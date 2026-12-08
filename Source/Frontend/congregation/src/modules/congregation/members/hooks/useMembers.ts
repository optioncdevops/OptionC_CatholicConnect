import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { memberService } from '../services/memberService'
import type {
  AbsenceFields,
  AbsenceQuery,
  AssignmentFields,
  AssignmentQuery,
  FormationQuery,
  FormationStageInput,
  MemberFields,
  MemberQuery,
  MemberTransferInput,
} from '../types/Member.types'

/**
 * Query keys of the member screens, under one root: a write invalidates the root, so the Members list (its House and Away columns), Member Details and the
 * Formation, Assignments and Away & Abroad lists show the change.
 */
export const memberKeys = {
  all: ['portal-members'] as const,
  presences: ['portal-members', 'presences'] as const,
  houses: (presenceId: number | undefined) => ['portal-members', 'houses', presenceId ?? 0] as const,
  list: (query: MemberQuery) => ['portal-members', 'list', query] as const,
  detail: (id: number) => ['portal-members', 'detail', id] as const,
  transfers: (memberId: number) => ['portal-members', 'transfers', memberId] as const,
  formationList: (query: FormationQuery) => ['portal-members', 'formation', query] as const,
  memberFormation: (id: number) => ['portal-members', 'memberFormation', id] as const,
  formationStages: ['portal-members', 'formationStages'] as const,
  assignmentList: (query: AssignmentQuery) => ['portal-members', 'assignments', query] as const,
  assignmentOptions: (presenceId: number, assignmentKind: number, search: string) => ['portal-members', 'assignmentOptions', presenceId, assignmentKind, search] as const,
  assignmentJobRoles: (presenceId: number, institutionId: number) => ['portal-members', 'assignmentJobRoles', presenceId, institutionId] as const,
  absenceList: (query: AbsenceQuery) => ['portal-members', 'absences', query] as const,
  absenceOptions: (presenceId: number | undefined) => ['portal-members', 'absenceOptions', presenceId ?? 0] as const,
}

/** The largest page the API serves: every assignment or absence of one member fits in it. */
const MEMBER_RECORDS_PAGE_SIZE = 100

/** A mutation whose success invalidates every member query. */
function useMemberMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: memberKeys.all }) })
}

/** The dioceses of the scope (filters, the Diocese select of a new member, the Transfer dialog). */
export const useMemberPresences = () =>
  useQuery({ queryKey: memberKeys.presences, queryFn: () => memberService.presenceOptions(), select: (result) => result.data.items })

/** The houses of a presence, or of the whole scope (the House filter). */
export const useMemberHouses = (presenceId: number | undefined) =>
  useQuery({ queryKey: memberKeys.houses(presenceId), queryFn: () => memberService.houseOptions(presenceId), select: (result) => result.data.houses })

export const useMembers = (query: MemberQuery) =>
  useQuery({ queryKey: memberKeys.list(query), queryFn: () => memberService.members(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One member (Member Details, the edit form); nothing is read without an id. */
export const useMember = (id: number | undefined) =>
  useQuery({ queryKey: memberKeys.detail(id ?? 0), queryFn: () => memberService.member(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** Adds (`id` undefined, with the presence) or updates a member; the answer carries the message of the API. */
export const useSaveMember = (id: number | undefined) =>
  useMemberMutation(({ presenceId, fields }: { presenceId: number; fields: MemberFields }): Promise<ApiResult<number | null>> =>
    id === undefined ? memberService.createMember(presenceId, fields) : memberService.updateMember(id, fields))

export const useDeleteMember = () => useMemberMutation((id: number) => memberService.removeMember(id))

export const useTransferMember = () => useMemberMutation((input: MemberTransferInput) => memberService.transferMember(input))

/** The transfer history of a member. */
export const useTransferHistory = (memberId: number) =>
  useQuery({ queryKey: memberKeys.transfers(memberId), queryFn: () => memberService.transferHistory(memberId), select: (result) => result.data ?? [], enabled: memberId > 0 })

export const useFormation = (query: FormationQuery) =>
  useQuery({ queryKey: memberKeys.formationList(query), queryFn: () => memberService.formation(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The formation rows of a member. */
export const useMemberFormation = (id: number) =>
  useQuery({ queryKey: memberKeys.memberFormation(id), queryFn: () => memberService.memberFormation(id), select: (result) => result.data, enabled: id > 0 })

/** The formation stages of the congregation's type (the Stage filter and the stage form). */
export const useFormationStages = () =>
  useQuery({ queryKey: memberKeys.formationStages, queryFn: () => memberService.formationStages(), select: (result) => result.data ?? [] })

export const useSaveFormationStage = () => useMemberMutation((input: FormationStageInput) => memberService.saveFormationStage(input))

export const useDeleteFormationStage = () => useMemberMutation((id: number) => memberService.removeFormationStage(id))

export const useAssignments = (query: AssignmentQuery) =>
  useQuery({ queryKey: memberKeys.assignmentList(query), queryFn: () => memberService.assignments(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The places, roles and countries of one kind; parish institutions and parishes are searched on the server as the user types. Nothing is read without a presence. */
export const useAssignmentOptions = (presenceId: number, assignmentKind: number, search: string) =>
  useQuery({
    queryKey: memberKeys.assignmentOptions(presenceId, assignmentKind, search),
    queryFn: () => memberService.assignmentOptions(presenceId, assignmentKind, search || undefined),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    enabled: presenceId > 0 && assignmentKind > 0,
  })

/** The active job roles of the chosen institution (kind 2 Institution); nothing is read before a presence and an institution are known. */
export const useAssignmentJobRoles = (presenceId: number, institutionId: number) =>
  useQuery({
    queryKey: memberKeys.assignmentJobRoles(presenceId, institutionId),
    queryFn: () => memberService.assignmentJobRoles(presenceId, institutionId),
    select: (result) => result.data,
    enabled: presenceId > 0 && institutionId > 0,
  })

/** Adds (`id` undefined, with the member) or updates an assignment. */
export const useSaveAssignment = (id: number | undefined) =>
  useMemberMutation(({ memberId, fields }: { memberId: number; fields: AssignmentFields }): Promise<ApiResult<number | null>> =>
    id === undefined ? memberService.createAssignment(memberId, fields) : memberService.updateAssignment(id, fields))

/** One assignment of a member (Edit Assignment), found among the member's assignments: the API lists them and has no single-assignment read. */
export const useMemberAssignment = (memberId: number | undefined, id: number | undefined) =>
  useQuery({
    queryKey: memberKeys.assignmentList({ memberId: memberId ?? 0, pageNumber: 1, pageSize: MEMBER_RECORDS_PAGE_SIZE }),
    queryFn: () => memberService.assignments({ memberId: memberId ?? 0, pageNumber: 1, pageSize: MEMBER_RECORDS_PAGE_SIZE }),
    select: (result) => result.data.items.find((row) => row.id === id) ?? null,
    enabled: Boolean(memberId) && Boolean(id),
  })

export const useEndAssignment = () => useMemberMutation(({ id, endDate }: { id: number; endDate: string }) => memberService.endAssignment(id, endDate))

export const useDeleteAssignment = () => useMemberMutation((id: number) => memberService.removeAssignment(id))

export const useAbsences = (query: AbsenceQuery) =>
  useQuery({ queryKey: memberKeys.absenceList(query), queryFn: () => memberService.absences(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The purposes, countries and the diocese's country of the absence form. */
export const useAbsenceOptions = (presenceId: number | undefined) =>
  useQuery({ queryKey: memberKeys.absenceOptions(presenceId), queryFn: () => memberService.absenceOptions(presenceId), select: (result) => result.data })

/** Records (`id` undefined, with the member) or updates an absence. */
export const useSaveAbsence = (id: number | undefined) =>
  useMemberMutation(({ memberId, fields }: { memberId: number; fields: AbsenceFields }): Promise<ApiResult<number | null>> =>
    id === undefined ? memberService.createAbsence(memberId, fields) : memberService.updateAbsence(id, fields))

/** One absence of a member (Edit Absence), found among the member's absences: the API lists them and has no single-absence read. */
export const useMemberAbsence = (memberId: number | undefined, id: number | undefined) =>
  useQuery({
    queryKey: memberKeys.absenceList({ memberId: memberId ?? 0, pageNumber: 1, pageSize: MEMBER_RECORDS_PAGE_SIZE }),
    queryFn: () => memberService.absences({ memberId: memberId ?? 0, pageNumber: 1, pageSize: MEMBER_RECORDS_PAGE_SIZE }),
    select: (result) => result.data.items.find((row) => row.id === id) ?? null,
    enabled: Boolean(memberId) && Boolean(id),
  })

export const useRecordReturn = () => useMemberMutation(({ id, returnDate }: { id: number; returnDate: string }) => memberService.recordReturn(id, returnDate))

export const useDeleteAbsence = () => useMemberMutation((id: number) => memberService.removeAbsence(id))
