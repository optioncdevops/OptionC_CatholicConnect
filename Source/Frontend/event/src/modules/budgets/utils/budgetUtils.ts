import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Budget,
  BudgetDetail,
  BudgetEventPick,
  BudgetEventPickQuery,
  BudgetFormState,
  BudgetFormValues,
  BudgetInput,
  BudgetLookup,
  BudgetQuery,
  Expense,
  ExpenseFormValues,
  ExpenseInput,
  ExpenseQuery,
} from '../types/Budget.types'
import { BUDGET_CODES } from '../validators/Budget.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const BUDGET_PICK_PAGE_SIZE = 25

/** The page size of the expense table of a budget. */
export const EXPENSE_PAGE_SIZE = 10

/** The decimals of an amount. */
const AMOUNT_DECIMALS = 2

const amountFormat = new Intl.NumberFormat('en-US', { minimumFractionDigits: AMOUNT_DECIMALS, maximumFractionDigits: AMOUNT_DECIMALS })

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the budget list of an event. */
export const budgetListPath = (eventId: number): string => `/budgets?eventId=${String(eventId)}`

/** The edit identity of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toBudgetFormState = (state: unknown): BudgetFormState | undefined => {
  const value = state as Partial<BudgetFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  if (eventId === undefined) return undefined
  return { eventId, id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the budget list from the event and the table state (sort keys `name`, `estimated`, `allotted`, `balance`). */
export const toBudgetQuery = (eventId: number | undefined, state: TableState): BudgetQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the expense table of a budget from the table state (sort keys `date`, `name`, `amount`; the API sorts by date, newest first, by default). */
export const toExpenseQuery = (eventId: number, budgetId: number, state: TableState): ExpenseQuery => ({
  eventId,
  budgetId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toBudgetEventPickQuery = (search: string): BudgetEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: BUDGET_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toBudgetEventOptions = (items: readonly BudgetEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The categories of the parish as the options of the Category select (the id as text). */
export const toCategoryOptions = (items: readonly BudgetLookup[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** An amount as the page shows it: two decimals with thousands separators and the currency code of the event (`1,250.00 USD`). */
export const amountText = (amount: number, currencyCode: string): string => `${amountFormat.format(amount)} ${currencyCode}`.trim()

/** The label of the status of a budget (1 In Progress, 2 Completed). */
export const budgetStatusLabel = (budget: Budget): string => (budget.status === BUDGET_CODES.budgetCompleted ? 'Completed' : 'In Progress')

/** The label of the status of an expense (1 Pending, 2 Paid). */
export const expenseStatusLabel = (expense: Expense): string => (idToText(expense.status) === BUDGET_CODES.expensePaid ? 'Paid' : 'Pending')

/** True when the expense is Paid. */
export const isPaid = (expense: Expense): boolean => idToText(expense.status) === BUDGET_CODES.expensePaid

/** The options of the expense status select, in the order shown. */
export const EXPENSE_STATUS_OPTIONS: readonly Option[] = [
  { value: BUDGET_CODES.expensePending, label: 'Pending' },
  { value: BUDGET_CODES.expensePaid, label: 'Paid' },
]

/** A new budget form: nothing typed. */
export const emptyBudget = (): BudgetFormValues => ({ name: '', categoryId: '', notes: '' })

/** Fills the edit form from the API budget. */
export const toFormValues = (budget: BudgetDetail): BudgetFormValues => ({
  name: budget.name,
  categoryId: idToText(budget.categoryId),
  estimatedAmount: budget.estimatedAmount,
  fundAllotted: budget.fundAllotted,
  notes: budget.notes ?? '',
})

/** The body of an add or an update of a budget. */
export const toInput = (values: BudgetFormValues): BudgetInput => ({
  name: values.name.trim(),
  categoryId: toPositiveInt(values.categoryId) ?? 0,
  estimatedAmount: values.estimatedAmount ?? 0,
  fundAllotted: values.fundAllotted ?? 0,
  notes: emptyToUndefined(values.notes) ?? null,
})

/** A new expense form: a pending expense, nothing typed. */
export const emptyExpense = (): ExpenseFormValues => ({ name: '', status: BUDGET_CODES.expensePending, paymentDate: '' })

/** Fills the expense form from the API expense. */
export const toExpenseFormValues = (expense: Expense): ExpenseFormValues => ({
  name: expense.name,
  amount: expense.amount,
  status: idToText(expense.status),
  paymentDate: isoDatePart(expense.paymentDate),
})

/** The body of an add or an update of an expense: a pending expense is sent without a payment date. */
export const toExpenseInput = (values: ExpenseFormValues): ExpenseInput => ({
  name: values.name.trim(),
  amount: values.amount ?? 0,
  status: toPositiveInt(values.status) ?? 0,
  paymentDate: values.status === BUDGET_CODES.expensePaid ? (emptyToUndefined(values.paymentDate) ?? null) : null,
})

/** The ids of the budgets of the selection, for the delete body. */
export const toBudgetIds = (budgets: readonly Budget[]): number[] => budgets.map((budget) => budget.id)
