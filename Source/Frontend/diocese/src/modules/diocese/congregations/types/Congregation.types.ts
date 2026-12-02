import type { ReactNode } from 'react'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { CongregationDetailTabKey, CongregationKindConfig, CongregationMemberTabKey } from '../utils/congregationUtils'

/** A congregation present in the diocese, as the Congregations tab lists it (`CongregationPresenceListResult`): `status` is 1 Active or 2 Withdrawn. */
export interface CongregationPresenceSummary {
  id: number
  congregationId: number
  congregationName: string
  abbreviation: string | null
  provinceId: number | null
  provinceName: string | null
  arrivedOn: string | null
  status: number
  /** The live houses of the presence. */
  houseCount: number
  /** The live members of the presence (RC2). */
  memberCount: number
  /** The live members away now: an absence started and not returned (RC4). */
  awayNowCount: number
}

/** A congregation of the master offered by the Add Congregation dialog (active, of the menu's type, not yet present in the diocese). */
export interface CongregationMasterOption {
  id: number
  name: string
  abbreviation: string | null
}

/** A province of the chosen congregation. */
export interface CongregationProvinceOption {
  id: number
  name: string
}

/** What the Add Congregation dialog sends (`CongregationPresenceDTO`); dates are `yyyy-MM-dd`. */
export interface CongregationPresenceInput {
  congregationId: number
  provinceId: number | null
  arrivedOn: string | null
}

/** The values of the Add Congregation dialog: every field is text (the selects hold the id as text). */
export interface CongregationPresenceFormValues {
  congregationId: string
  provinceId: string
  arrivedOn: string
}

/** A request of the diocese for a new congregation (`CongregationRequestListResult`): `status` is 1 Pending, 2 Approved, 3 Rejected or 4 Withdrawn. */
export interface CongregationRequestSummary {
  id: number
  dioceseId: number
  dioceseName: string
  congregationType: number
  name: string
  abbreviation: string | null
  provinceName: string | null
  status: number
  requestedAt: string
  reviewedAt: string | null
  reviewNote: string | null
  congregationId: number | null
  congregationName: string | null
  /** 1 Pontifical, 2 Diocesan; `null` for a request sent before the field existed (approved as Pontifical). */
  canonicalRight: number | null
  /** 1 Religious Institute, 2 Society Of Apostolic Life; `null` when not stated. */
  instituteForm: number | null
  /** Clerical or lay (men only); `null` for women or when not stated. */
  isClerical: boolean | null
}

/** What the Request New Congregation dialog sends (`CongregationRequestDTO`); an empty optional field is `null`, `isClerical` is `null` for women. */
export interface CongregationRequestInput {
  name: string
  abbreviation: string | null
  provinceName: string | null
  website: string | null
  notes: string | null
  canonicalRight: number
  instituteForm: number
  isClerical: boolean | null
}

/** The values of the Request New Congregation dialog (the selects and radios hold the API values as text; `isClerical` is `'true'`, `'false'` or `''`). */
export interface CongregationRequestFormValues {
  name: string
  abbreviation: string
  provinceName: string
  website: string
  notes: string
  canonicalRight: string
  instituteForm: string
  isClerical: string
}

/** The list query of both tabs: the shared paging, search and sort, and the optional status filter. */
export interface CongregationListQuery extends PageQuery {
  status?: number
}

/** One congregation present in the diocese with the read-only master card and the counts of the tabs (`CongregationPresenceDetailResult`, `GetCongregation`). */
export interface CongregationPresenceDetail extends Omit<CongregationPresenceSummary, 'houseCount'> {
  congregationType: number
  withdrawnOn: string | null
  agreementSignedOn: string | null
  agreementValidTo: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  notes: string | null
  /** 1 Pontifical, 2 Diocesan. */
  canonicalRight: number
  /** 1 Religious Institute, 2 Society Of Apostolic Life. */
  instituteForm: number
  isClerical: boolean | null
  homeDioceseName: string | null
  founder: string | null
  foundedPlace: string | null
  foundedYear: number | null
  charism: string | null
  feastDay: string | null
  generalateAddress: string | null
  generalateCity: string | null
  generalateCountryName: string | null
  website: string | null
  houseCount: number
  parishCount: number
  documentCount: number
  /** The live works of the presence (RC5). */
  workCount: number
}

/** What the edit form sends (`CongregationPresenceUpdateDTO`); dates are `yyyy-MM-dd`, an empty optional field is `null`. */
export interface CongregationPresenceUpdateInput {
  id: number
  provinceId: number | null
  arrivedOn: string | null
  status: number
  withdrawnOn: string | null
  agreementSignedOn: string | null
  agreementValidTo: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  notes: string | null
}

/** The values of the edit form: every field is text. */
export interface CongregationPresenceEditFormValues {
  provinceId: string
  arrivedOn: string
  status: string
  withdrawnOn: string
  agreementSignedOn: string
  agreementValidTo: string
  contactName: string
  contactEmail: string
  contactPhone: string
  notes: string
}

/** An id and a name of a fixed lookup (house type, document type) or a house of the presence. */
export interface CongregationLookupOption {
  id: number
  name: string
}

/** A house of the presence as the Houses tab lists it (`CongregationHouseListResult`). */
export interface CongregationHouseSummary {
  id: number
  presenceId: number
  name: string
  houseTypeId: number
  houseTypeName: string
  parishId: number | null
  parishName: string | null
  city: string | null
  establishedOn: string | null
  closedOn: string | null
  isActive: boolean
  /** The member of the current residence with the role Local Superior (RC4); absent on the detail. */
  localSuperiorName?: string | null
  /** The current residents (RC4); absent on the detail. */
  residentCount?: number
}

/** One house with every field of the edit dialog (`CongregationHouseDetailResult`, `GetHouse`). */
export interface CongregationHouseDetail extends CongregationHouseSummary {
  bishopConsentOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string | null
  countryId: number | null
  countryName: string | null
  phone: string | null
  email: string | null
  notes: string | null
}

/** The selects of the house and document dialogs (`GetHouseOptions`). */
export interface CongregationHouseOptions {
  houseTypes: CongregationLookupOption[]
  houses: CongregationLookupOption[]
}

/** The fields a house save sends (`CongregationHouseFieldsDTO`); the add carries `presenceId`, the edit `id`. Country and state are not edited here (they stay `null`). */
export interface CongregationHouseFields {
  name: string
  houseTypeId: number
  parishId: number | null
  bishopConsentOn: string | null
  establishedOn: string | null
  closedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  phone: string | null
  email: string | null
  notes: string | null
  isActive: boolean
}

/** The values of the house dialog. */
export interface CongregationHouseFormValues {
  name: string
  houseTypeId: string
  parishId: string
  bishopConsentOn: string
  establishedOn: string
  closedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  zipCode: string
  phone: string
  email: string
  notes: string
  isActive: boolean
}

/** The query of the Houses tab. */
export interface CongregationHouseQuery extends PageQuery {
  presenceId: number
  isActive?: boolean
}

/** A parish of the diocese offered by the parish search (`GetParishOptions`). */
export interface CongregationParishOption {
  id: number
  name: string
  city: string | null
}

/** A parish link of the presence as the Parishes tab lists it (`CongregationParishListResult`): `linkKind` 1 Serves In, 2 Entrusted. */
export interface CongregationParishLink {
  id: number
  presenceId: number
  parishId: number
  parishName: string
  parishCity: string | null
  linkKind: number
  startedOn: string
  agreementValidTo: string | null
  endedOn: string | null
  notes: string | null
  /** The approval of a portal proposal (RC8): 1 Pending, 2 Approved, 3 Declined, or 
ull (a Diocese entry, no approval needed). */
  approvalStatus: number | null
  approvalNote: string | null
}

/** The fields a parish link save sends (`CongregationParishFieldsDTO`); the add also carries `presenceId` and `parishId`, the edit `id`. */
export interface CongregationParishFields {
  linkKind: number
  startedOn: string
  agreementValidTo: string | null
  notes: string | null
}

/** The values of the parish link dialog. */
export interface CongregationParishFormValues {
  parishId: string
  linkKind: string
  startedOn: string
  agreementValidTo: string
  notes: string
}

/** The values of the End Link dialog. */
export interface CongregationParishEndFormValues {
  endedOn: string
}

/** The query of the Parishes tab: `status` 1 current, 2 ended. */
export interface CongregationParishQuery extends PageQuery {
  presenceId: number
  linkKind?: number
  status?: number
}

/** A document of the presence as the Documents tab lists it (`CongregationDocumentListResult`). */
export interface CongregationDocument {
  id: number
  presenceId: number
  title: string
  originalFileName: string
  contentType: string
  houseId: number | null
  houseName: string | null
  documentTypeId: number
  documentTypeName: string
  documentDate: string | null
  validTo: string | null
  sizeBytes: number
}

/** What the Upload Document dialog sends as multipart (`CongregationDocumentDTO`). */
export interface CongregationDocumentInput {
  presenceId: number
  houseId: number | null
  documentTypeId: number
  title: string
  documentDate: string | null
  validTo: string | null
  file: File
}

/** The values of the Upload Document dialog (the file is held apart from the form). */
export interface CongregationDocumentFormValues {
  documentTypeId: string
  title: string
  houseId: string
  documentDate: string
  validTo: string
}

/** The query of the Documents tab. */
export interface CongregationDocumentQuery extends PageQuery {
  presenceId: number
  documentTypeId?: number
}

/** What a tab of the Congregation Details page receives: the menu, the presence and whether the user may write. */
export interface CongregationDetailTabProps {
  kind: CongregationKindConfig
  presence: CongregationPresenceDetail
  canWrite: boolean
}

/** One tab of the Congregation Details page: its key, its label and what it renders (RC2 to RC5 append theirs to the page's list). */
export interface CongregationDetailTab {
  key: CongregationDetailTabKey
  label: string
  /** The icon at the end of the button of the tab. */
  icon: ReactNode
  render: (props: CongregationDetailTabProps) => ReactNode
}

/** A member of the presence as the Members tab lists it (`CongregationMemberListResult`): `memberKind` 1 Priest, 2 Brother, 3 Seminarian, 4 Sister; `memberStatus` 1 to 7. */
export interface CongregationMemberSummary {
  id: number
  presenceId: number
  /** The religious person, or `null` for a pastor. */
  religiousPersonId: number | null
  /** The pastor (`dbo.UserDetails.Id`), or `null` for a religious person. */
  userId: number | null
  memberKind: number
  firstName: string
  lastName: string
  memberStatus: number
  statusDate: string | null
  entryDate: string | null
  firstProfessionDate: string | null
  perpetualProfessionDate: string | null
  /** The house of the current residence (RC4, list only). */
  houseId?: number | null
  houseName?: string | null
  /** The House role of the current residence (RC4, list only). */
  houseRoleName?: string | null
  /** An absence started and not returned (RC4, list only). */
  isAway?: boolean
}

/** One member with the person summary and the congregation (`CongregationMemberDetailResult`, `GetMember`). */
export interface CongregationMemberDetail extends CongregationMemberSummary {
  notes: string | null
  prefixName: string | null
  dateOfBirth: string | null
  email: string | null
  mobile: string | null
  parishName: string | null
  congregationName: string
  abbreviation: string | null
}

/** A person who can become a member (`GetPersonOptions`): a religious person or (Men only) a pastor of the diocese who is not yet a member. */
export interface CongregationMemberPersonOption {
  religiousPersonId: number | null
  userId: number | null
  firstName: string
  lastName: string
  memberKind: number
  email: string | null
}

/** The member fields a save sends (`CongregationMemberFieldsDTO`); dates are `yyyy-MM-dd`, an empty optional field is `null`. */
export interface CongregationMemberFields {
  entryDate: string | null
  firstProfessionDate: string | null
  perpetualProfessionDate: string | null
  memberStatus: number
  statusDate: string | null
  notes: string | null
}

/** The values of the member fields (Add Member dialog and Details tab): every field is text. */
export interface CongregationMemberFormValues {
  entryDate: string
  firstProfessionDate: string
  perpetualProfessionDate: string
  memberStatus: string
  statusDate: string
  notes: string
}

/** The values of the Add Member dialog: the chosen person (`r:{id}` a religious person, `u:{id}` a pastor) and the member fields. */
export interface CongregationMemberAddFormValues extends CongregationMemberFormValues {
  person: string
}

/** The query of the Members tab: `memberStatus` 1 to 7. */
export interface CongregationMemberQuery extends PageQuery {
  presenceId: number
  memberStatus?: number
  /** The House filter (the house of the current residence, RC4). */
  houseId?: number
}

/** What a tab of the Member Details page receives: the menu, the member and whether the user may write. */
export interface CongregationMemberTabProps {
  kind: CongregationKindConfig
  member: CongregationMemberDetail
  canWrite: boolean
}

/** One tab of the Member Details page: its key, its label and what it renders (RC3 added Formation; RC4 appends Assignments and Away & Abroad to the page's list). */
export interface CongregationMemberTab {
  key: CongregationMemberTabKey
  label: string
  /** The icon at the end of the button of the tab. */
  icon: ReactNode
  render: (props: CongregationMemberTabProps) => ReactNode
}

/**
 * A member in formation as the Formation tab lists it (`CongregationFormationListResult`): the current stage is the latest formation row of the person (`null` when none);
 * `memberKind` 1 Priest, 2 Brother, 3 Seminarian, 4 Sister; `memberStatus` 1 Active or 2 In Formation.
 */
export interface CongregationFormationSummary {
  id: number
  presenceId: number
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

/** The query of the Formation tab: the current-stage filter is a `dbo.FormationStage` id. */
export interface CongregationFormationQuery extends PageQuery {
  presenceId: number
  formationStageId?: number
}

/** One formation row of a member (`CongregationFormationStageResult`): dates `yyyy-MM-dd`. */
export interface CongregationFormationStage {
  id: number
  formationStageId: number
  formationStageName: string
  institution: string
  headOfInstitution: string
  dateFrom: string
  dateTo: string
  place: string | null
}

/** The Formation tab of the Member Details page (`CongregationMemberFormationResult`, `GetMemberFormation`): the person and every formation row in date order. */
export interface CongregationMemberFormation {
  id: number
  religiousPersonId: number | null
  userId: number | null
  memberKind: number
  stages: CongregationFormationStage[]
}

/**
 * An assignment as the Assignments tabs list it (`CongregationAssignmentListResult`, RC7): `assignmentKind` 1 Residence, 2 Congregation Work, 3 Parish Institution, 4 Parish
 * Ministry, 5 Diocesan Institution Or Office, 6 Other / External; `assignmentStatus` 1 Current, 2 Ending Soon, 3 Overdue, 4 Ended (derived by the API on the server date).
 */
export interface CongregationAssignment {
  id: number
  memberId: number
  presenceId: number
  firstName: string
  lastName: string
  assignmentKind: number
  houseId: number | null
  workId: number | null
  parishInstitutionId: number | null
  parishId: number | null
  placeName: string | null
  placeCity: string | null
  placeCountryId: number | null
  placeCountryName: string | null
  /** The house, work, institution, parish or place name. */
  targetName: string | null
  /** The city, the parish of an institution, or the congregation of a work. */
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
  /** The approval of a portal proposal (RC8, kinds 3 to 5): 1 Pending, 2 Approved, 3 Declined, or 
ull (no approval needed). */
  approvalStatus: number | null
  approvalNote: string | null
}

/** The query of an Assignments tab: exactly one of `presenceId` (Congregation Details) and `memberId` (Member Details). */
export interface CongregationAssignmentQuery extends PageQuery {
  presenceId?: number
  memberId?: number
  assignmentKind?: number
  status?: number
}

/** One place of the assignment dialog (a house, a work, a parish institution or a parish) with its detail. */
export interface CongregationAssignmentTarget {
  id: number
  name: string
  detail: string | null
}

/** The options of the assignment dialog for one kind (`GetTargetOptions`). */
export interface CongregationAssignmentOptions {
  targets: CongregationAssignmentTarget[]
  roles: CongregationLookupOption[]
  countries: CongregationLookupOption[]
}

/** What an assignment save sends (`CongregationAssignmentFieldsDTO`): only the target of the kind is filled, dates `yyyy-MM-dd`. */
export interface CongregationAssignmentFields {
  assignmentKind: number
  houseId: number | null
  workId: number | null
  parishInstitutionId: number | null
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

/** The values of the assignment dialog: every field is text except the Temporary switch; `memberId` is used when the dialog is opened from Congregation Details. */
export interface CongregationAssignmentFormValues {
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
export interface CongregationAssignmentEndFormValues {
  endDate: string
}

/**
 * An absence as the Away & Abroad tabs list it (`CongregationAbsenceListResult`, RC8): `absenceStatus` 1 Planned, 2 Away, 3 Overdue, 4 Returned (derived by the API on the
 * server date); `isAbroad` when the country differs from the diocese's.
 */
export interface CongregationAbsence {
  id: number
  memberId: number
  presenceId: number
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

/** The query of an Away & Abroad tab: exactly one of `presenceId` and `memberId`; `status` 1 Planned, 2 Away Now, 3 Overdue, 4 Returned. */
export interface CongregationAbsenceQuery extends PageQuery {
  presenceId?: number
  memberId?: number
  status?: number
}

/** The options of the absence dialog (`GetAbsenceOptions`). */
export interface CongregationAbsenceOptions {
  purposes: CongregationLookupOption[]
  countries: CongregationLookupOption[]
  dioceseCountryId: number | null
}

/** What an absence save sends (`CongregationAbsenceFieldsDTO`); dates `yyyy-MM-dd`, an empty optional field is `null`. */
export interface CongregationAbsenceFields {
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

/** The values of the absence dialog: every field is text; `memberId` is used when the dialog is opened from Congregation Details. */
export interface CongregationAbsenceFormValues {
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
export interface CongregationAbsenceReturnFormValues {
  returnDate: string
}

/** A work of the presence as the Works tab lists it (`CongregationWorkListResult`, RC5); the head is the current Principal or Administrator assigned to it. */
export interface CongregationWorkSummary {
  id: number
  presenceId: number
  name: string
  workTypeId: number
  workTypeName: string
  parishId: number | null
  parishName: string | null
  parishInstitutionId: number | null
  parishInstitutionName: string | null
  city: string | null
  startedOn: string | null
  endedOn: string | null
  isActive: boolean
  headName: string | null
}

/** One work with every field of the edit dialog (`CongregationWorkDetailResult`, `GetWork`). */
export interface CongregationWorkDetail extends CongregationWorkSummary {
  addressLine1: string | null
  addressLine2: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string | null
  countryId: number | null
  countryName: string | null
  phone: string | null
  email: string | null
  website: string | null
  notes: string | null
}

/** The selects of the work dialog (`GetWorkOptions`): the active work types, and the active works of every congregation of the diocese. */
export interface CongregationWorkOptions {
  workTypes: CongregationLookupOption[]
  works: CongregationAssignmentTarget[]
}

/** The fields a work save sends (`CongregationWorkFieldsDTO`); the add carries `presenceId`, the edit `id`. Country and state are not edited here (they are kept as read). */
export interface CongregationWorkFields {
  name: string
  workTypeId: number
  parishId: number | null
  parishInstitutionId: number | null
  startedOn: string | null
  endedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  phone: string | null
  email: string | null
  website: string | null
  notes: string | null
  isActive: boolean
}

/** The values of the work dialog. */
export interface CongregationWorkFormValues {
  name: string
  workTypeId: string
  parishId: string
  parishInstitutionId: string
  startedOn: string
  endedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  zipCode: string
  phone: string
  email: string
  website: string
  notes: string
  isActive: boolean
}

/** The query of the Works tab (Active and Type filters). */
export interface CongregationWorkQuery extends PageQuery {
  presenceId: number
  isActive?: boolean
  workTypeId?: number
}

/** The query of the Approvals inbox (RC8, `CongregationApprovalQueryDTO`): optional congregation, item kind (1 Assignment, 2 Parish Link) and status (1 Pending, 2 Approved, 3 Declined). */
export interface CongregationApprovalQuery extends PageQuery {
  presenceId?: number
  itemKind?: number
  approvalStatus?: number
  assignmentKind?: number
}

/** One item of the Approvals inbox (`CongregationApprovalListResult` / `CongregationApprovalResult`): a proposed assignment (kinds 3 to 5) or parish link and its decision. */
export interface CongregationApprovalItem {
  itemKind: number
  id: number
  presenceId: number
  congregationName: string
  congregationAbbreviation: string | null
  memberId: number | null
  firstName: string | null
  lastName: string | null
  assignmentKind: number | null
  linkKind: number | null
  placeName: string | null
  placeDetail: string | null
  roleName: string | null
  startDate: string | null
  proposedOn: string
  approvalStatus: number
  approvalNote: string | null
  approvedAt: string | null
  approvedByName: string | null
}

/** The body of Approve / Decline (`CongregationApprovalDecisionDTO`): the item and the note (required to decline). */
export interface CongregationApprovalDecision {
  itemKind: number
  id: number
  approvalNote?: string
}

/** The values of the Approve / Decline dialog. */
export interface CongregationApprovalFormValues {
  approvalNote: string
}

/** The pending items of one congregation (`CongregationPendingCountResult`): the Pending column of the list. */
export interface CongregationPendingCount {
  presenceId: number
  pendingCount: number
}

/** The read-only switch of a congregation (RC20, `CongregationPortalManagedResult`). */
export interface CongregationPortalManaged {
  presenceId: number | null
  isPortalManaged: boolean
}