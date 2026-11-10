import { z } from 'zod'
import type { SupportDataNodeId } from '../types/DataAcquisition.types'
import { COUNTRY_NODE_ID, STATE_NODE_ID } from '../utils/dataAcquisitionUtils'

/** The column sizes the API validator allows (`SupportDataLimits`): a role name 50, a country or state name 60. */
export const SUPPORT_DATA_FIELD_LIMITS = Object.freeze({ roleName: 50, placeName: 60 } as const)

/** The texts of the form rules (the same as the API validator, `SupportDataValidators`). */
export const SUPPORT_DATA_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Is Too Long.',
  countryRequired: 'Country Is Required For A State.',
} as const)

/** The longest name of a node: a country or a state name 60, a role name 50. */
export const supportDataNameLimit = (node: SupportDataNodeId): number =>
  node === COUNTRY_NODE_ID || node === STATE_NODE_ID ? SUPPORT_DATA_FIELD_LIMITS.placeName : SUPPORT_DATA_FIELD_LIMITS.roleName

/**
 * Form rules of the add and edit dialog: a preview of the API validator that shows the same texts. The server stays authoritative: it also
 * refuses a duplicate name, a system role, a role of another type and an unknown country.
 */
export const supportDataSchema = (node: SupportDataNodeId) =>
  z
    .object({
      name: z.string().trim().min(1, SUPPORT_DATA_MESSAGES.nameRequired).max(supportDataNameLimit(node), SUPPORT_DATA_MESSAGES.nameTooLong),
      countryId: z.string(),
    })
    .superRefine((values, ctx) => {
      if (node === STATE_NODE_ID && values.countryId === '') ctx.addIssue({ code: 'custom', path: ['countryId'], message: SUPPORT_DATA_MESSAGES.countryRequired })
    })
