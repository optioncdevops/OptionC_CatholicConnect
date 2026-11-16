import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { budgetService } from '../services/budgetService'
import type { BudgetEventPickQuery, BudgetIdsInput, BudgetInput, BudgetQuery, ExpenseInput, ExpenseQuery } from '../types/Budget.types'

/** Query keys of the budgets module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const budgetKeys = {
  lists: ['budgets', 'list'] as const,
  list: (query: BudgetQuery) => ['budgets', 'list', query] as const,
  details: ['budgets', 'detail'] as const,
  detail: (eventId: number, id: number) => ['budgets', 'detail', eventId, id] as const,
  expenses: ['budgets', 'expenses'] as const,
  expensePage: (query: ExpenseQuery) => ['budgets', 'expenses', query] as const,
  events: (query: BudgetEventPickQuery) => ['budgets', 'events', query] as const,
}

/** Refetches the lists, the open budget and its expenses after a change (the totals of a budget change with its expenses). */
const invalidateBudgets = async (client: QueryClient): Promise<void> => {
  await Promise.all([
    client.invalidateQueries({ queryKey: budgetKeys.lists }),
    client.invalidateQueries({ queryKey: budgetKeys.details }),
    client.invalidateQueries({ queryKey: budgetKeys.expenses }),
  ])
}

/** One page of the budgets of the event with the totals; the previous rows stay on screen while the next page loads. No event (id 0), no call. */
export const useBudgetList = (query: BudgetQuery) =>
  useQuery({ queryKey: budgetKeys.list(query), queryFn: () => budgetService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The budget form (`id` 0 is the blank add form), read from the API every time the page opens (never from a cache). No event, no call. */
export const useBudgetForm = (eventId: number, id: number) =>
  useQuery({
    queryKey: budgetKeys.detail(eventId, id),
    queryFn: () => budgetService.get(eventId, id),
    select: (result) => result.data,
    enabled: eventId > 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** One page of the expenses of a budget; the previous rows stay on screen while the next page loads. */
export const useExpenseList = (query: ExpenseQuery) =>
  useQuery({ queryKey: budgetKeys.expensePage(query), queryFn: () => budgetService.expenses(query), select: (result) => result.data, enabled: query.eventId > 0 && query.budgetId > 0, placeholderData: keepPreviousData })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useBudgetEventPicks = (query: BudgetEventPickQuery) =>
  useQuery({ queryKey: budgetKeys.events(query), queryFn: () => budgetService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the budgets refetch. */
export function useCreateBudget() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: BudgetInput }): Promise<ApiResult<number>> => budgetService.create(eventId, input),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the budgets refetch. */
export function useUpdateBudget() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: BudgetInput }): Promise<ApiResult<null>> => budgetService.update(eventId, id, input),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** A delete of one or more budgets answers with the `ApiResult` for the page's toast; the budgets refetch. */
export function useDeleteBudgets() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: BudgetIdsInput }): Promise<ApiResult<null>> => budgetService.remove(eventId, input),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** An expense add answers with the `ApiResult` (and the new id); the budgets and expenses refetch. */
export function useCreateExpense() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, budgetId, input }: { eventId: number; budgetId: number; input: ExpenseInput }): Promise<ApiResult<number>> => budgetService.createExpense(eventId, budgetId, input),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** An expense update answers with the `ApiResult` for the page's toast; the budgets and expenses refetch. */
export function useUpdateExpense() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, input }: { eventId: number; id: number; input: ExpenseInput }): Promise<ApiResult<null>> => budgetService.updateExpense(eventId, id, input),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** An expense delete answers with the `ApiResult` for the page's toast; the budgets and expenses refetch. */
export function useDeleteExpense() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => budgetService.removeExpense(eventId, id),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** The upload of an expense attachment answers with the `ApiResult`; the expenses refetch. */
export function useUploadExpenseAttachment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id, file }: { eventId: number; id: number; file: File }): Promise<ApiResult<null>> => budgetService.uploadAttachment(eventId, id, file),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** The removal of an expense attachment answers with the `ApiResult`; the expenses refetch. */
export function useDeleteExpenseAttachment() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => budgetService.removeAttachment(eventId, id),
    onSuccess: () => invalidateBudgets(client),
  })
}

/** Fetches the attachment of an expense as a file on demand (the download button); never cached. */
export function useDownloadExpenseAttachment() {
  return useMutation({ mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<Blob> => budgetService.attachment(eventId, id) })
}
