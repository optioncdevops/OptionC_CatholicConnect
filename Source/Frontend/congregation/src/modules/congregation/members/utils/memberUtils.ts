import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import type { TableState } from '@app/components/dataTable'
import { toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Absence,
  AbsenceFields,
  AbsenceFormValues,
  AbsenceQuery,
  Assignment,
  AssignmentFields,
  AssignmentFormValues,
  AssignmentQuery,
  AssignmentTarget,
  FormationQuery,
  FormationStage,
  FormationStageFormValues,
  FormationStageInput,
  LookupOption,
  MemberDetail,
  MemberFields,
  MemberFormValues,
  MemberQuery,
  MemberRecordState,
  MemberRef,
  MemberTabKey,
  MemberTransferFormValues,
  MemberTransferInput,
  PresenceOption,
} from '../types/Member.types'

/** The routes of the module; the member id travels in `location.state` (rule F-22). */
export const MEMBER_PATHS = Object.freeze({
  list: '/members',
  add: '/add-member',
  edit: '/edit-member',
  details: '/member-details',
  formation: '/formation',
  assignments: '/assignments',
  absences: '/away-and-abroad',
  addAssignment: '/add-assignment',
  editAssignment: '/edit-assignment',
  addAbsence: '/add-absence',
  editAbsence: '/edit-absence',
  addFormationStage: '/add-formation-stage',
  editFormationStage: '/edit-formation-stage',
} as const)

/** The member id a screen received in `location.state` (`{ id }`), or `undefined`. */
export const memberIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The tabs of Member Details, in order (the keys `location.state.tab` may name). */
const MEMBER_TAB_KEYS: readonly MemberTabKey[] = ['details', 'formation', 'assignments', 'absences']

/** A tab key read from `location.state`, or `undefined` for anything else. */
const tabOf = (value: unknown): MemberTabKey | undefined => MEMBER_TAB_KEYS.find((key) => key === value)

/** The tab Member Details opens on: `location.state.tab` when a record form page returns there, else Details. */
export const memberTabFromState = (state: unknown): MemberTabKey => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return 'details'
  return tabOf(state.tab) ?? 'details'
}

/** The member, the record and the return tab a member record form page received in `location.state`. */
export const memberRecordFromState = (state: unknown): MemberRecordState => {
  if (typeof state !== 'object' || state === null) return {}
  const memberId = 'memberId' in state && typeof state.memberId === 'number' ? toPositiveInt(String(state.memberId)) : undefined
  const id = 'id' in state && typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
  return { memberId, id, tab: 'tab' in state ? tabOf(state.tab) : undefined }
}

/** Where a member record form page returns after Save or Cancel: the tab of Member Details it came from, or the feature's list page. */
export const memberRecordReturn = (record: MemberRecordState, listPath: string): { path: string; state?: { id: number; tab: MemberTabKey } } =>
  record.tab !== undefined && record.memberId !== undefined ? { path: MEMBER_PATHS.details, state: { id: record.memberId, tab: record.tab } } : { path: listPath }

/** The text of a code ('' for a code the list does not know). */
export const statusText = (options: readonly { value: string; label: string }[], code: number | null): string => options.find((option) => option.value === String(code))?.label ?? ''

/** Lookup rows (stages, roles, purposes, countries, houses) as select options. */
export const toLookupOptions = (rows: readonly LookupOption[]) => rows.map((row) => ({ value: String(row.id), label: row.name }))

/** Presences as select options (the diocese name). */
export const toPresenceOptions = (presences: readonly PresenceOption[]) => presences.map((presence) => ({ value: String(presence.id), label: presence.dioceseName }))

/** The paging, search and sort of a list query from the table state. */
const pageOf = (state: TableState) => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The display name of a member ("First Last"). */
export const memberName = (person: { firstName: string; lastName: string }): string => joinFilled([person.firstName, person.lastName], ' ')

/** The list name of a member ("Last, First"). */
export const memberListName = (person: { firstName: string; lastName: string }): string => joinFilled([person.lastName, person.firstName])

/** Members as select options ("Last, First - Diocese") for the form pages opened from the Assignments and Away & Abroad pages. */
export const toMemberOptions = (members: readonly { id: number; firstName: string; lastName: string; dioceseName: string }[]) =>
  members.map((member) => ({ value: String(member.id), label: `${memberListName(member)} - ${member.dioceseName}` }))

//#region Members

/** The status of a member (`dbo.CongregationMember.MemberStatus`). */
export const MEMBER_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Active' },
  { value: '2', label: 'In Formation' },
  { value: '3', label: 'Retired' },
  { value: '4', label: 'Infirm' },
  { value: '5', label: 'Exclaustrated' },
  { value: '6', label: 'Left The Congregation' },
  { value: '7', label: 'Deceased' },
] as const)

/** The kind of a member (1 Priest, 2 Brother, 3 Seminarian, 4 Sister). */
export const MEMBER_KIND_OPTIONS = Object.freeze([
  { value: '1', label: 'Priest' },
  { value: '2', label: 'Brother' },
  { value: '3', label: 'Seminarian' },
  { value: '4', label: 'Sister' },
] as const)

/** The Sister kind: the only kind of a women's congregation. */
export const MEMBER_KIND_SISTER_VALUE = '4'

/** The women's congregation type (1 Men, 2 Women). */
const CONGREGATION_TYPE_WOMEN = 2

/** The kinds a congregation of the type may add: Priest, Brother or Seminarian for men, Sister for women. */
export const memberKindOptions = (congregationType: number | undefined) =>
  congregationType === CONGREGATION_TYPE_WOMEN ? MEMBER_KIND_OPTIONS.filter((option) => option.value === MEMBER_KIND_SISTER_VALUE) : MEMBER_KIND_OPTIONS.filter((option) => option.value !== MEMBER_KIND_SISTER_VALUE)

/** The badge tone of a member status: active and in formation green, retired / infirm / exclaustrated amber, left and deceased grey. */
export const memberStatusTone = (status: number): 'success' | 'warning' | 'neutral' => (status <= 2 ? 'success' : status <= 5 ? 'warning' : 'neutral')

/** The query of the Members list (Diocese, House and Status filters). */
export const toMemberQuery = (state: TableState, presenceId: string | null, houseId: string | null, memberStatus: string | null): MemberQuery => ({
  ...pageOf(state),
  presenceId: toPositiveInt(presenceId),
  houseId: toPositiveInt(houseId),
  memberStatus: toPositiveInt(memberStatus),
})

/** The empty member form (status Active; a women's congregation has the Sister kind already). */
export const emptyMember = (congregationType: number | undefined): MemberFormValues => ({
  presenceId: '',
  memberKind: congregationType === CONGREGATION_TYPE_WOMEN ? MEMBER_KIND_SISTER_VALUE : '',
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  email: '',
  mobile: '',
  addressLine1: '',
  addressLine2: '',
  city: '',
  zipCode: '',
  entryDate: '',
  firstProfessionDate: '',
  perpetualProfessionDate: '',
  memberStatus: '1',
  statusDate: '',
  notes: '',
})

/** The member form from the API row. */
export const toMemberFormValues = (member: MemberDetail): MemberFormValues => ({
  presenceId: idToText(member.presenceId),
  memberKind: String(member.memberKind),
  firstName: member.firstName,
  lastName: member.lastName,
  dateOfBirth: toInputDate(member.dateOfBirth),
  email: member.email ?? '',
  mobile: formatUsPhone(member.mobile),
  addressLine1: member.addressLine1 ?? '',
  addressLine2: member.addressLine2 ?? '',
  city: member.city ?? '',
  zipCode: formatUsZip(member.zipCode),
  entryDate: toInputDate(member.entryDate),
  firstProfessionDate: toInputDate(member.firstProfessionDate),
  perpetualProfessionDate: toInputDate(member.perpetualProfessionDate),
  memberStatus: String(member.memberStatus),
  statusDate: toInputDate(member.statusDate),
  notes: member.notes ?? '',
})

/** The body of a member save: empty optional fields are `null`. */
export const toMemberFields = (values: MemberFormValues): MemberFields => ({
  memberKind: toPositiveInt(values.memberKind) ?? 0,
  firstName: values.firstName.trim(),
  lastName: values.lastName.trim(),
  dateOfBirth: emptyToUndefined(values.dateOfBirth) ?? null,
  email: emptyToUndefined(values.email) ?? null,
  mobile: emptyToUndefined(values.mobile) ?? null,
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: emptyToUndefined(values.city) ?? null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  entryDate: emptyToUndefined(values.entryDate) ?? null,
  firstProfessionDate: emptyToUndefined(values.firstProfessionDate) ?? null,
  perpetualProfessionDate: emptyToUndefined(values.perpetualProfessionDate) ?? null,
  memberStatus: toPositiveInt(values.memberStatus) ?? 1,
  statusDate: emptyToUndefined(values.statusDate) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
})

/** The member as the scoped lists and form pages of Member Details take it. */
export const toMemberRef = (member: MemberDetail): MemberRef => ({ id: member.id, presenceId: member.presenceId, firstName: member.firstName, lastName: member.lastName })

/** The address of a member as one text. */
export const memberAddress = (member: MemberDetail): string => joinFilled([member.addressLine1, member.addressLine2, member.city, member.zipCode])

/** The empty Transfer dialog. */
export const EMPTY_TRANSFER: MemberTransferFormValues = Object.freeze({ presenceId: '', transferDate: '', notes: '' })

/** The body of a transfer. */
export const toTransferInput = (memberId: number, values: MemberTransferFormValues): MemberTransferInput => ({
  id: memberId,
  presenceId: toPositiveInt(values.presenceId) ?? 0,
  transferDate: values.transferDate,
  notes: emptyToUndefined(values.notes) ?? null,
})

//#endregion

//#region Formation

/** The query of the Formation list (Diocese and Stage filters). */
export const toFormationQuery = (state: TableState, presenceId: string | null, formationStageId: string | null): FormationQuery => ({
  ...pageOf(state),
  presenceId: toPositiveInt(presenceId),
  formationStageId: toPositiveInt(formationStageId),
})

/** The empty formation stage form. */
export const EMPTY_FORMATION_STAGE: FormationStageFormValues = Object.freeze({ formationStageId: '', institution: '', headOfInstitution: '', dateFrom: '', dateTo: '', place: '' })

/** The formation stage form from a row. */
export const toFormationStageFormValues = (row: FormationStage): FormationStageFormValues => ({
  formationStageId: String(row.formationStageId),
  institution: row.institution,
  headOfInstitution: row.headOfInstitution,
  dateFrom: toInputDate(row.dateFrom),
  dateTo: toInputDate(row.dateTo),
  place: row.place ?? '',
})

/** The body of a formation row save (`id` null for a new row). */
export const toFormationStageInput = (memberId: number, id: number | null, values: FormationStageFormValues): FormationStageInput => ({
  memberId,
  id,
  formationStageId: toPositiveInt(values.formationStageId) ?? 0,
  institution: values.institution.trim(),
  headOfInstitution: values.headOfInstitution.trim(),
  dateFrom: values.dateFrom,
  dateTo: values.dateTo,
  place: emptyToUndefined(values.place) ?? null,
})

//#endregion

//#region Assignments

/** The assignment kinds (`dbo.CongregationAssignment.AssignmentKind`; 3 Parish Institution is retired, IN1). */
export const ASSIGNMENT_KIND_OPTIONS = Object.freeze([
  { value: '1', label: 'Residence' },
  { value: '2', label: 'Institution' },
  { value: '4', label: 'Parish Ministry' },
  { value: '5', label: 'Diocesan Institution Or Office' },
  { value: '6', label: 'Other / External' },
] as const)

/** The kinds whose place is chosen from a list (house, institution of the register, parish). */
export const ASSIGNMENT_KIND_RESIDENCE = '1'
export const ASSIGNMENT_KIND_INSTITUTION = '2'
export const ASSIGNMENT_KIND_PARISH = '4'

/** The kinds whose place is free text (5 Diocesan Institution Or Office, 6 Other / External); only kind 6 has a country. */
export const ASSIGNMENT_KIND_OFFICE = '5'
export const ASSIGNMENT_KIND_EXTERNAL = '6'

/** True when the place of the kind is chosen from the target list. */
export const isListKind = (kind: string): boolean => kind === ASSIGNMENT_KIND_RESIDENCE || kind === ASSIGNMENT_KIND_INSTITUTION || kind === ASSIGNMENT_KIND_PARISH

/** True when the place of the kind is a typed name. */
export const isPlaceKind = (kind: string): boolean => kind === ASSIGNMENT_KIND_OFFICE || kind === ASSIGNMENT_KIND_EXTERNAL

/** True when the target list of the kind is searched on the server (the institution picker and parishes; the houses of a presence are few). */
export const isSearchedKind = (kind: string): boolean => kind === ASSIGNMENT_KIND_INSTITUTION || kind === ASSIGNMENT_KIND_PARISH

/** True when a proposal of the kind always waits for the diocese (RC19: 4 Parish Ministry, 5 Diocesan Institution Or Office; kind 2 only at another owner's institution). */
export const needsApproval = (kind: string): boolean => kind === ASSIGNMENT_KIND_PARISH || kind === ASSIGNMENT_KIND_OFFICE

/** The label of the place select of a list kind. */
export const targetLabel = (kind: string): string => (kind === ASSIGNMENT_KIND_RESIDENCE ? 'House' : kind === ASSIGNMENT_KIND_INSTITUTION ? 'Institution' : 'Parish')

/** The role Other (`dbo.CongregationRole.Id` 19): it needs a role note. */
export const ROLE_OTHER_VALUE = '19'

/** The status filter of the Assignments lists (the API: 1 Current, 2 Ending In 30 Days, 3 Overdue, 4 Ended). */
export const ASSIGNMENT_STATUS_FILTER_OPTIONS = Object.freeze([
  { value: '1', label: 'Current' },
  { value: '2', label: 'Ending In 30 Days' },
  { value: '3', label: 'Overdue' },
  { value: '4', label: 'Ended' },
] as const)

/** The status chip of an assignment (the derived `assignmentStatus`). */
export const ASSIGNMENT_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Current' },
  { value: '2', label: 'Ending Soon' },
  { value: '3', label: 'Overdue' },
  { value: '4', label: 'Ended' },
] as const)

/** The badge tone of an assignment status. */
export const assignmentStatusTone = (status: number): 'success' | 'warning' | 'danger' | 'neutral' => (status === 1 ? 'success' : status === 2 ? 'warning' : status === 3 ? 'danger' : 'neutral')

/** The approval of a portal proposal (RC19: 1 Pending, 2 Approved, 3 Declined). */
export const APPROVAL_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Approved' },
  { value: '3', label: 'Declined' },
] as const)

/** The badge tone of an approval. */
export const approvalStatusTone = (status: number | null): 'warning' | 'success' | 'danger' | 'neutral' => (status === 1 ? 'warning' : status === 2 ? 'success' : status === 3 ? 'danger' : 'neutral')

/** The ended assignment status (no End action). */
export const ASSIGNMENT_STATUS_ENDED = 4

/** The place of an assignment as one text ("Name, Detail, Country"). */
export const assignmentPlace = (row: { targetName: string | null; targetDetail: string | null; placeCountryName: string | null }): string =>
  joinFilled([row.targetName, row.targetDetail, row.placeCountryName])

/** The role of an assignment ("Role (Note)"). */
export const assignmentRole = (row: { roleName: string; roleNote: string | null }): string => (row.roleNote ? `${row.roleName} (${row.roleNote})` : row.roleName)

/** The targets as select options ("Name, Detail"). */
export const toTargetOptions = (targets: readonly AssignmentTarget[]) => targets.map((target) => ({ value: String(target.id), label: joinFilled([target.name, target.detail]) }))

/** The query of an Assignments list: one member (Member Details) or the scope with the Diocese filter. */
export const toAssignmentQuery = (state: TableState, scope: { memberId?: number; presenceId?: string | null }, kind: string | null, status: string | null, approval: string | null): AssignmentQuery => ({
  ...pageOf(state),
  ...(scope.memberId === undefined ? { presenceId: toPositiveInt(scope.presenceId) } : { memberId: scope.memberId }),
  assignmentKind: toPositiveInt(kind),
  status: toPositiveInt(status),
  approvalStatus: toPositiveInt(approval),
})

/** The empty assignment form (a residence, not temporary). */
export const EMPTY_ASSIGNMENT: AssignmentFormValues = Object.freeze({
  memberId: '', assignmentKind: '1', targetId: '', placeName: '', placeCity: '', placeCountryId: '', roleId: '', roleNote: '', isTemporary: false, expectedEndDate: '', startDate: '', notes: '',
})

/** The target id of a row for the form's place select. */
export const targetIdOf = (row: Assignment): number | null =>
  row.assignmentKind === 1 ? row.houseId : row.assignmentKind === 2 ? row.institutionId : row.assignmentKind === 4 ? row.parishId : null

/** The assignment form from the list row. */
export const toAssignmentFormValues = (row: Assignment): AssignmentFormValues => ({
  memberId: String(row.memberId),
  assignmentKind: String(row.assignmentKind),
  targetId: idToText(targetIdOf(row)),
  placeName: row.placeName ?? '',
  placeCity: row.placeCity ?? '',
  placeCountryId: idToText(row.placeCountryId),
  roleId: row.assignmentKind === 2 ? idToText(row.institutionJobRoleId) : String(row.roleId),
  roleNote: row.roleNote ?? '',
  isTemporary: row.isTemporary,
  expectedEndDate: toInputDate(row.expectedEndDate),
  startDate: toInputDate(row.startDate),
  notes: row.notes ?? '',
})

/** The fields of an assignment save: only the target columns of the kind, the expected end only when temporary, the role note only when given; kind 2 sends the job role. */
export const toAssignmentFields = (values: AssignmentFormValues): AssignmentFields => {
  const kind = values.assignmentKind
  const target = toPositiveInt(values.targetId) ?? null
  return {
    assignmentKind: toPositiveInt(kind) ?? 1,
    houseId: kind === ASSIGNMENT_KIND_RESIDENCE ? target : null,
    institutionId: kind === ASSIGNMENT_KIND_INSTITUTION ? target : null,
    institutionJobRoleId: kind === ASSIGNMENT_KIND_INSTITUTION ? toPositiveInt(values.roleId) ?? null : null,
    parishId: kind === ASSIGNMENT_KIND_PARISH ? target : null,
    placeName: isPlaceKind(kind) ? emptyToUndefined(values.placeName) ?? null : null,
    placeCity: isPlaceKind(kind) ? emptyToUndefined(values.placeCity) ?? null : null,
    placeCountryId: kind === ASSIGNMENT_KIND_EXTERNAL ? toPositiveInt(values.placeCountryId) ?? null : null,
    roleId: kind === ASSIGNMENT_KIND_INSTITUTION ? 0 : toPositiveInt(values.roleId) ?? 0,
    roleNote: emptyToUndefined(values.roleNote) ?? null,
    isTemporary: values.isTemporary,
    expectedEndDate: values.isTemporary ? emptyToUndefined(values.expectedEndDate) ?? null : null,
    startDate: values.startDate,
    notes: emptyToUndefined(values.notes) ?? null,
  }
}

//#endregion

//#region Away And Abroad

/** The status filter of the Away & Abroad lists (2 Away Now also lists the overdue). */
export const ABSENCE_STATUS_FILTER_OPTIONS = Object.freeze([
  { value: '2', label: 'Away Now' },
  { value: '3', label: 'Overdue' },
  { value: '1', label: 'Planned' },
  { value: '4', label: 'Returned' },
] as const)

/** The status chip of an absence (the derived `absenceStatus`). */
export const ABSENCE_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Planned' },
  { value: '2', label: 'Away' },
  { value: '3', label: 'Overdue' },
  { value: '4', label: 'Returned' },
] as const)

/** The badge tone of an absence status. */
export const absenceStatusTone = (status: number): 'success' | 'warning' | 'danger' | 'neutral' => (status === 2 ? 'warning' : status === 3 ? 'danger' : status === 4 ? 'success' : 'neutral')

/** The returned absence status (no Record Return action). */
export const ABSENCE_STATUS_RETURNED = 4

/** The query of an Away & Abroad list: one member or the scope with the Diocese filter. */
export const toAbsenceQuery = (state: TableState, scope: { memberId?: number; presenceId?: string | null }, status: string | null): AbsenceQuery => ({
  ...pageOf(state),
  ...(scope.memberId === undefined ? { presenceId: toPositiveInt(scope.presenceId) } : { memberId: scope.memberId }),
  status: toPositiveInt(status),
})

/** The empty absence form; the country defaults to the diocese's. */
export const emptyAbsence = (dioceseCountryId: number | null | undefined): AbsenceFormValues => ({
  memberId: '', absencePurposeId: '', countryId: idToText(dioceseCountryId ?? null), city: '', hostInstitution: '', addressAbroad: '', contactPhone: '', contactEmail: '',
  startDate: '', expectedReturnDate: '', returnDate: '', notes: '',
})

/** The absence form from the list row. */
export const toAbsenceFormValues = (row: Absence): AbsenceFormValues => ({
  memberId: String(row.memberId),
  absencePurposeId: String(row.absencePurposeId),
  countryId: String(row.countryId),
  city: row.city,
  hostInstitution: row.hostInstitution ?? '',
  addressAbroad: row.addressAbroad ?? '',
  contactPhone: formatUsPhone(row.contactPhone),
  contactEmail: row.contactEmail ?? '',
  startDate: toInputDate(row.startDate),
  expectedReturnDate: toInputDate(row.expectedReturnDate),
  returnDate: toInputDate(row.returnDate),
  notes: row.notes ?? '',
})

/** The fields of an absence save: empty optional fields are `null`. */
export const toAbsenceFields = (values: AbsenceFormValues): AbsenceFields => ({
  absencePurposeId: toPositiveInt(values.absencePurposeId) ?? 0,
  countryId: toPositiveInt(values.countryId) ?? 0,
  city: values.city.trim(),
  hostInstitution: emptyToUndefined(values.hostInstitution) ?? null,
  addressAbroad: emptyToUndefined(values.addressAbroad) ?? null,
  contactPhone: emptyToUndefined(values.contactPhone) ?? null,
  contactEmail: emptyToUndefined(values.contactEmail) ?? null,
  startDate: values.startDate,
  expectedReturnDate: emptyToUndefined(values.expectedReturnDate) ?? null,
  returnDate: emptyToUndefined(values.returnDate) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
})

//#endregion
