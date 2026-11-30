import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { formationService } from '../services/formationService'
import type { FormationStage, ProposeInput, SkipInput, SpiritualDirectorInput, YearLevelChange } from '../types/Formation.types'

export const formationKeys = {
  all: ['formation'] as const,
  grid: (userId: string, seminaryId: number) => ['formation', 'grid', userId, seminaryId] as const,
  checks: (seminaryId: number, seminarianId: number, toStage: string) => ['formation', 'checks', seminaryId, seminarianId, toStage] as const,
}

export function useFormation() {
  const userId = useSession((state) => state.user?.id) ?? ''
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  return useQuery({ queryKey: formationKeys.grid(userId, seminaryId), queryFn: () => formationService.get(), select: (result) => result.data })
}

export function useProposalChecks(seminarianId: number | undefined, toStage: string) {
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  return useQuery({
    queryKey: formationKeys.checks(seminaryId, seminarianId ?? 0, toStage),
    queryFn: () => formationService.checks(seminarianId ?? 0, toStage as FormationStage),
    select: (result) => result.data,
    enabled: Boolean(seminarianId) && toStage !== '',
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
export const useAssignFormator = () => useFormationChange(({ ids, formatorId }: { ids: number[]; formatorId: number }) => formationService.assignFormator(ids, formatorId))
export const useRecordSpiritualDirector = () => useFormationChange(({ id, input }: { id: number; input: SpiritualDirectorInput }) => formationService.recordSpiritualDirector(id, input))
export const useSetYearLevels = () => useFormationChange((changes: YearLevelChange[]) => formationService.setYearLevels(changes))
export const useSkipStage = () => useFormationChange((input: SkipInput) => formationService.skipStage(input))
