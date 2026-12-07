import { z } from 'zod'
import type { PledgeLineFormValues } from '../types/Commitment.types'

/**
 * The limits of the pledge form: the API's `SavePledgesValidator` (phase 2 slice C API contract: 1 to 50 lines, a quantity of 0 to 9,999,
 * 0 removing the open pledge). The API validator is authoritative.
 */
export const COMMITMENT_FIELD_LIMITS = Object.freeze({
  quantityMin: 0,
  quantityMax: 9_999,
  linesMax: 50,
} as const)

/** The values of the Committed As radio (as text). */
export const DONOR_TYPE_IDS = Object.freeze({ individual: '1', group: '2' } as const)

/** The texts of the pledge form and the list: the API's own texts, Title Case sentences that name the field. */
export const COMMITMENT_MESSAGES = Object.freeze({
  donorTypeInvalid: 'Select A Valid Donor Type.',
  groupRequired: 'Group Is Required.',
  linesRequired: 'At Least One Item Is Required.',
  linesTooMany: `At Most ${String(COMMITMENT_FIELD_LIMITS.linesMax)} Items Can Be Pledged At Once.`,
  quantityRange: 'Quantity Must Be Between 0 And 9,999.',
  committedDateRequired: 'Committed Date Is Required.',
  committedDateBeforeToday: 'Committed Date Cannot Be Before Today.',
  /** The legacy text shown in place of the Group select when the caller joined no group. */
  noGroups: 'You Do Not Have Any Groups.',
  /** The legacy question before a pledge is deleted. */
  deleteQuestion: 'Are you sure to delete this Commitment? This cannot be undone.',
} as const)

/** True when a line was given a quantity above 0 (its date is then required; 0 or empty removes the open pledge). */
export const isPledgedLine = (line: Pick<PledgeLineFormValues, 'quantity'>): boolean => line.quantity !== undefined && line.quantity > 0

/** True when the quantity is empty or a whole number from 0 to 9,999. */
const isValidQuantity = (value: number | undefined): boolean =>
  value === undefined || (Number.isInteger(value) && value >= COMMITMENT_FIELD_LIMITS.quantityMin && value <= COMMITMENT_FIELD_LIMITS.quantityMax)

const lineSchema = z.object({
  itemId: z.number(),
  itemName: z.string(),
  requiredQuantity: z.number(),
  raisedQuantity: z.number(),
  donatedQuantity: z.number(),
  quantity: z.number().or(z.undefined()),
  committedOn: z.string(),
})

/**
 * The schema of the pledge form, a preview of the API validator with the same texts: the donor type (Group needs a group), 1 to 50 items,
 * each quantity 0 to 9,999 and, for a quantity above 0, a committed date not before `today` (`yyyy-MM-dd`).
 */
export const pledgeSchema = (today: string) =>
  z
    .object({
      donorTypeId: z.string(),
      groupId: z.string(),
      lines: z.array(lineSchema),
    })
    .superRefine((values, ctx) => {
      const issue = (path: (string | number)[], message: string) => { ctx.addIssue({ code: 'custom', path, message }) }

      if (values.donorTypeId === DONOR_TYPE_IDS.group) {
        if (values.groupId === '') issue(['groupId'], COMMITMENT_MESSAGES.groupRequired)
      } else if (values.donorTypeId !== DONOR_TYPE_IDS.individual) {
        issue(['donorTypeId'], COMMITMENT_MESSAGES.donorTypeInvalid)
      }

      if (values.lines.length === 0) issue(['lines'], COMMITMENT_MESSAGES.linesRequired)
      if (values.lines.length > COMMITMENT_FIELD_LIMITS.linesMax) issue(['lines'], COMMITMENT_MESSAGES.linesTooMany)
      values.lines.forEach((line, index) => {
        if (!isValidQuantity(line.quantity)) {
          issue(['lines', index, 'quantity'], COMMITMENT_MESSAGES.quantityRange)
          return
        }
        if (!isPledgedLine(line)) return
        if (line.committedOn === '') issue(['lines', index, 'committedOn'], COMMITMENT_MESSAGES.committedDateRequired)
        else if (line.committedOn < today) issue(['lines', index, 'committedOn'], COMMITMENT_MESSAGES.committedDateBeforeToday)
      })
    })
