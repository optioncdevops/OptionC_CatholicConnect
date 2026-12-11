import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The ministry kinds the directory lists (`Parish.vw_Ministry.Kind`): 1 association, 2 council, 4 community. */
export type CommunityDirectoryMinistryKind = 1 | 2 | 4

/** The tabs of the Community Directory, in the order of the design. */
export type CommunityDirectoryTab = 'parish' | 'members' | 'ministries' | 'staff' | 'council' | 'school' | 'groups'

/** The counts of the directory of the signed-in user's parish (`CommunityDirectory/GetCommunityDirectorySummary`). */
export interface CommunityDirectorySummary {
  familyCount: number
  memberCount: number
  staffCount: number
  associationCount: number
  councilCount: number
  communityCount: number
}

/** One family of the directory (`GetCommunityDirectoryFamilies`). */
export interface CommunityDirectoryFamily {
  id: number
  code: string | null
  name: string
  headName: string | null
  memberCount: number
  homePhone: string | null
  email: string | null
  city: string | null
  stateName: string | null
  isActive: boolean
}

/** One staff member of the directory (`GetCommunityDirectoryStaff`): staff who are not archived. */
export interface CommunityDirectoryStaff {
  userId: number
  code: string | null
  name: string
  fullName: string
  roleName: string | null
  email: string | null
  isActive: boolean
}

/** One association, council or community of the directory (`GetCommunityDirectoryMinistries`). */
export interface CommunityDirectoryMinistry {
  id: number
  kind: CommunityDirectoryMinistryKind
  name: string
  description: string | null
  establishedOn: string | null
  isActive: boolean
  leaderNames: string | null
  memberCount: number
}

/** The parish card of the Parish tab. */
export interface CommunityDirectoryParishInfo {
  id: number
  name: string
  patron: string | null
  dioceseName: string
  vicariateName: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateName: string | null
  zipCode: string | null
  landline: string | null
  mobile: string | null
  email: string | null
  website: string | null
}

/** A priest of the parish (name and role). */
export interface CommunityDirectoryPerson {
  id: number
  name: string
  roleName: string | null
}

/** One recurring Mass time. */
export interface CommunityDirectoryMassTime {
  id: number
  typeName: string
  days: string | null
  startsAt: string
  placeName: string
  languageName: string
  note: string | null
}

/** The Parish tab (`GetCommunityDirectoryParish`). */
export interface CommunityDirectoryParish {
  parish: CommunityDirectoryParishInfo | null
  clergy: CommunityDirectoryPerson[]
  massTimes: CommunityDirectoryMassTime[]
}

/** One active member of a council. */
export interface CommunityDirectoryCouncilMember {
  id: number
  councilId: number
  name: string | null
  roleName: string | null
  dateFrom: string | null
  dateTo: string | null
}

/** One active council with its members (`GetCommunityDirectoryCouncils`). */
export interface CommunityDirectoryCouncil {
  id: number
  name: string
  description: string | null
  establishedOn: string | null
  members: CommunityDirectoryCouncilMember[]
}

/** One council meeting (`GetCommunityDirectoryMeetings`). */
export interface CommunityDirectoryMeeting {
  id: number
  councilName: string
  name: string
  venue: string | null
  startsAt: string
  isUpcoming: boolean
}

/** One active staff member of a school. */
export interface CommunityDirectorySchoolStaff {
  id: number
  institutionId: number
  name: string
  roleName: string | null
  /** The class or subject ("Grade 2"), or null. */
  roleNote: string | null
  /** President, Vice President or Dean (decided by the API). */
  isLeader: boolean
  email: string | null
  phone: string | null
}

/** One school of the parish with its staff (`GetCommunityDirectorySchools`). */
export interface CommunityDirectorySchool {
  id: number
  name: string
  typeName: string
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateName: string | null
  zipCode: string | null
  phone: string | null
  email: string | null
  website: string | null
  staff: CommunityDirectorySchoolStaff[]
}

/** The kind of a search hit. */
export type CommunityDirectoryResultType = 'family' | 'staff' | 'association' | 'council' | 'community'

/** One hit of the search across the directory (`SearchCommunityDirectory`). */
export interface CommunityDirectorySearchHit {
  resultType: CommunityDirectoryResultType
  id: number
  name: string
  detail: string | null
}

/** The query of the staff list and of the search: paging and search (the parish is the token's and never sent). */
export type CommunityDirectoryQuery = PageQuery

/** The query of the families list: paging, search and an optional first letter. */
export interface CommunityDirectoryFamilyQuery extends PageQuery {
  letter?: string
}

/** The query of the ministry list: paging, search and the kind. */
export interface CommunityDirectoryMinistryQuery extends PageQuery {
  kind: CommunityDirectoryMinistryKind
}
