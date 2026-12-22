import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { clergyAssignmentService } from '../services/clergyAssignmentService'
import type { ClergyTransferInput, PostAssignmentInput } from '../types/ClergyAssignment.types'

/** Query keys of the clergy assignments module: one place, so every change invalidates exactly what it changed. */
export const clergyAssignmentKeys = {
  all: ['clergy-assignments'] as const,
  overview: ['clergy-assignments', 'overview'] as const,
}

export const useClergyAssignmentOverview = () =>
  useQuery({ queryKey: clergyAssignmentKeys.overview, queryFn: () => clergyAssignmentService.getOverview(), select: (result) => result.data })

/** A transfer answers with the `ApiResult` (the number of priests moved) for the page's toast and refreshes every list of the page. */
export function useTransferClergy() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ClergyTransferInput) => clergyAssignmentService.transfer(input),
    onSuccess: () => client.invalidateQueries({ queryKey: clergyAssignmentKeys.all }),
  })
}

/** Adds or changes an assignment (the input holds the id of a change) and refreshes every list: the priest also moves between tabs and records. */
export function useSaveAssignment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PostAssignmentInput) => clergyAssignmentService.saveAssignment(input),
    onSuccess: () => client.invalidateQueries({ queryKey: clergyAssignmentKeys.all }),
  })
}

/** Ends an assignment today, or records the return of a priest sent for study. */
export function useEndAssignment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => clergyAssignmentService.endAssignment(id),
    onSuccess: () => client.invalidateQueries({ queryKey: clergyAssignmentKeys.all }),
  })
}
