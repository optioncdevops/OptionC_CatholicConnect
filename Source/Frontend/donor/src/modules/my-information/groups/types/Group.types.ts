/** A row of `Group/GetCreated` and `Group/GetReferred`: a group of the signed-in donor with his own status in it. */
export interface GroupSummary {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
  purpose: string
  createdDate: string | null
  activeMemberCount: number
  /** Who invited the donor, "Last, First" (Referred Groups); empty for Created Groups. */
  invitedBy: string
  /** 1 Invited, 2 Joined. */
  myStatusId: number
  myMemberId: number
  isGroupAdmin: boolean
  isSubscribed: boolean
  isRead: boolean
  isCreator: boolean
}

/** A member of a group (`Group/GetById`); `relationType` 101 Mother, 102 Father or null; `statusId` 1 Invited, 2 Joined, 3 Rejected, 4 Exited. */
export interface GroupMember {
  memberId: number
  donorId: number
  name: string
  email: string
  phoneNumber: string
  isGroupAdmin: boolean
  isCreator: boolean
  relationType: number | null
  relationTypeName: string
  statusId: number
  statusName: string
  joinedOn: string | null
  exitDate: string | null
}

/** A group with its members (`Group/GetById`), for a donor invited to or joined the group. */
export interface GroupDetail {
  groupId: number
  groupName: string
  purpose: string
  isFamilyGroup: boolean
  createdDate: string | null
  isCreator: boolean
  isGroupAdmin: boolean
  myStatusId: number
  myMemberId: number
  members: GroupMember[]
}

/** A pending invitation of an e-mail that has no account yet (`Group/GetPendingInvitations`). */
export interface GroupInvitation {
  invitationId: number
  email: string
  invitedBy: string
  invitedOn: string | null
}

/** The answer of `Group/Invite`: accounts invited, e-mails kept as pending invitations, e-mails already invited or joined. */
export interface GroupInviteResult {
  invited: number
  pending: number
  alreadyMembers: string[]
}

/** The answer of `Group/Create`. */
export interface GroupCreated {
  outcome: number
  groupId: number
}

/** The body of `Group/Create` (the creator and the organisation come from the token). */
export interface GroupCreateInput {
  groupName: string
  purpose: string
  isFamilyGroup: boolean
}

/** The body of `Group/Update` (the type does not change). */
export interface GroupUpdateInput {
  groupId: number
  groupName: string
  purpose: string
}

/** The body of `Group/Invite`. */
export interface GroupInviteInput {
  groupId: number
  emails: string[]
}

/** One changed member row of the members table. */
export interface GroupMemberUpdate {
  memberId: number
  isGroupAdmin: boolean
  relationType: number | null
}

/** The body of `Group/UpdateMembers`. */
export interface GroupMembersInput {
  groupId: number
  members: GroupMemberUpdate[]
}

/** The body of `Group/Respond`. */
export interface GroupRespondInput {
  groupId: number
  accept: boolean
}

/** An entry of `Lookup/GetRelationTypes`. */
export interface RelationType {
  id: number
  name: string
  code: string
}

/** What the edit route receives in `location.state` (rule F-22). */
export interface GroupRouteState {
  id: number
}

/** The values of the group form: the type as the radio value (`family` or `friends`). */
export interface GroupFormValues {
  groupType: string
  groupName: string
  purpose: string
}

/** The values of the invite form: the e-mails typed. */
export interface GroupInviteFormValues {
  emails: string[]
}

/** One event shared in one of the caller's joined groups (`EventShare/GetGroupSharedEvents`, the Shared Events tab). */
export interface GroupSharedEvent {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
  eventId: number
  eventName: string
  description: string
  sharedByName: string
  sharedOn: string | null
  shareDescription: string | null
}
