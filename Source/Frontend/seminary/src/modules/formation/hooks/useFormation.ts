import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { formationService } from '../services/formationService'
import type { AssignFormatorInput, FormationQuery, ProposeInput, SkipInput, SpiritualDirectorInput, YearLevelChange } from '../types/Formation.types'

/** The person and the seminary are in each key: another sign-in reads its own grid and rights. */
export const formationKeys = {
  all: ['formation'] as const,
  lookups: (userId: string, seminaryId: number) => ['formation', 'lookups', userId, seminaryId] as const,
  grid: (userId: string, seminaryId: number, query: FormationQuery) => ['formation', 'grid', userId, seminaryId, query] as const,
  proposals: (userId: string, seminaryId: number, query: PageQuery) => ['formation', 'proposals', userId, seminaryId, query] as const,
  checks: (seminaryId: number, seminarianId: number, stageId: number) => ['formation', 'checks', seminaryId, seminarianId, stageId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useFormationLookups() {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: formationKeys.lookups(userId, seminaryId), queryFn: () => formationService.lookups(), select: (result) => result.data })
}

export function useFormation(query: FormationQuery, enabled = true) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: formationKeys.grid(userId, seminaryId, query), queryFn: () => formationService.grid(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })
}

export function useProposals(query: PageQuery) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: formationKeys.proposals(userId, seminaryId, query), queryFn: () => formationService.proposals(query), select: (result) => result.data, placeholderData: keepPreviousData })
}

export function useProposalChecks(seminarianId: number | undefined, stageId: number | null | undefined) {
  const { seminaryId } = useScope()
  return useQuery({
    queryKey: formationKeys.checks(seminaryId, seminarianId ?? 0, stageId ?? 0),
    queryFn: () => formationService.checks(seminarianId ?? 0, stageId ?? 0),
    select: (result) => result.data,
    enabled: Boolean(seminarianId) && Boolean(stageId),
  })
}

/** Every change of Formation reads the grid again (a stage, a Formator, a proposal). */
function useFormationChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: formationKeys.all }) } })
}

export const usePropose = () => useFormationChange((input: ProposeInput) => formationService.propose(input))
export const useApproveProposal = () => useFormationChange((id: number) => formationService.approve(id))
export const useRejectProposal = () => useFormationChange(({ id, reason }: { id: number; reason: string }) => formationService.reject(id, reason))
export const useAssignFormator = () => useFormationChange((input: AssignFormatorInput) => formationService.assignFormator(input))
export const useSaveSpiritualDirector = () => useFormationChange((input: SpiritualDirectorInput) => formationService.saveSpiritualDirector(input))
export const useSaveYearLevels = () => useFormationChange((changes: YearLevelChange[]) => formationService.saveYearLevels(changes))
export const useSkipStage = () => useFormationChange((input: SkipInput) => formationService.skipStage(input))
