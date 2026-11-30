import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The columns of one of the signed-in user's ministries the cards and the detail share; the kind is the API number (1 association, 2 council, 4 community). */
export interface MyMinistryBase {
  id: number
  kind: number
  name: string
  description: string | null
  isActive: boolean
  /** True when the signed-in user is an active office bearer of it (any role but Member) and may edit it from Groups (P64). */
  canEdit: boolean
}

/** One card of the Groups page (`MyMinistryCardResult`). */
export interface MyMinistryCard extends MyMinistryBase {
  myRoles: string | null
  memberCount: number
  activityCount: number
  meetingCount: number
}

/** One member row of the ministry; the status is 1 Active, 2 Inactive, 3 Exit. */
export interface MyMinistryMember {
  id: number
  name: string | null
  roleName: string
  dateFrom: string
  dateTo: string | null
  status: number
}

/** One of the signed-in user's ministries for the read-only detail (`MyMinistryResult`). */
export interface MyMinistry extends MyMinistryBase {
  establishedOn: string
  vision: string | null
  mission: string | null
  members: MyMinistryMember[]
}

/** The query of the Activities and Minutes Of Meeting grids of the detail; `id` is the ministry. */
export interface MyMinistryQuery extends PageQuery {
  id: number
}

/** One activity of the ministry (`MyMinistryActivityResult`). */
export interface MyMinistryActivity {
  id: number
  title: string
  startsAt: string
  status: number | null
  headedBy: string | null
  sponsoredBy: string | null
  expenses: number | null
}

/** One meeting row of the ministry (`MeetingBaseResult`). */
export interface MyMinistryMeetingRow {
  id: number
  name: string
  venue: string | null
  attendees: number
  startsAt: string
  endsAt: string
}

/** One action item of a meeting. */
export interface MyMinistryActionItem {
  rowNo: number
  item: string
  responsibleName: string | null
  deadline: string
}

/** One attachment of a meeting (the file is read with `GetMyMinistryAttachment`). */
export interface MyMinistryAttachment {
  id: number
  originalFileName: string
  sizeBytes: number
}

/** One meeting of the ministry for the read-only meeting page (`MeetingResult`). */
export interface MyMinistryMeeting extends MyMinistryMeetingRow {
  ministryId: number
  ministryName: string
  agenda: string | null
  proceedings: string | null
  remarks: string | null
  actionItems: MyMinistryActionItem[]
  attachments: MyMinistryAttachment[]
}

/** What the detail and the meeting page received in `location.state`: the ministry and, for the meeting page, the meeting. */
export interface MyMinistryRouteState {
  ministryId: number
  meetingId?: number
}
