import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes and ranges of Event.Budget and Event.Expense (`BudgetLimits` of the Event API); the API validator is authoritative. */
export const BUDGET_FIELD_LIMITS = Object.freeze({
  name: 100,
  notes: 500,
  expenseName: 150,
  amountMin: 0,
  amountMax: 99999999.99,
  expenseAmountMin: 0.01,
  amountStep: 0.01,
  deleteIdsMax: 100,
} as const)

/** The expense attachment rules of `ExpenseAttachmentDTOValidator`: PDF, PNG or JPEG, at most 2 MB, a file name of at most 100 characters. */
export const BUDGET_FILE_LIMITS = Object.freeze({
  maxSizeMb: 2,
  extensions: ['pdf', 'png', 'jpg', 'jpeg'],
  nameMaxLength: 100,
} as const)

/** The fixed lists of the API as the forms hold them (text): the expense status (1 Pending, 2 Paid). */
export const BUDGET_CODES = Object.freeze({
  expensePending: '1',
  expensePaid: '2',
  budgetInProgress: 1,
  budgetCompleted: 2,
} as const)

/** The texts of the form rules: the same as the API validators (`BudgetDTOValidator`, `ExpenseDTOValidator`, `ExpenseAttachmentDTOValidator`). */
export const BUDGET_MESSAGES = Object.freeze({
  nameRequired: 'Budget name is required and must be at most 100 characters.',
  categoryRequired: 'Category is required.',
  estimatedRequired: 'Estimated cost is required.',
  estimatedInvalid: 'Estimated Cost Must Be Between 0 And 99,999,999.99.',
  allottedRequired: 'Fund allotted is required.',
  allottedInvalid: 'Fund Allotted Must Be Between 0 And 99,999,999.99.',
  allottedOverEstimate: 'Fund allotted cannot be more than the estimated cost.',
  notesTooLong: 'Notes must be at most 500 characters.',
  expenseNameRequired: 'Payment for is required and must be at most 150 characters.',
  expenseAmountRequired: 'Amount is required.',
  expenseAmountInvalid: 'Amount Must Be Between 0.01 And 99,999,999.99.',
  expenseOverBalance: 'Amount is more than the balance available of the budget.',
  expenseStatusInvalid: 'Payment status must be pending or paid.',
  paymentDateRequired: 'Payment date is required.',
  paymentDateInvalid: 'Payment date is required for a paid expense and cannot be in the future.',
  attachmentType: 'The attachment must be a PDF, PNG or JPEG file.',
  attachmentTooLarge: 'The attachment must be at most 2 MB.',
  attachmentNameTooLong: 'The file name must be at most 100 characters.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/
const CENTS_PER_UNIT = 100
const CENTS_TOLERANCE = 1e-6

/** True when `value` has at most two decimals. */
const hasCentsOnly = (value: number): boolean => Math.abs(value * CENTS_PER_UNIT - Math.round(value * CENTS_PER_UNIT)) < CENTS_TOLERANCE

/** True when `value` is an amount in `min` to 99,999,999.99 with at most two decimals; `undefined` (empty) is not. */
const isAmount = (value: number | undefined, min: number): boolean =>
  value !== undefined && Number.isFinite(value) && value >= min && value <= BUDGET_FIELD_LIMITS.amountMax && hasCentsOnly(value)

/** Form rules of the budget form, a preview of the API validator with the same texts; the API also checks the category and the fund against the expenses. */
export const budgetSchema = z.object({
  name: z.string().trim().min(1, BUDGET_MESSAGES.nameRequired).max(BUDGET_FIELD_LIMITS.name, BUDGET_MESSAGES.nameRequired),
  categoryId: z.string().min(1, BUDGET_MESSAGES.categoryRequired),
  estimatedAmount: z.number().optional().superRefine((value, ctx) => {
    if (value === undefined) ctx.addIssue({ code: 'custom', message: BUDGET_MESSAGES.estimatedRequired })
    else if (!isAmount(value, BUDGET_FIELD_LIMITS.amountMin)) ctx.addIssue({ code: 'custom', message: BUDGET_MESSAGES.estimatedInvalid })
  }),
  fundAllotted: z.number().optional().superRefine((value, ctx) => {
    if (value === undefined) ctx.addIssue({ code: 'custom', message: BUDGET_MESSAGES.allottedRequired })
    else if (!isAmount(value, BUDGET_FIELD_LIMITS.amountMin)) ctx.addIssue({ code: 'custom', message: BUDGET_MESSAGES.allottedInvalid })
  }),
  notes: z.string().max(BUDGET_FIELD_LIMITS.notes, BUDGET_MESSAGES.notesTooLong),
}).superRefine((v, ctx) => {
  if (isAmount(v.estimatedAmount, BUDGET_FIELD_LIMITS.amountMin) && isAmount(v.fundAllotted, BUDGET_FIELD_LIMITS.amountMin) && (v.fundAllotted ?? 0) > (v.estimatedAmount ?? 0)) {
    ctx.addIssue({ code: 'custom', path: ['fundAllotted'], message: BUDGET_MESSAGES.allottedOverEstimate })
  }
})

/** Form rules of the expense form: Paid needs a payment date that is not in the future, Pending has none (the API checks the date in the event's time zone and the balance). */
export const expenseSchema = z
  .object({
    name: z.string().trim().min(1, BUDGET_MESSAGES.expenseNameRequired).max(BUDGET_FIELD_LIMITS.expenseName, BUDGET_MESSAGES.expenseNameRequired),
    amount: z.number().optional().superRefine((value, ctx) => {
      if (value === undefined) ctx.addIssue({ code: 'custom', message: BUDGET_MESSAGES.expenseAmountRequired })
      else if (!isAmount(value, BUDGET_FIELD_LIMITS.expenseAmountMin)) ctx.addIssue({ code: 'custom', message: BUDGET_MESSAGES.expenseAmountInvalid })
    }),
    status: z.string().refine((value) => value === BUDGET_CODES.expensePending || value === BUDGET_CODES.expensePaid, BUDGET_MESSAGES.expenseStatusInvalid),
    paymentDate: z.string(),
  })
  .superRefine((v, ctx) => {
    if (v.status !== BUDGET_CODES.expensePaid) return
    if (v.paymentDate === '') ctx.addIssue({ code: 'custom', path: ['paymentDate'], message: BUDGET_MESSAGES.paymentDateRequired })
    else if (!DATE_PATTERN.test(v.paymentDate) || isFutureIsoDate(v.paymentDate)) ctx.addIssue({ code: 'custom', path: ['paymentDate'], message: BUDGET_MESSAGES.paymentDateInvalid })
  })

const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem of an expense attachment (type, size, name length), or `undefined` when it is acceptable; the API checks the first bytes too. */
export const validateExpenseAttachment = (file: File): string | undefined => {
  if (!BUDGET_FILE_LIMITS.extensions.some((extension) => extension === extensionOf(file.name))) return BUDGET_MESSAGES.attachmentType
  if (file.size > megabytesToBytes(BUDGET_FILE_LIMITS.maxSizeMb)) return BUDGET_MESSAGES.attachmentTooLarge
  if (file.name.length > BUDGET_FILE_LIMITS.nameMaxLength) return BUDGET_MESSAGES.attachmentNameTooLong
  return undefined
}

/** True while something is left of the fund allotted (the balance is the fund allotted minus the expenses); with nothing left no expense can be added. */
export const hasBalance = (balanceAmount: number): boolean => Math.round(balanceAmount * 100) > 0

/** What a saved expense may be at most: the balance of the budget plus the amount the expense already uses (a new expense uses none). */
export const availableBalance = (balanceAmount: number, ownAmount: number | undefined): number => balanceAmount + (ownAmount ?? 0)

/** True when the amount is more than the balance available, compared in cents (the API refuses it too and is authoritative). */
export const isOverBalance = (amount: number, available: number): boolean => Math.round(amount * 100) > Math.round(available * 100)
