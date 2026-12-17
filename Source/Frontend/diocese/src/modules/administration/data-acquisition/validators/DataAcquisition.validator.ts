import { z } from 'zod'
import type { SupportDataNodeId } from '../types/DataAcquisition.types'
import { USER_ROLE_NODE_ID } from '../utils/dataAcquisitionUtils'

/**
 * The column sizes the API validator allows (`SupportDataLimits`): a role name 50 (`dbo.Role.RoleName`, `RoleNameMaxLength`) and the name of every other editable
 * list 100 (`GeneralListNameMaxLength`: `dbo.NewsCategory`, `dbo.ChurchEventCategory`, `dbo.NewsletterPublication`, `dbo.CircularIssuer`, `dbo.CircularCategory`).
 * The API measures the trimmed name, as the procedure stores it.
 */
export const SUPPORT_DATA_FIELD_LIMITS = Object.freeze({ roleName: 50, generalListName: 100 } as const)

/** The texts of the form rules, the same as the API validator (`SupportDataValidators`, `DioceseMessages` / `ReportSettingMessages`), which stays authoritative. */
export const SUPPORT_DATA_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: (limit: number) => `Name Must Be At Most ${String(limit)} Characters.`,
})

/** The most characters the name of a row of the node may have: 50 for a user role, 100 for a news or an event category, a newsletter publication and a circular issuer or category. */
export const supportDataNameLimit = (nodeId: SupportDataNodeId): number =>
  nodeId === USER_ROLE_NODE_ID ? SUPPORT_DATA_FIELD_LIMITS.roleName : SUPPORT_DATA_FIELD_LIMITS.generalListName

/**
 * Form rules of the add and edit dialog (User Role, News Category, Event Category, Newsletter Publication, Circular Issuer and Circular Category, the editable lists): a
 * preview of the API validator with the same texts. The server stays authoritative: it also refuses a duplicate name, a global role or system category and a row of another diocese.
 */
export const supportDataSchema = (nodeId: SupportDataNodeId) => z.object({
  name: z.string().trim().min(1, SUPPORT_DATA_MESSAGES.nameRequired).max(supportDataNameLimit(nodeId), SUPPORT_DATA_MESSAGES.nameTooLong(supportDataNameLimit(nodeId))),
})
