import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  BudgetEventPick,
  BudgetEventPickQuery,
  BudgetForm,
  BudgetIdsInput,
  BudgetInput,
  BudgetPage,
  BudgetQuery,
  Expense,
  ExpenseInput,
  ExpenseQuery,
} from '../types/Budget.types'

const route = (action: string) => apiPath('event', 'Budget', action)

/**
 * Budgets (Event API, `BudgetController`): the budgets of one event of the signed-in user's parish with their expenses and expense attachments.
 * The event and the row ids travel in the query string, a save is JSON, an attachment is multipart (part `file`); the parish and the user are never
 * sent. Both lists are paged, sorted and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11),
 * except `attachment`, the file itself.
 */
export const budgetService = {
  list: async (query: BudgetQuery): Promise<ApiResult<BudgetPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BudgetPage>>(route('GetBudgets'), { params: query })),

  /** The budget form: the header, the budget (`id` 0 gives the blank form, no budget) and the categories. */
  get: async (eventId: number, id: number): Promise<ApiResult<BudgetForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BudgetForm>>(route('GetBudgetById'), { params: { eventId, id } })),

  /** Adds a budget (201); the answer's data is the new budget id. */
  create: async (eventId: number, input: BudgetInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveBudget'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: BudgetInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateBudget'), input, { params: { eventId, id } })),

  /** Deletes 1 to 100 budgets of the event with their expenses and attachments (the ids go in the body). */
  remove: async (eventId: number, input: BudgetIdsInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteBudgets'), { params: { eventId }, data: input })),

  expenses: async (query: ExpenseQuery): Promise<ApiResult<PagedResult<Expense>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Expense>>>(route('GetExpenses'), { params: query })),

  /** Adds an expense to a budget (201); the answer's data is the new expense id. */
  createExpense: async (eventId: number, budgetId: number, input: ExpenseInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveExpense'), input, { params: { eventId, budgetId } })),

  updateExpense: async (eventId: number, id: number, input: ExpenseInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateExpense'), input, { params: { eventId, id } })),

  removeExpense: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteExpense'), { params: { eventId, id } })),

  /** Uploads the attachment of an expense (PDF, PNG or JPEG, at most 2 MB; it replaces the stored one), the part name is `file`. */
  uploadAttachment: async (eventId: number, id: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadExpenseAttachment'), toFormData({ file }), { params: { eventId, id } })),

  removeAttachment: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteExpenseAttachment'), { params: { eventId, id } })),

  /** The attachment of an expense as a file (it needs the bearer token, so it is fetched as a blob). */
  attachment: async (eventId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetExpenseAttachment'), { params: { eventId, id }, responseType: 'blob' }),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: BudgetEventPickQuery): Promise<ApiResult<PagedResult<BudgetEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BudgetEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}
