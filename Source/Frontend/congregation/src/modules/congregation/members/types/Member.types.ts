import type { ReactNode } from 'react'
import type { PageQuery } from '@app/api/unwrapEnvelope'

/*
 * The member screens of the Congregation portal (README 10.2: `Member`, `Formation`, `Assignment`, `Absence`). Where the contract is silent
 * the shapes are the Diocese results (`CongregationMemberListResult`, `CongregationFormationListResult`, `CongregationAssignmentListResult`, `CongregationAbsenceListResult`)
 * plus the diocese of the presence, because a portal list spans every diocese of the scope.
 */

/** An id and a name of a lookup (formation stage, role, purpose, country) or a house. */
export interface LookupOption {
  id: number
  name: string
}

/** A diocese where the congregation is present (a row of `Presence/GetPresences`, only the fields the selects need). */
export interface PresenceOption {
  id: number
  dioceseName: string
}

/** The houses of the House filter and of the member form pages (`House/GetHouseOptions`, only the `houses` list). */
export interface MemberHouseOptions {
  houses: LookupOption[]
}

/**
 * A member as `Member/GetMembers` lists it: `memberKind` 1 Priest, 2 Brother, 3 Seminarian, 4 Sister; `memberStatus` 1 to 7; the house and House Role of the
 * current residence; `isAway` an absence started and not returned.
 */
export interface MemberSummary {
  id: number
  presenceId: number
  dioceseName: string
  religiousPersonId: number | null
  memberKind: number
  firstName: string
  lastName: string
  memberStatus: number
  statusDate: string | null
  entryDate: string | null
  firstProfessionDate: string | null
  perpetualProfessionDate: string | null
  houseId: number | null
  houseName: string | null
  houseRoleName: string | null
  isAway: boolean
}

/** One member with the religious person the portal owns (RC18) (`Member/GetMember`). */
export interface MemberDetail extends MemberSummary {
  dateOfBirth: string | null
  email: string | null
  mobile: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  zipCode: string | null
  notes: string | null
  congregationName: string
}

/**
 * What a member save sends: the person (created by `SaveMember` in the presence's diocese, RC18) and the membership. The add also carries `presenceId`, the edit
 * `id`; dates `yyyy-MM-dd`, an empty optional field `null`.
 */
export interface MemberFields {
  memberKind: number
  firstName: string
  lastName: string
  dateOfBirth: string | null
  email: string | null
  mobile: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  zipCode: string | null
  entryDate: string | null
  firstProfessionDate: string | null
  perpetualProfessionDate: string | null
  memberStatus: number
  statusDate: string | null
  notes: string | null
}

/** The values of the member form: every field is text. */
export interface MemberFormValues {
  presenceId: string
  memberKind: string
  firstName: string
  lastName: string
  dateOfBirth: string
  email: string
  mobile: string
  addressLine1: string
  addressLine2: string
  city: string
  zipCode: string
  entryDate: string
  firstProfessionDate: string
  perpetualProfessionDate: string
  memberStatus: string
  statusDate: string
  notes: string
}

/** The query of the Members list: every presence of the scope or one, the House and Status filters. */
export interface MemberQuery extends PageQuery {
  presenceId?: number
  houseId?: number
  memberStatus?: number
}

/** The body of `Member/TransferMember` (RC18): the member, the congregation's presence in the other diocese, the date and a note. */
export interface MemberTransferInput {
  id: number
  presenceId: number
  transferDate: string
  notes: string | null
}

/** The values of the Transfer dialog. */
export interface MemberTransferFormValues {
  presenceId: string
  transferDate: string
  notes: string
}

/** One move of a member between dioceses (`Member/GetTransferHistory`). */
export interface MemberTransfer {
  id: number
  memberId: number
  fromPresenceId: number
  fromDioceseName: string
  toPresenceId: number
  toDioceseName: string
  transferDate: string
  notes: string | null
  transferredByName: string | null
}

/** A member in formation as `Formation/GetFormation` lists it, with the current stage (the latest formation row; `null` when none). */
export interface FormationSummary {
  id: number
  presenceId: number
  dioceseName: string
  religiousPersonId: number
  memberKind: number
  firstName: string
  lastName: string
  memberStatus: number
  formationStageId: number | null
  formationStageName: string | null
  stageSince: string | null
  entryDate: string | null
  firstProfessionDate: string | null
  perpetualProfessionDate: string | null
}

/** The query of the Formation list. */
export interface FormationQuery extends PageQuery {
  presenceId?: number
  formationStageId?: number
}

/** One formation row of a member (`CongregationFormationStageResult`): dates `yyyy-MM-dd`. */
export interface FormationStage {
  id: number
  formationStageId: number
  formationStageName: string
  institution: string
  headOfInstitution: string
  dateFrom: string
  dateTo: string
  place: string | null
}

/** The formation of a member (`Formation/GetMemberFormation`, the shape of `CongregationMemberFormationResult`). */
export interface MemberFormation {
  id: number
  religiousPersonId: number | null
  memberKind: number
  stages: FormationStage[]
}

/** The body of `Formation/SaveMemberFormation`: a new row (`id` null) or a changed one of the member. */
export interface FormationStageInput {
  memberId: number
  id: number | null
  formationStageId: number
  institution: string
  headOfInstitution: string
  dateFrom: string
  dateTo: string
  place: string | null
}

/** The values of the formation stage form. */
export interface FormationStageFormValues {
  formationStageId: string
  institution: string
  headOfInstitution: string
  dateFrom: string
  dateTo: string
  place: string
}

/**
 * An assignment as `Assignment/GetAssignments` lists it: `assignmentKind` 1 Residence, 2 Institution (the register, with a job role of that institution, IN1),
 * 4 Parish Ministry, 5 Diocesan Institution Or Office, 6 Other / External (3 Parish Institution is retired); `assignmentStatus` 1 Current, 2 Ending Soon, 3 Overdue,
 * 4 Ended; `approvalStatus` 1 Pending, 2 Approved, 3 Declined for kinds 4 and 5, and kind 2 at an institution the congregation does not own, proposed from the portal
 * (RC19), `null` for the kinds that need no approval. For kind 2 `roleName` is the job role's name.
 */
export interface Assignment {
  id: number
  memberId: number
  presenceId: number
  dioceseName: string
  firstName: string
  lastName: string
  assignmentKind: number
  houseId: number | null
  /** The institution of the register (kind 2). */
  institutionId: number | null
  /** The job role of that institution (kind 2). */
  institutionJobRoleId: number | null
  parishId: number | null
  placeName: string | null
  placeCity: string | null
  placeCountryId: number | null
  placeCountryName: string | null
  targetName: string | null
  targetDetail: string | null
  roleId: number
  roleName: string
  roleNote: string | null
  isTemporary: boolean
  expectedEndDate: string | null
  startDate: string
  endDate: string | null
  notes: string | null
  assignmentStatus: number
  approvalStatus: number | null
  approvalNote: string | null
}

/** The query of an Assignments list: every member of the scope (optionally one presence) or one member. */
export interface AssignmentQuery extends PageQuery {
  presenceId?: number
  memberId?: number
  assignmentKind?: number
  status?: number
  approvalStatus?: number
}

/** One place of the assignment form (a house, an institution or a parish) with its detail. */
export interface AssignmentTarget {
  id: number
  name: string
  detail: string | null
}

/** The options of the assignment form for one kind (`Assignment/GetTargetOptions`). */
export interface AssignmentOptions {
  targets: AssignmentTarget[]
  roles: LookupOption[]
  countries: LookupOption[]
}

/** What an assignment save sends (`CongregationAssignmentFieldsDTO`): only the target of the kind is filled, dates `yyyy-MM-dd`; kind 2 sends the job role, not a role. */
export interface AssignmentFields {
  assignmentKind: number
  houseId: number | null
  institutionId: number | null
  institutionJobRoleId: number | null
  parishId: number | null
  placeName: string | null
  placeCity: string | null
  placeCountryId: number | null
  roleId: number
  roleNote: string | null
  isTemporary: boolean
  expectedEndDate: string | null
  startDate: string
  notes: string | null
}

/**
 * The values of the assignment form: every field is text except the Temporary switch; `memberId` when the form is opened from the Assignments page. `roleId` holds the
 * congregation role, or for kind 2 Institution the job role of the chosen institution.
 */
export interface AssignmentFormValues {
  memberId: string
  assignmentKind: string
  targetId: string
  placeName: string
  placeCity: string
  placeCountryId: string
  roleId: string
  roleNote: string
  isTemporary: boolean
  expectedEndDate: string
  startDate: string
  notes: string
}

/** The End Assignment dialog. */
export interface AssignmentEndFormValues {
  endDate: string
}

/** An absence as `Absence/GetAbsences` lists it: `absenceStatus` 1 Planned, 2 Away, 3 Overdue, 4 Returned; `isAbroad` when the country differs from the diocese's. */
export interface Absence {
  id: number
  memberId: number
  presenceId: number
  dioceseName: string
  firstName: string
  lastName: string
  absencePurposeId: number
  absencePurposeName: string
  countryId: number
  countryName: string
  city: string
  hostInstitution: string | null
  addressAbroad: string | null
  contactPhone: string | null
  contactEmail: string | null
  startDate: string
  expectedReturnDate: string | null
  returnDate: string | null
  notes: string | null
  absenceStatus: number
  isAbroad: boolean
}

/** The query of an Away & Abroad list: `status` 1 Planned, 2 Away Now, 3 Overdue, 4 Returned. */
export interface AbsenceQuery extends PageQuery {
  presenceId?: number
  memberId?: number
  status?: number
}

/** The options of the absence form (`Absence/GetAbsenceOptions`). */
export interface AbsenceOptions {
  purposes: LookupOption[]
  countries: LookupOption[]
  dioceseCountryId: number | null
}

/** What an absence save sends (`CongregationAbsenceFieldsDTO`); dates `yyyy-MM-dd`, an empty optional field is `null`. */
export interface AbsenceFields {
  absencePurposeId: number
  countryId: number
  city: string
  hostInstitution: string | null
  addressAbroad: string | null
  contactPhone: string | null
  contactEmail: string | null
  startDate: string
  expectedReturnDate: string | null
  returnDate: string | null
  notes: string | null
}

/** The values of the absence form: every field is text; `memberId` when the form is opened from the Away & Abroad page. */
export interface AbsenceFormValues {
  memberId: string
  absencePurposeId: string
  countryId: string
  city: string
  hostInstitution: string
  addressAbroad: string
  contactPhone: string
  contactEmail: string
  startDate: string
  expectedReturnDate: string
  returnDate: string
  notes: string
}

/** The Record Return dialog. */
export interface AbsenceReturnFormValues {
  returnDate: string
}

/** The tabs of the Member Details page. */
export type MemberTabKey = 'details' | 'formation' | 'assignments' | 'absences'

/** What a tab of the Member Details page receives: the member and what the signed-in role may do (a preview; the API decides). */
export interface MemberTabProps {
  member: MemberDetail
  /** Update the member (the Members right; Provincial and Local Superior). The Formation, Assignments and Away & Abroad tabs read their own feature's right. */
  canWrite: boolean
  /** Add and transfer (the Members right, Provincial only). */
  canManage: boolean
}

/** One tab of the Member Details page. */
export interface MemberTab {
  key: MemberTabKey
  label: string
  render: (props: MemberTabProps) => ReactNode
}

/** The member a list or form page is scoped to (the Member Details page), or `undefined` for every member of the scope. */
export interface MemberRef {
  id: number
  presenceId: number
  firstName: string
  lastName: string
}

/**
 * What a member record form page (assignment, absence, formation stage) receives in `location.state` (rule F-22): the member, the record to edit (none to
 * add) and, when it was opened from Member Details, the tab to return to (none: back to the feature's list page).
 */
export interface MemberRecordState {
  memberId?: number
  id?: number
  tab?: MemberTabKey
}
