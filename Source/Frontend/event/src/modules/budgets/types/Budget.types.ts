import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One budget as the list shows it (`BudgetResult`); the totals, the balance and the status are computed by the API. */
export interface Budget {
  id: number
  name: string
  categoryId: number
  categoryName: string
  estimatedAmount: number
  fundAllotted: number
  /** The total of every expense (pending and paid). */
  expenseTotal: number
  /** The total of the paid expenses. */
  paidTotal: number
  /** The fund allotted minus every expense. */
  balanceAmount: number
  expenseCount: number
  /** 1 In Progress, 2 Completed (the paid expenses reach the estimated cost). */
  status: number
}

/** A budget with its notes, the answer of the edit form (`BudgetDetailResult`). */
export interface BudgetDetail extends Budget {
  notes: string | null
}

/** The event header every Budgets answer carries. */
export interface BudgetHeader {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the Budget module is switched off in the Event Settings of the event: every write is refused (409). */
  isModuleEnabled: boolean
  /** The currency of the event (ISO 4217). */
  currencyCode: string
}

/** One page of the budgets of an event with the header and the four totals of the summary cards (`Budget/GetBudgets`). */
export interface BudgetPage extends PagedResult<Budget>, BudgetHeader {
  totalEstimated: number
  totalAllotted: number
  /** The funds raised: the donations received plus the cash sponsorships (the same figure as the Donations page; a pledge is not part of it). */
  fundRaised: number
  /** The fund raising target of the event; `null` when it is not a fund raising event. */
  targetAmount: number | null
  totalExpenses: number
  totalPaid: number
  totalPages: number
}

/** A budget category of the parish (support data node 9, a cost type such as Venue) for the Category select. */
export interface BudgetLookup {
  id: number
  name: string
}

/** The budget form (`Budget/GetBudgetById`): the header, the budget (`null` for the blank form) and the categories. */
export interface BudgetForm extends BudgetHeader {
  budget: BudgetDetail | null
  categories: BudgetLookup[]
}

/** The query of the budget list: the event and the page, sort (`name`, `estimated`, `allotted`, `balance`) and search (start of the name). */
export interface BudgetQuery extends PageQuery {
  eventId: number
}

/** The body of `Budget/SaveBudget` and `Budget/UpdateBudget`; the event and the budget ids travel in the query string. */
export interface BudgetInput {
  name: string
  categoryId: number
  estimatedAmount: number
  fundAllotted: number
  notes: string | null
}

/** The values of the budget form: the category is the text of the select, the amounts are `undefined` while empty. */
export interface BudgetFormValues {
  name: string
  categoryId: string
  estimatedAmount?: number
  fundAllotted?: number
  notes: string
}

/** One expense of a budget (`ExpenseResult`). */
export interface Expense {
  id: number
  budgetId: number
  name: string
  amount: number
  /** 1 Pending, 2 Paid. */
  status: number
  paymentDate: string | null
  hasAttachment: boolean
  attachmentName: string | null
  createdAt: string
}

/** The query of the expense table of a budget (sort `date`, `name`, `amount`). */
export interface ExpenseQuery extends PageQuery {
  eventId: number
  budgetId: number
}

/** The body of `Budget/SaveExpense` and `Budget/UpdateExpense`; a pending expense has no payment date. */
export interface ExpenseInput {
  name: string
  amount: number
  status: number
  paymentDate: string | null
}

/** The values of the expense form: the status is the text of the select, an empty date is `''`. */
export interface ExpenseFormValues {
  name: string
  amount?: number
  status: string
  paymentDate: string
}

/** The body of `Budget/DeleteBudgets`. */
export interface BudgetIdsInput {
  ids: number[]
}

/** The edit identity in the router state of `/add-budget` (the event only) and `/edit-budget` (the event and the budget). */
export interface BudgetFormState {
  eventId: number
  id?: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface BudgetEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface BudgetEventPickQuery extends PageQuery {
  tab: 0
}
