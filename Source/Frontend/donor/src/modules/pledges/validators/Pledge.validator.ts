import { z } from 'zod'
import type { PledgeConfirmLineFormValues } from '../types/Pledge.types'

/**
 * The limits of Confirm Donation: the API's `PledgeConfirmValidator` (phase 2 slice C API contract: 1 to 50 lines, a received quantity of 1 to
 * 9,999, an estimate of 0.00 to 99,999,999.99 with two decimals). The API validator is authoritative.
 */
export const PLEDGE_FIELD_LIMITS = Object.freeze({
  quantityMin: 1,
  quantityMax: 9_999,
  estimateMin: 0,
  estimateMax: 99_999_999.99,
  linesMax: 50,
} as const)

/** The values of the Donor Type filter (as text). */
export const DONOR_TYPE_IDS = Object.freeze({ individual: '1', group: '2' } as const)

/** The texts of Confirm Donation: the API's own texts, Title Case sentences that name the field. */
export const PLEDGE_MESSAGES = Object.freeze({
  linesRequired: 'Received Quantity Can Not Be Empty.',
  linesTooMany: `At Most ${String(PLEDGE_FIELD_LIMITS.linesMax)} Pledges Can Be Confirmed At Once.`,
  quantityRange: 'Quantity Must Be Between 1 And 9,999.',
  estimateRange: 'Estimate Must Be Between 0.00 And 99,999,999.99.',
  amountDecimals: 'Amount Can Have At Most Two Decimals.',
  receivedByRequired: 'Received By Is Required.',
} as const)

/** True when a pledge row was given a received quantity (only those rows are sent). */
export const isReceivedLine = (line: Pick<PledgeConfirmLineFormValues, 'quantity'>): boolean => line.quantity !== undefined

/** True when the amount has at most two decimals. */
const hasTwoDecimalsAtMost = (value: number): boolean => Math.abs(value * 100 - Math.round(value * 100)) < 1e-6

const lineSchema = z.object({
  commitmentId: z.number(),
  itemName: z.string(),
  requiredQuantity: z.number(),
  committedQuantity: z.number(),
  committedOn: z.string().nullable(),
  quantity: z.number().or(z.undefined()),
  estimatedAmount: z.number().or(z.undefined()),
  receivedBy: z.string(),
})

/**
 * The schema of Confirm Donation, a preview of the API validator with the same texts: at least one row given a received quantity (at most
 * 50); each such row a whole quantity of 1 to 9,999, an estimate of 0.00 to 99,999,999.99 (empty = 0) with two decimals and a receiver.
 */
export const pledgeConfirmSchema = z
  .object({ lines: z.array(lineSchema) })
  .superRefine((values, ctx) => {
    const issue = (path: (string | number)[], message: string) => { ctx.addIssue({ code: 'custom', path, message }) }

    const given = values.lines.filter(isReceivedLine)
    if (given.length === 0) issue(['lines'], PLEDGE_MESSAGES.linesRequired)
    if (given.length > PLEDGE_FIELD_LIMITS.linesMax) issue(['lines'], PLEDGE_MESSAGES.linesTooMany)
    values.lines.forEach((line, index) => {
      if (!isReceivedLine(line)) return
      const quantity = line.quantity ?? 0
      if (!Number.isInteger(quantity) || quantity < PLEDGE_FIELD_LIMITS.quantityMin || quantity > PLEDGE_FIELD_LIMITS.quantityMax) {
        issue(['lines', index, 'quantity'], PLEDGE_MESSAGES.quantityRange)
      }
      const estimate = line.estimatedAmount ?? 0
      if (estimate < PLEDGE_FIELD_LIMITS.estimateMin || estimate > PLEDGE_FIELD_LIMITS.estimateMax) issue(['lines', index, 'estimatedAmount'], PLEDGE_MESSAGES.estimateRange)
      else if (!hasTwoDecimalsAtMost(estimate)) issue(['lines', index, 'estimatedAmount'], PLEDGE_MESSAGES.amountDecimals)
      if (line.receivedBy === '') issue(['lines', index, 'receivedBy'], PLEDGE_MESSAGES.receivedByRequired)
    })
  })
