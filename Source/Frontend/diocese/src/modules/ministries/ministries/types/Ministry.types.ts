/** A ministry body as the list receives it (`MinistrySummaryResult`): the active directors and the number of active members come from the server. */
export interface MinistrySummary {
  id: number
  name: string
  establishedOn: string
  isActive: boolean
  directorNames: string | null
  activeMemberCount: number
}

/** A member of a ministry body as the edit form receives it (`MinistryMemberResult`): `status` is 1 Active, 2 Inactive or 3 Exit; `dateTo` is present exactly when the status is Exit. */
export interface MinistryMember {
  id: number
  userId: number
  personName: string
  personGroup: string
  managementRoleId: number
  managementRoleName: string
  dateFrom: string
  dateTo: string | null
  status: number
}

/** A ministry body with its members (`MinistryResult`). `allowPriestNun` and `allowStaff` are the association settings (the other kinds keep `true`). */
export interface Ministry {
  id: number
  kind: number
  name: string
  establishedOn: string
  isActive: boolean
  vision: string | null
  mission: string | null
  description: string | null
  allowPriestNun: boolean
  allowStaff: boolean
  members: MinistryMember[]
}

/** An office-bearer role the member dialog offers (`MinistryRoleResult`). */
export interface MinistryRoleOption {
  id: number
  name: string
}

/** A person who may be a member (`MinistryPersonResult`): `personGroup` names the kind of account (Pastor, Staff, ...). */
export interface MinistryPersonOption {
  id: number
  name: string
  personGroup: string
}

/** The lists of the member dialog (`MinistryOptionsResult`): all roles, and the people matching the typed search (at most the requested number). */
export interface MinistryOptions {
  roles: MinistryRoleOption[]
  people: MinistryPersonOption[]
}

/** A member in the body of a save (`MinistryMemberDTO`); `id` is present for a member that already exists, `dateTo` only for the Exit status. */
export interface MinistryMemberInput {
  id?: number
  userId: number
  managementRoleId: number
  dateFrom: string
  dateTo: string | null
  status: number
}

/** What the ministry form sends (`MinistryBaseDTO`); `id` only on an update. The member list replaces the stored one: rows with an id are kept, rows without one are added, omitted rows are removed. */
export interface MinistryInput {
  name: string
  establishedOn: string
  isActive: boolean
  vision: string | null
  mission: string | null
  description: string | null
  allowPriestNun: boolean
  allowStaff: boolean
  members: MinistryMemberInput[]
}

/** A member row of the form: every value is text (the selects hold ids as text); `key` identifies the row in the grid, `id` is the stored member id (`''` for a new row). */
export interface MinistryMemberRow {
  key: string
  id: string
  userId: string
  personName: string
  managementRoleId: string
  managementRoleName: string
  dateFrom: string
  dateTo: string
  status: string
}

/** The values of the ministry form: every field is text except the two association settings and the member rows. */
export interface MinistryFormValues {
  name: string
  establishedOn: string
  isActive: string
  vision: string
  mission: string
  description: string
  allowPriestNun: boolean
  allowStaff: boolean
  members: MinistryMemberRow[]
}

/** A process of an association (`AssociationProcessResult`). */
export interface AssociationProcess {
  id: number
  ministryId: number
  title: string
  description: string
  isActive: boolean
  createdAt: string
}

/** What the process dialog sends (`AssociationProcessBaseDTO` without the association id, which the service adds). */
export interface AssociationProcessInput {
  title: string
  description: string
}

/** The values of the process dialog. */
export type AssociationProcessFormValues = AssociationProcessInput

/** The values of the member dialog: the member row without its key and the names the grid shows. */
export type MinistryMemberDialogValues = Omit<MinistryMemberRow, 'key' | 'id' | 'personName' | 'managementRoleName'>

/** One row of the "Ministries" page (`MinistryOverviewResult`): a ministry list row with its kind (1 association, 2 council, 3 commission, 4 community). */
export interface MinistryOverviewRow extends MinistrySummary {
  kind: number
}

/** The query of the "Ministries" page: the page, sort and search, and the kind to show (undefined for every kind). */
export interface MinistryOverviewQuery {
  pageNumber: number
  pageSize: number
  search?: string
  sortBy?: string
  sortDescending?: boolean
  kind?: number
}
