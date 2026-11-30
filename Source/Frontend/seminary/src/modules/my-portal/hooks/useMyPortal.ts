import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { myPortalService } from '../services/myPortalService'
import type { MyPetitionInput, MySelfEvaluationInput, MySignInput, MyWeeklyLogInput } from '../types/MyPortal.types'

/** Every key holds the signed-in person, so "View As" never shows another seminarian's pages. */
export const myPortalKeys = {
  all: ['my-portal'] as const,
  home: (userId: string) => ['my-portal', 'home', userId] as const,
  formation: (userId: string) => ['my-portal', 'formation', userId] as const,
  evaluations: (userId: string) => ['my-portal', 'evaluations', userId] as const,
  self: (userId: string, id: number) => ['my-portal', 'self', userId, id] as const,
  report: (userId: string, id: number) => ['my-portal', 'report', userId, id] as const,
  academics: (userId: string) => ['my-portal', 'academics', userId] as const,
}

const useUserId = () => useSession((state) => state.user?.id) ?? ''

export function useMyHomeData() {
  const userId = useUserId()
  return useQuery({ queryKey: myPortalKeys.home(userId), queryFn: () => myPortalService.home(), select: (result) => result.data })
}

export function useMyFormation() {
  const userId = useUserId()
  return useQuery({ queryKey: myPortalKeys.formation(userId), queryFn: () => myPortalService.formation(), select: (result) => result.data })
}

export function useMyEvaluations() {
  const userId = useUserId()
  return useQuery({ queryKey: myPortalKeys.evaluations(userId), queryFn: () => myPortalService.evaluations(), select: (result) => result.data })
}

export function useMySelfEvaluation(id: number | undefined) {
  const userId = useUserId()
  return useQuery({ queryKey: myPortalKeys.self(userId, id ?? 0), queryFn: () => myPortalService.selfEvaluation(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

export function useMyReport(id: number | undefined) {
  const userId = useUserId()
  return useQuery({ queryKey: myPortalKeys.report(userId, id ?? 0), queryFn: () => myPortalService.report(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

export function useMyAcademics() {
  const userId = useUserId()
  return useQuery({ queryKey: myPortalKeys.academics(userId), queryFn: () => myPortalService.academics(), select: (result) => result.data })
}

/** Every change of his own pages refreshes them all (a signed report changes the home tasks, a petition the formation page). */
function useMyChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: myPortalKeys.all }) } })
}

export const useAddWeeklyLog = () => useMyChange((input: MyWeeklyLogInput) => myPortalService.addWeeklyLog(input))
export const useSubmitPetition = () => useMyChange((input: MyPetitionInput) => myPortalService.submitPetition(input))
export const useSignConsent = () => useMyChange((typedName: string) => myPortalService.signConsent(typedName))
export const useRevokeConsent = () => useMyChange(() => myPortalService.revokeConsent())
export const useSaveSelfEvaluation = () => useMyChange(({ id, input, submit }: { id: number; input: MySelfEvaluationInput; submit: boolean }) => myPortalService.saveSelfEvaluation(id, input, submit))
export const useSignReport = () => useMyChange(({ id, input }: { id: number; input: MySignInput }) => myPortalService.signReport(id, input))
