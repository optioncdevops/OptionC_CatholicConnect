/** The columns every group has (`MinistryGroupBaseResult`): `kind` is 1 Association, 2 Council, 3 Commission or 4 Community; `canEdit` is true for an active Director, President or Vice President of an active body. */
export interface MinistryGroupBase {
  id: number
  kind: number
  name: string
  establishedOn: string
  isActive: boolean
  description: string | null
  canEdit: boolean
}

/** A group as the list receives it (`MinistryGroupSummaryResult`): the counts come from the server. */
export interface MinistryGroupSummary extends MinistryGroupBase {
  activeMemberCount: number
  activityCount: number
}

/** One group with its vision and mission (`MinistryGroupResult`). */
export interface MinistryGroup extends MinistryGroupBase {
  vision: string | null
  mission: string | null
}

/** A member of a group (`MinistryGroupMemberResult`): `status` is 1 Active, 2 Inactive or 3 Exit; `dateTo` is present for an exit. */
export interface MinistryGroupMember {
  id: number
  userId: number
  personName: string
  managementRoleName: string
  dateFrom: string
  dateTo: string | null
  status: number
}

/** An activity of a group (`ActivitySummaryResult`): the organizer names are one text from the server. */
export interface MinistryGroupActivity {
  id: number
  title: string
  startsAt: string
  status: number
  sponsoredBy: string | null
  expenses: number
  organizerNames: string | null
}

/** A meeting of a group (`MinistryGroupMeetingResult`). */
export interface MinistryGroupMeeting {
  id: number
  name: string
  startsAt: string
  endsAt: string
}
