import { z } from 'zod'
import type { SupportDataNodeId } from '../types/DataAcquisition.types'
import { PROGRAM_NODE_ID, USER_ROLE_NODE_ID } from '../utils/dataAcquisitionUtils'

/** The column sizes the API validator allows (`SupportDataLimits`): a role name 50, any other name 100. */
export const SUPPORT_DATA_FIELD_LIMITS = Object.freeze({ roleName: 50, name: 100 } as const)

/** The texts of the form rules (the same as the API validator, `SupportDataValidators`). */
export const SUPPORT_DATA_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Is Too Long.',
  studyLevelRequired: 'Study Level Is Required For A Program.',
  studyLevelNameRequired: 'Study Level Is Required.',
} as const)

/** The longest name of a node: a role name 50, any other name 100. */
export const supportDataNameLimit = (node: SupportDataNodeId): number => (node === USER_ROLE_NODE_ID ? SUPPORT_DATA_FIELD_LIMITS.roleName : SUPPORT_DATA_FIELD_LIMITS.name)

/** Rules of the quick add of a study level from the + of the Add Program dialog (the API also refuses a duplicate name). */
export const studyLevelQuickAddSchema = z.object({
  name: z.string().trim().min(1, SUPPORT_DATA_MESSAGES.studyLevelNameRequired).max(SUPPORT_DATA_FIELD_LIMITS.name, SUPPORT_DATA_MESSAGES.nameTooLong),
})

/**
 * Form rules of the add and edit dialog: a preview of the API validator that shows the same texts. The server stays authoritative: it also
 * refuses a duplicate name, a global role, a row of another parish and a study level that is not of the parish.
 */
export const supportDataSchema = (node: SupportDataNodeId) =>
  z
    .object({
      name: z.string().trim().min(1, SUPPORT_DATA_MESSAGES.nameRequired).max(supportDataNameLimit(node), SUPPORT_DATA_MESSAGES.nameTooLong),
      studyLevelId: z.string(),
    })
    .superRefine((values, ctx) => {
      if (node === PROGRAM_NODE_ID && values.studyLevelId === '') ctx.addIssue({ code: 'custom', path: ['studyLevelId'], message: SUPPORT_DATA_MESSAGES.studyLevelRequired })
    })
