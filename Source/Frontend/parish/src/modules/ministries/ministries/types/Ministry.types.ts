import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The kinds of ministry the module serves; each has its own controller, menu feature and routes (`MINISTRY_KINDS`). */
export type MinistryKind = 'council' | 'association' | 'community'

/** The query of the grid (`GetMinistries`); the sort keys the API whitelists are `name`, `establishedOn` and `status`. */
export type MinistryQuery = PageQuery

/** One row of the grid (`MinistryListResult`). */
export interface MinistryRow {
  id: number
  kind: number
  name: string
  establishedOn: string
  isActive: boolean
  activeMemberCount: number
  directorNames: string | null
}

/** The ministry of the edit form (`MinistryResult`). */
export interface Ministry {
  id: number
  kind: number
  name: string
  establishedOn: string
  isActive: boolean
  activeMemberCount: number
  vision: string | null
  mission: string | null
  description: string | null
}

/** An id and a name of a lookup list. */
export interface MinistryLookup {
  id: number
  name: string
}

/** The lists of the member dialog (`GetMinistryOptions`). */
export interface MinistryOptions {
  managementRoles: MinistryLookup[]
  personTypes: MinistryLookup[]
}

/** The values of the ministry form: the date `yyyy-MM-dd`. */
export interface MinistryFormValues {
  name: string
  establishedOn: string
  isActive: boolean
  vision: string
  mission: string
  description: string
}

/** The JSON body of `SaveMinistry` (`MinistryDTO`); the kind is the controller's, the parish the token's. */
export interface MinistryInput {
  name: string
  establishedOn: string
  isActive: boolean
  vision?: string
  mission?: string
  description?: string
}

/** The JSON body of `UpdateMinistry` (`MinistryUpdateDTO`). */
export interface MinistryUpdateInput extends MinistryInput {
  id: number
}

/**
 * The query of the members card (`GetMinistryMembers`, or `GetMyMinistryMembers` from Groups); the sort keys are `name`, `role`, `type`, `dateFrom` and
 * `status` (the default is the active first, by role order and name); the search is a prefix of the person's last or first name.
 */
export interface MinistryMemberQuery extends PageQuery {
  ministryId: number
}

/** One member of a ministry (`MinistryMemberResult`); the status is 1 Active, 2 Inactive, 3 Exit. */
export interface MinistryMember {
  id: number
  ministryId: number
  personType: number
  personTypeName: string
  personId: number
  personName: string
  managementRoleId: number
  managementRoleName: string
  dateFrom: string
  dateTo: string | null
  status: number
}

/** The values of the member dialog: the selects and the status hold ids as text. */
export interface MinistryMemberFormValues {
  personType: string
  personId: string
  managementRoleId: string
  dateFrom: string
  dateTo: string
  status: string
}

/** The JSON body of `SaveMinistryMember` (`MinistryMemberDTO`). */
export interface MinistryMemberInput {
  ministryId: number
  personType: number
  personId: number
  managementRoleId: number
  dateFrom: string
  dateTo?: string
  status: number
}

/** The JSON body of `UpdateMinistryMember` (`MinistryMemberUpdateDTO`); the ministry of the row never changes. */
export interface MinistryMemberUpdateInput extends Omit<MinistryMemberInput, 'ministryId'> {
  id: number
}

/** The query of the person picker (`SearchMinistryPeople`). */
export interface MinistryPersonQuery extends PageQuery {
  personType: number
  /** The ministry, sent only by an office bearer's search from Groups (`MyMinistry/SearchMyMinistryPeople`, P64). */
  ministryId?: number
}

/** One person of the picker (`PersonSearchResult`). */
export interface MinistryPersonOption {
  id: number
  name: string
  detail: string | null
}

/** The tabs of one council, association or community (owner request 2026-12-22): Details (the edit form with the members), Meetings and Activities. */
export type MinistryTabKey = 'details' | 'meetings' | 'activities'

/** Where a tab opens: its route and the `location.state` that names the ministry (rule F-22). */
export interface MinistryTabTarget {
  path: string
  state: { id: number } | { kind: MinistryKind; ministryId: number } | { kind: MinistryKind; parentId: number }
}
