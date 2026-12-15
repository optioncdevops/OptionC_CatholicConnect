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
  /** The street lines, when the household shares its address. */
  streetAddress: string | null
  /** The first names of the children, when the household shares them. */
  childrenNames: string | null
  /** The ministries of the household, when it shares them. */
  ministryNames: string | null
  /** True for the signed-in user's own household. */
  isMine: boolean
  /** The sign-in account a message can go to, or null (messages not allowed, no account, or the user's own household; decided by the API). */
  messageUserId: number | null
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
  /** The sign-in account a message can go to, or null (no active account, or the signed-in user; decided by the API). */
  messageUserId: number | null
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
  /** The signed-in user serves in it (the card shows "You Serve Here" instead of "I'm Interested"). */
  isMine: boolean
  /** The signed-in user has already told its leader of an interest. */
  interestSent: boolean
  /** The sign-in account of the head a Message goes to (the first director who signs in, never the viewer), or null when there is none. */
  leaderUserId: number | null
}

/** The body of `ExpressMinistryInterest`: the ministry or group and the optional note for its leader. */
export interface MinistryInterestInput {
  kind: CommunityDirectoryMinistryKind
  ministryId: number
  note?: string
}

/** The values of the "I'm Interested" dialog. */
export interface MinistryInterestFormValues {
  note: string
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
  /** The sign-in account a message can go to, or null (no active account, or the signed-in user; decided by the API). */
  messageUserId: number | null
}

/** The Parish tab (`GetCommunityDirectoryParish`). */
export interface CommunityDirectoryParish {
  parish: CommunityDirectoryParishInfo | null
  clergy: CommunityDirectoryPerson[]
}

/** One active member of a council. */
export interface CommunityDirectoryCouncilMember {
  id: number
  councilId: number
  name: string | null
  roleName: string | null
  dateFrom: string | null
  dateTo: string | null
  /** The sign-in account a message can go to, or null (no active account, or the signed-in user; decided by the API). */
  messageUserId: number | null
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
  /** The first names of the signed-in user's children in this person's class, or null (matched by the API). */
  childNames: string | null
  /** The sign-in account a message can go to, or null (no active account, or the signed-in user; decided by the API). */
  messageUserId: number | null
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

/** The body of an add of a "Who to contact for..." topic (`SaveDirectoryContact`); the parish and the creator come from the token. */
export interface DirectoryContactInput {
  topic: string
  contactName: string
  phone?: string
  email?: string
  messageUserId?: number
  sortOrder: number
}

/** The body of an update (`UpdateDirectoryContact`): the add body and the row. */
export interface DirectoryContactUpdateInput extends DirectoryContactInput {
  id: number
}

/** One topic as the edit form reads it (`GetDirectoryContactById`). */
export interface DirectoryContact {
  id: number
  topic: string
  contactName: string
  phone: string | null
  email: string | null
  messageUserId: number | null
  sortOrder: number
}

/** One row of the "Who to contact for..." list (`GetDirectoryContacts`): the topic, the name of its message person and whether the viewer may write to them. */
export interface DirectoryContactRow extends DirectoryContact {
  messageUserName: string | null
  canMessage: boolean
}

/** A person a topic may write to (`GetDirectoryContactOptions`): the parish priest, the clergy and the staff with an active sign-in. */
export interface DirectoryContactOption {
  id: number
  name: string
  roleName: string | null
}

/** The values of the topic form: every field as text (the message person id and the display order too). */
export interface DirectoryContactFormValues {
  topic: string
  contactName: string
  phone: string
  email: string
  messageUserId: string
  sortOrder: string
}
