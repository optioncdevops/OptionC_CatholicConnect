import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The four lists the SupportData API keeps (`supportDataId`): 1 Diocese Role, 2 Parish Role, 3 Country, 4 State. */
export type SupportDataNodeId = 1 | 2 | 3 | 4

/** The tabs of the page: the four SupportData lists and 5 Acutis Role (the roles of this portal, kept by the Role API; the id is the page's own, never sent). */
export type DataAcquisitionNodeId = SupportDataNodeId | 5

/**
 * One tab of the page: its id, its label (the tab, the title, the "Add" button, the name field) and the placeholder of the name field. `rightsPortalId` is the
 * User Rights portal of a role list (the id as text): a row of that list has a "User Rights" action; a list without it has none.
 */
export interface SupportDataNode {
  id: DataAcquisitionNodeId
  label: string
  namePlaceholder: string
  rightsPortalId?: string
}

/**
 * A row of a list and of the edit form (`SupportData/GetSupportData`, `GetSupportDataById`, or an Acutis role mapped to the same shape). `countryId` and
 * `countryName` are filled for a state only. `isSystem` is a read-only role (it cannot be renamed or deleted); `inUse` means other records refer to the row
 * (it cannot be deleted).
 */
export interface SupportDataRow {
  id: number
  name: string
  countryId: number | null
  countryName: string | null
  isSystem: boolean
  inUse: boolean
}

/** A role of the Acutis portal as the Role API sends it (`Role/GetRoleList`, `Role/GetRoleById`): `userCount` is how many accounts have the role. */
export interface AcutisRoleRow {
  id: number
  name: string
  isSystem: boolean
  userCount: number
}

/** A country of the Country select of the State form and of the State list filter (`SupportData/GetCountryOptions`). */
export interface CountryOption {
  id: number
  name: string
}

/** The query of a SupportData list: the node, the server paging (`sortBy`: `name`, or `country` for the State list) and, for the State list, an optional country. */
export interface SupportDataQuery extends PageQuery {
  supportDataId: SupportDataNodeId
  countryId?: number
}

/** The query of the list of the chosen tab: a SupportData list, or the Acutis roles (`sortBy`: `name`). */
export type DataAcquisitionListQuery = { kind: 'supportData'; query: SupportDataQuery } | { kind: 'acutisRole'; query: PageQuery }

/** The body of an add: the node, the name and, for a state, its country. The API stamps the creator; nothing else is sent. */
export interface SupportDataInput {
  supportDataId: SupportDataNodeId
  name: string
  countryId?: number
}

/** The body of an update: the same fields plus the id of the row. */
export interface SupportDataUpdateInput extends SupportDataInput {
  id: number
}

/** The body of an Acutis role add (`Role/SaveRole`): the name. */
export interface AcutisRoleInput {
  name: string
}

/** The body of an Acutis role rename (`Role/UpdateRole`): the name plus the id of the role. */
export interface AcutisRoleUpdateInput extends AcutisRoleInput {
  id: number
}

/** The values of the add and edit dialog: the name and the country (the id as text, empty when none is chosen). */
export interface SupportDataFormValues {
  name: string
  countryId: string
}

/** What the "User Rights" action hands to the User Rights page in `location.state`: the portal and the role, both as the selects hold them (text). */
export interface UserRightsTransfer {
  portalId: string
  roleId: string
}
