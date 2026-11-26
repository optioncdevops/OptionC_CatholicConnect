import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the grid (`GetBaseCommunities`); the sort keys the API whitelists are `name`, `areaCovered`, `establishedOn` and `status`. */
export type BaseCommunityQuery = PageQuery

/** One row of the grid (`BaseCommunityListResult`). */
export interface BaseCommunityRow {
  id: number
  name: string
  areaCovered: string
  presidentName: string | null
  establishedOn: string
  isActive: boolean
  familyCount: number
}

/** The base community of the edit form (`BaseCommunityResult`). */
export interface BaseCommunity extends BaseCommunityRow {
  presidentMemberId: number | null
  description: string | null
  memberCount: number
}

/** One family of a community (`BaseCommunityFamilyResult`). */
export interface BaseCommunityFamily {
  id: number
  code: string
  name: string
  headName: string
  memberCount: number
  isActive: boolean
}

/** The query of the families card (`GetBaseCommunityFamilies`); the sort keys are `name` (the default), `code` and `status`; the search is a prefix of the name or the code. */
export interface BaseCommunityFamilyQuery extends PageQuery {
  baseCommunityId: number
}

/** The query of the members card (`GetBaseCommunityMembers`); the sort keys are `name` and `familyName`. */
export interface BaseCommunityMemberQuery extends PageQuery {
  baseCommunityId: number
}

/** One member of a community (`BaseCommunityMemberResult`); gender 0 male, 1 female; marital status 1 Single, 2 Married. */
export interface BaseCommunityMember {
  id: number
  code: string
  name: string
  familyId: number
  familyName: string
  gender: number
  maritalStatus: number | null
}

/** One head of a family of the community, a president choice (`PersonSearchResult`; the detail is the family name). */
export interface BaseCommunityPresident {
  id: number
  name: string
  detail: string | null
}

/** The values of the form: the president holds its id as text (edit only), the date `yyyy-MM-dd`. */
export interface BaseCommunityFormValues {
  name: string
  areaCovered: string
  establishedOn: string
  isActive: boolean
  presidentMemberId: string
  description: string
}

/** The JSON body of `SaveBaseCommunity` (`BaseCommunityDTO`); the parish is the token's and a new community has no president. */
export interface BaseCommunityInput {
  name: string
  areaCovered: string
  establishedOn: string
  isActive: boolean
  description?: string
}

/** The JSON body of `UpdateBaseCommunity` (`BaseCommunityUpdateDTO`). */
export interface BaseCommunityUpdateInput extends BaseCommunityInput {
  id: number
  presidentMemberId?: number
}
