import type { TableState } from '@app/components/dataTable'
import { toInputDate } from '@app/utilities/dateFormat'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CongregationApprovalItem,
  CongregationApprovalQuery,
  CongregationDocumentFormValues,
  CongregationDocumentInput,
  CongregationDocumentQuery,
  CongregationHouseDetail,
  CongregationHouseFields,
  CongregationHouseFormValues,
  CongregationHouseQuery,
  CongregationLookupOption,
  CongregationParishFields,
  CongregationParishFormValues,
  CongregationParishLink,
  CongregationParishOption,
  CongregationParishQuery,
  CongregationPresenceDetail,
  CongregationPresenceEditFormValues,
  CongregationPresenceUpdateInput,
  CongregationListQuery,
  CongregationMasterOption,
  CongregationPresenceFormValues,
  CongregationPresenceInput,
  CongregationProvinceOption,
  CongregationRequestFormValues,
  CongregationRequestInput,
  CongregationMemberAddFormValues,
  CongregationMemberDetail,
  CongregationMemberFields,
  CongregationMemberFormValues,
  CongregationMemberPersonOption,
  CongregationMemberQuery,
  CongregationFormationQuery,
  CongregationAbsence,
  CongregationAbsenceFields,
  CongregationAbsenceFormValues,
  CongregationAbsenceQuery,
  CongregationAssignment,
  CongregationAssignmentFields,
  CongregationAssignmentFormValues,
  CongregationAssignmentQuery,
  CongregationAssignmentTarget,
  CongregationWorkDetail,
  CongregationWorkFields,
  CongregationWorkFormValues,
  CongregationWorkQuery,
} from '../types/Congregation.types'

/** The two menus of the module: one data model, the type decides which rows the API answers (decision RC3). */
export type CongregationKindKey = 'men' | 'women'

/** Everything that differs between the two menus: the API controllers, the route (also the menu route that carries the feature right) and the wording. */
export interface CongregationKindConfig {
  key: CongregationKindKey
  /** The Diocese API controller of the presences (`MenCongregation`, `WomenCongregation`). */
  controller: string
  /** The Diocese API controller of the requests (`MenCongregationRequest`, `WomenCongregationRequest`). */
  requestController: string
  /** The Diocese API controller of the houses (`MenCongregationHouse`, `WomenCongregationHouse`). */
  houseController: string
  /** The Diocese API controller of the parish links (`MenCongregationParish`, `WomenCongregationParish`). */
  parishController: string
  /** The Diocese API controller of the documents (`MenCongregationDocument`, `WomenCongregationDocument`). */
  documentController: string
  /** The Diocese API controller of the members (`MenCongregationMember`, `WomenCongregationMember`). */
  memberController: string
  /** The Diocese API controller of the formation (`MenCongregationFormation`, `WomenCongregationFormation`). */
  formationController: string
  /** The Diocese API controller of the assignments (`MenCongregationAssignment`, `WomenCongregationAssignment`). */
  assignmentController: string
  /** The Diocese API controller of the absences (`MenCongregationAbsence`, `WomenCongregationAbsence`). */
  absenceController: string
  /** The Diocese API controller of the works (`MenCongregationWork`, `WomenCongregationWork`, RC5). */
  workController: string
  /** The Diocese API controller of the Approvals inbox and the read-only switch (MenCongregationApproval, WomenCongregationApproval, RC8). */
  approvalController: string
  /** The Member Details route (the member id in `location.state`). */
  memberPath: string
  /** The person pages where a new person is added before he or she can become a member (the hint of the Add Member dialog). */
  personPages: readonly { label: string; path: string }[]
  /** The list route (menu 71 or 72). */
  path: string
  /** The add form route of a presence (Add Congregation, no state). */
  addPath: string
  /** The edit form route (the presence id in `location.state`). */
  editPath: string
  /** The Request New Congregation form route (no state). */
  requestPath: string
  /** The Congregation Details route (the presence id in `location.state`). */
  detailPath: string
  /** Only a men's congregation can be entrusted with a parish (RC13). */
  canEntrust: boolean
  /** The page title and toast title. */
  title: string
  /** The word used in ids ("Men", "Women"). */
  label: string
  exportFileName: string
}

/** The two kinds in the order of the menu (Religious Men Congregations 71, Religious Women Congregations 72). */
export const CONGREGATION_KINDS: readonly CongregationKindConfig[] = Object.freeze([
  {
    key: 'men',
    controller: 'MenCongregation',
    requestController: 'MenCongregationRequest',
    houseController: 'MenCongregationHouse',
    parishController: 'MenCongregationParish',
    documentController: 'MenCongregationDocument',
    memberController: 'MenCongregationMember',
    formationController: 'MenCongregationFormation',
    assignmentController: 'MenCongregationAssignment',
    absenceController: 'MenCongregationAbsence',
    workController: 'MenCongregationWork',
    approvalController: 'MenCongregationApproval',
    memberPath: '/religious-men-congregation-member',
    personPages: [{ label: 'Religious Men', path: '/religious-men' }, { label: 'Seminarians', path: '/seminarians' }],
    path: '/religious-men-congregations',
    addPath: '/add-religious-men-congregation',
    editPath: '/edit-religious-men-congregation',
    requestPath: '/request-religious-men-congregation',
    detailPath: '/religious-men-congregation',
    canEntrust: true,
    title: 'Religious Men Congregations',
    label: 'Men',
    exportFileName: 'religious-men-congregations',
  },
  {
    key: 'women',
    controller: 'WomenCongregation',
    requestController: 'WomenCongregationRequest',
    houseController: 'WomenCongregationHouse',
    parishController: 'WomenCongregationParish',
    documentController: 'WomenCongregationDocument',
    memberController: 'WomenCongregationMember',
    formationController: 'WomenCongregationFormation',
    assignmentController: 'WomenCongregationAssignment',
    absenceController: 'WomenCongregationAbsence',
    workController: 'WomenCongregationWork',
    approvalController: 'WomenCongregationApproval',
    memberPath: '/religious-women-congregation-member',
    personPages: [{ label: 'Religious Women', path: '/religious-women' }],
    path: '/religious-women-congregations',
    addPath: '/add-religious-women-congregation',
    editPath: '/edit-religious-women-congregation',
    requestPath: '/request-religious-women-congregation',
    detailPath: '/religious-women-congregation',
    canEntrust: false,
    title: 'Religious Women Congregations',
    label: 'Women',
    exportFileName: 'religious-women-congregations',
  },
] as const)

/** The kind whose route is `pathname`, or `undefined` for any other path. */
export const congregationKindFromPath = (pathname: string): CongregationKindConfig | undefined => CONGREGATION_KINDS.find((kind) => kind.path === pathname)

/** The kind whose edit route is `pathname`. */
export const congregationKindFromEditPath = (pathname: string): CongregationKindConfig | undefined => CONGREGATION_KINDS.find((kind) => kind.editPath === pathname)

/** The kind whose add route (Add Congregation) is `pathname`. */
export const congregationKindFromAddPath = (pathname: string): CongregationKindConfig | undefined => CONGREGATION_KINDS.find((kind) => kind.addPath === pathname)

/** The kind whose Request New Congregation route is `pathname`. */
export const congregationKindFromRequestPath = (pathname: string): CongregationKindConfig | undefined => CONGREGATION_KINDS.find((kind) => kind.requestPath === pathname)

/** The kind whose Member Details route is `pathname`. */
export const congregationKindFromMemberPath = (pathname: string): CongregationKindConfig | undefined => CONGREGATION_KINDS.find((kind) => kind.memberPath === pathname)

/** The kind whose Congregation Details route is `pathname`. */
export const congregationKindFromDetailPath = (pathname: string): CongregationKindConfig | undefined => CONGREGATION_KINDS.find((kind) => kind.detailPath === pathname)

/** The presence id an edit or details screen received in `location.state` (`{ id }`), or `undefined`. */
export const presenceIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The tabs of the page. */
export type CongregationTabKey = 'congregations' | 'approvals' | 'requests'

/** The keys of the list page tabs, to read a tab from `location.state`. */
export const CONGREGATION_TAB_KEYS: readonly CongregationTabKey[] = ['congregations', 'approvals', 'requests']

/** The tab a page received in `location.state` (`{ tab }`) when it is one of `keys`, else `undefined` (the page opens its first tab). */
export const tabFromState = <K extends string>(state: unknown, keys: readonly K[]): K | undefined => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return undefined
  return keys.find((key) => key === state.tab)
}

/** The edit form of a presence was opened from the list (`{ id, fromList: true }`): Save and Cancel return to the list, else to Congregation Details. */
export const fromListInState = (state: unknown): boolean => typeof state === 'object' && state !== null && 'fromList' in state && state.fromList === true

/** The record forms of Congregation Details and Member Details: each is a page (owner instruction 2026-11-26: add and edit are pages, never dialogs). */
export type CongregationRecordForm = 'house' | 'member' | 'assignment' | 'absence' | 'work' | 'parish' | 'document'

/** Add or edit. */
export type CongregationFormMode = 'add' | 'edit'

/** The modes each record form has: a member is only added (it is edited on Member Details), a document only uploaded. */
export const CONGREGATION_RECORD_FORMS: readonly { form: CongregationRecordForm; modes: readonly CongregationFormMode[] }[] = [
  { form: 'house', modes: ['add', 'edit'] },
  { form: 'member', modes: ['add'] },
  { form: 'assignment', modes: ['add', 'edit'] },
  { form: 'absence', modes: ['add', 'edit'] },
  { form: 'work', modes: ['add', 'edit'] },
  { form: 'parish', modes: ['add', 'edit'] },
  { form: 'document', modes: ['add'] },
]

/** The route of a record form: `/add-religious-men-congregation-house`, `/edit-religious-women-congregation-assignment` (two segments, rule F-22). */
export const congregationRecordPath = (kind: CongregationKindConfig, form: CongregationRecordForm, mode: CongregationFormMode): string => `/${mode}-${kind.detailPath.slice(1)}-${form}`

/** The kind and the mode of the record form `form` whose route is `pathname`, or `undefined`. */
export const congregationRecordRoute = (pathname: string, form: CongregationRecordForm): { kind: CongregationKindConfig; mode: CongregationFormMode } | undefined => {
  for (const kind of CONGREGATION_KINDS) {
    for (const mode of ['add', 'edit'] as const) {
      if (congregationRecordPath(kind, form, mode) === pathname) return { kind, mode }
    }
  }
  return undefined
}

/**
 * What a record form receives in `location.state`: the presence, the member when it was opened from Member Details (Save and Cancel return there), and the record of an edit. An
 * assignment, an absence and a parish link have no read-one endpoint, so their edit also carries the row as the list showed it (`record`).
 */
export interface CongregationRecordState {
  presenceId: number
  memberId?: number
  id?: number
  record?: unknown
}

/** The `CongregationRecordState` of `location.state`, or `undefined` when the presence id is missing. */
export const recordStateFromLocation = (state: unknown): CongregationRecordState | undefined => {
  if (typeof state !== 'object' || state === null || !('presenceId' in state) || typeof state.presenceId !== 'number') return undefined
  const presenceId = toPositiveInt(String(state.presenceId))
  if (presenceId === undefined) return undefined
  const memberId = 'memberId' in state && typeof state.memberId === 'number' ? toPositiveInt(String(state.memberId)) : undefined
  const id = 'id' in state && typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
  return { presenceId, memberId, id, record: 'record' in state ? state.record : undefined }
}

/** The row an edit received in the state, when it is the record of the id (an object with that `id`). */
export const recordFromState = <T extends { id: number }>(target: CongregationRecordState): T | undefined => {
  const { record, id } = target
  if (id === undefined || typeof record !== 'object' || record === null || !('id' in record) || record.id !== id) return undefined
  return record as T
}

/** The tab of Congregation Details (and of Member Details for an assignment or an absence) that lists the records of a form. */
const RECORD_FORM_TABS: Readonly<Record<CongregationRecordForm, CongregationDetailTabKey>> = Object.freeze({
  house: 'houses',
  member: 'members',
  assignment: 'assignments',
  absence: 'absences',
  work: 'works',
  parish: 'parishes',
  document: 'documents',
})

/** Where Save and Cancel of a record form return: Member Details when it was opened there, else Congregation Details, on the tab of the form. */
export const recordReturnTarget = (kind: CongregationKindConfig, form: CongregationRecordForm, target: CongregationRecordState): { path: string; state: { id: number; tab: string } } =>
  target.memberId === undefined
    ? { path: kind.detailPath, state: { id: target.presenceId, tab: RECORD_FORM_TABS[form] } }
    : { path: kind.memberPath, state: { id: target.memberId, tab: RECORD_FORM_TABS[form] } }

/** The state a tab sends to a record form: the presence, the member of Member Details, and the record of an edit (its id and, for a form without a read-one call, its row). */
export const toRecordState = (presenceId: number, member?: { id: number }, record?: { id: number }): CongregationRecordState =>
  ({ presenceId, memberId: member?.id, id: record?.id, record })

/** The status of a presence (`dbo.CongregationPresence.Status`). */
export const PRESENCE_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Active' }, { value: '2', label: 'Withdrawn' }] as const)

/** The status of a request (`dbo.CongregationRequest.Status`). */
export const REQUEST_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Approved' },
  { value: '3', label: 'Rejected' },
  { value: '4', label: 'Withdrawn' },
] as const)

/** The pending status: only a pending request can be withdrawn. */
export const REQUEST_STATUS_PENDING = 1

/** The text of a status code ('' for a code the list does not know). */
export const statusText = (options: readonly { value: string; label: string }[], status: number): string => options.find((option) => option.value === String(status))?.label ?? ''

/** The badge tone of a request status. */
export const requestStatusTone = (status: number): 'warning' | 'success' | 'danger' | 'neutral' => (status === 1 ? 'warning' : status === 2 ? 'success' : status === 3 ? 'danger' : 'neutral')

/** The list query of a tab from the table state and the status filter (the select's text value). */
export const toCongregationListQuery = (state: TableState, status: string | null): CongregationListQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: toPositiveInt(status),
})

/** The masters as select options ("Name (Abbreviation)"). */
export const toMasterOptions = (masters: readonly CongregationMasterOption[]) =>
  masters.map((master) => ({ value: String(master.id), label: master.abbreviation ? `${master.name} (${master.abbreviation})` : master.name }))

/** The provinces as select options. */
export const toProvinceOptions = (provinces: readonly CongregationProvinceOption[]) => provinces.map((province) => ({ value: String(province.id), label: province.name }))

/** The empty Add Congregation dialog. */
export const EMPTY_PRESENCE: CongregationPresenceFormValues = Object.freeze({ congregationId: '', provinceId: '', arrivedOn: '' })

/** The empty Request New Congregation dialog. */
export const EMPTY_REQUEST: CongregationRequestFormValues = Object.freeze({ name: '', abbreviation: '', provinceName: '', website: '', notes: '', canonicalRight: '1', instituteForm: '1', isClerical: '' })

/** The body of an Add Congregation call. */
export const toPresenceInput = (values: CongregationPresenceFormValues): CongregationPresenceInput => ({
  congregationId: toPositiveInt(values.congregationId) ?? 0,
  provinceId: toPositiveInt(values.provinceId) ?? null,
  arrivedOn: emptyToUndefined(values.arrivedOn) ?? null,
})

/** The body of a Request New Congregation call: empty optional fields are `null`; Clerical Or Lay is sent only from the Men menu (`null` for women). */
export const toRequestInput = (values: CongregationRequestFormValues, isMen: boolean): CongregationRequestInput => ({
  name: values.name.trim(),
  abbreviation: emptyToUndefined(values.abbreviation) ?? null,
  provinceName: emptyToUndefined(values.provinceName) ?? null,
  website: emptyToUndefined(values.website) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
  canonicalRight: toPositiveInt(values.canonicalRight) ?? 0,
  instituteForm: toPositiveInt(values.instituteForm) ?? 0,
  isClerical: isMen && values.isClerical !== '' ? values.isClerical === 'true' : null,
})

/** The tabs of the Congregation Details page. RC4 added Assignments and Away & Abroad, RC5 Works. */
export type CongregationDetailTabKey = 'profile' | 'houses' | 'members' | 'formation' | 'assignments' | 'absences' | 'works' | 'parishes' | 'documents' | 'approvals'

/** The tabs of the Member Details page (RC4 added Assignments and Away & Abroad). */
export type CongregationMemberTabKey = 'details' | 'formation' | 'assignments' | 'absences'

/** The keys of the Congregation Details tabs, to read a tab from `location.state`. */
export const CONGREGATION_DETAIL_TAB_KEYS: readonly CongregationDetailTabKey[] = ['profile', 'houses', 'members', 'formation', 'assignments', 'absences', 'works', 'parishes', 'documents', 'approvals']

/** The keys of the Member Details tabs, to read a tab from `location.state`. */
export const CONGREGATION_MEMBER_TAB_KEYS: readonly CongregationMemberTabKey[] = ['details', 'formation', 'assignments', 'absences']

/** The canonical right of a master (`dbo.Congregation.CanonicalRight`). */
export const CANONICAL_RIGHT_OPTIONS = Object.freeze([{ value: '1', label: 'Pontifical' }, { value: '2', label: 'Diocesan' }] as const)

/** The form of a master (`dbo.Congregation.InstituteForm`). */
export const INSTITUTE_FORM_OPTIONS = Object.freeze([{ value: '1', label: 'Religious Institute' }, { value: '2', label: 'Society Of Apostolic Life' }] as const)

/** Clerical or lay (men only) as radio options (the Request New Congregation dialog). */
export const CLERICAL_OPTIONS = Object.freeze([{ value: 'true', label: 'Clerical' }, { value: 'false', label: 'Lay' }] as const)

/** The text of a canonical right or form a request stated, or '-' when it did not state it (a request sent before the field existed). */
export const statedText = (options: readonly { value: string; label: string }[], value: number | null): string => (value === null ? '-' : statusText(options, value))

/** Clerical or lay, for a men's congregation (`dbo.Congregation.IsClerical`); '' when unknown. */
export const clericalText = (isClerical: boolean | null): string => (isClerical === null ? '' : isClerical ? 'Clerical' : 'Lay')

/** The link kinds of a parish link (`dbo.CongregationParish.LinkKind`); Entrusted is offered on the Men menu only. */
export const LINK_KIND_OPTIONS = Object.freeze([{ value: '1', label: 'Serves In' }, { value: '2', label: 'Entrusted' }] as const)

/** The link kinds a menu may choose. */
export const linkKindOptions = (kind: CongregationKindConfig) => (kind.canEntrust ? [...LINK_KIND_OPTIONS] : LINK_KIND_OPTIONS.filter((option) => option.value === '1'))

/** The status filter of the Parishes tab (1 current, 2 ended). */
export const PARISH_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Current' }, { value: '2', label: 'Ended' }] as const)

/** The active filter of the Houses tab. */
export const ACTIVE_OPTIONS = Object.freeze([{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }] as const)

/** The Entrusted link kind (text value of the select). */
export const LINK_KIND_ENTRUSTED_VALUE = '2'

/** The Withdrawn status (text value of the select). */
export const PRESENCE_STATUS_WITHDRAWN_VALUE = '2'

/** Lookup rows (house types, document types, houses) as select options. */
export const toLookupOptions = (rows: readonly CongregationLookupOption[]) => rows.map((row) => ({ value: String(row.id), label: row.name }))

/** Parishes as select options ("Name, City"). */
export const toParishOptions = (parishes: readonly CongregationParishOption[]) =>
  parishes.map((parish) => ({ value: String(parish.id), label: joinFilled([parish.name, parish.city]) }))

/** The edit form of a presence from the API row. */
export const toPresenceEditFormValues = (detail: CongregationPresenceDetail): CongregationPresenceEditFormValues => ({
  provinceId: idToText(detail.provinceId),
  arrivedOn: toInputDate(detail.arrivedOn),
  status: String(detail.status),
  withdrawnOn: toInputDate(detail.withdrawnOn),
  agreementSignedOn: toInputDate(detail.agreementSignedOn),
  agreementValidTo: toInputDate(detail.agreementValidTo),
  contactName: detail.contactName ?? '',
  contactEmail: detail.contactEmail ?? '',
  contactPhone: formatUsPhone(detail.contactPhone),
  notes: detail.notes ?? '',
})

/** The empty edit form (before the row is read). */
export const EMPTY_PRESENCE_EDIT: CongregationPresenceEditFormValues = Object.freeze({
  provinceId: '', arrivedOn: '', status: '1', withdrawnOn: '', agreementSignedOn: '', agreementValidTo: '', contactName: '', contactEmail: '', contactPhone: '', notes: '',
})

/** The body of an edit save: a withdrawal date only for a withdrawn presence, empty optional fields `null`. */
export const toPresenceUpdateInput = (id: number, values: CongregationPresenceEditFormValues): CongregationPresenceUpdateInput => ({
  id,
  provinceId: toPositiveInt(values.provinceId) ?? null,
  arrivedOn: emptyToUndefined(values.arrivedOn) ?? null,
  status: toPositiveInt(values.status) ?? 1,
  withdrawnOn: values.status === PRESENCE_STATUS_WITHDRAWN_VALUE ? emptyToUndefined(values.withdrawnOn) ?? null : null,
  agreementSignedOn: emptyToUndefined(values.agreementSignedOn) ?? null,
  agreementValidTo: emptyToUndefined(values.agreementValidTo) ?? null,
  contactName: emptyToUndefined(values.contactName) ?? null,
  contactEmail: emptyToUndefined(values.contactEmail) ?? null,
  contactPhone: emptyToUndefined(values.contactPhone) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
})

/** The empty house dialog. */
export const EMPTY_HOUSE: CongregationHouseFormValues = Object.freeze({
  name: '', houseTypeId: '', parishId: '', bishopConsentOn: '', establishedOn: '', closedOn: '', addressLine1: '', addressLine2: '', city: '', zipCode: '', phone: '', email: '', notes: '', isActive: true,
})

/** The house dialog from the API row. */
export const toHouseFormValues = (house: CongregationHouseDetail): CongregationHouseFormValues => ({
  name: house.name,
  houseTypeId: idToText(house.houseTypeId),
  parishId: idToText(house.parishId),
  bishopConsentOn: toInputDate(house.bishopConsentOn),
  establishedOn: toInputDate(house.establishedOn),
  closedOn: toInputDate(house.closedOn),
  addressLine1: house.addressLine1 ?? '',
  addressLine2: house.addressLine2 ?? '',
  city: house.city ?? '',
  zipCode: formatUsZip(house.zipCode),
  phone: formatUsPhone(house.phone),
  email: house.email ?? '',
  notes: house.notes ?? '',
  isActive: house.isActive,
})

/** The fields of a house save; the country and state of an edited house are kept as they were read (the dialog does not edit them). */
export const toHouseFields = (values: CongregationHouseFormValues, existing?: CongregationHouseDetail): CongregationHouseFields => ({
  name: values.name.trim(),
  houseTypeId: toPositiveInt(values.houseTypeId) ?? 0,
  parishId: toPositiveInt(values.parishId) ?? null,
  bishopConsentOn: emptyToUndefined(values.bishopConsentOn) ?? null,
  establishedOn: emptyToUndefined(values.establishedOn) ?? null,
  closedOn: emptyToUndefined(values.closedOn) ?? null,
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: emptyToUndefined(values.city) ?? null,
  stateId: existing?.stateId ?? null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  countryId: existing?.countryId ?? null,
  phone: emptyToUndefined(values.phone) ?? null,
  email: emptyToUndefined(values.email) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
  isActive: values.isActive,
})

/** The query of the Houses tab. */
export const toHouseQuery = (presenceId: number, state: TableState, active: string | null): CongregationHouseQuery => ({
  presenceId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  isActive: active === null ? undefined : active === 'true',
})

/** The empty parish link dialog. */
export const EMPTY_PARISH_LINK: CongregationParishFormValues = Object.freeze({ parishId: '', linkKind: '1', startedOn: '', agreementValidTo: '', notes: '' })

/** The parish link dialog from the list row. */
export const toParishFormValues = (link: CongregationParishLink): CongregationParishFormValues => ({
  parishId: idToText(link.parishId),
  linkKind: String(link.linkKind),
  startedOn: toInputDate(link.startedOn),
  agreementValidTo: toInputDate(link.agreementValidTo),
  notes: link.notes ?? '',
})

/** The fields of a parish link save: the agreement date only on an Entrusted link. */
export const toParishFields = (values: CongregationParishFormValues): CongregationParishFields => ({
  linkKind: toPositiveInt(values.linkKind) ?? 1,
  startedOn: values.startedOn,
  agreementValidTo: values.linkKind === LINK_KIND_ENTRUSTED_VALUE ? emptyToUndefined(values.agreementValidTo) ?? null : null,
  notes: emptyToUndefined(values.notes) ?? null,
})

/** The query of the Parishes tab. */
export const toParishQuery = (presenceId: number, state: TableState, linkKind: string | null, status: string | null): CongregationParishQuery => ({
  presenceId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  linkKind: toPositiveInt(linkKind),
  status: toPositiveInt(status),
})

/** The empty Upload Document dialog. */
export const EMPTY_DOCUMENT: CongregationDocumentFormValues = Object.freeze({ documentTypeId: '', title: '', houseId: '', documentDate: '', validTo: '' })

/** The multipart body of an upload. */
export const toDocumentInput = (presenceId: number, values: CongregationDocumentFormValues, file: File): CongregationDocumentInput => ({
  presenceId,
  houseId: toPositiveInt(values.houseId) ?? null,
  documentTypeId: toPositiveInt(values.documentTypeId) ?? 0,
  title: values.title.trim(),
  documentDate: emptyToUndefined(values.documentDate) ?? null,
  validTo: emptyToUndefined(values.validTo) ?? null,
  file,
})

/** The query of the Documents tab. */
export const toDocumentQuery = (presenceId: number, state: TableState, documentTypeId: string | null): CongregationDocumentQuery => ({
  presenceId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  documentTypeId: toPositiveInt(documentTypeId),
})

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

/** The kind of a member, derived by the API (1 Priest, 2 Brother, 3 Seminarian, 4 Sister). */
export const MEMBER_KIND_OPTIONS = Object.freeze([
  { value: '1', label: 'Priest' },
  { value: '2', label: 'Brother' },
  { value: '3', label: 'Seminarian' },
  { value: '4', label: 'Sister' },
] as const)

/** The Seminarian kind (`CongregationMemberKind`). */
export const MEMBER_KIND_SEMINARIAN = 3

/** The Sister kind (`CongregationMemberKind`). */
export const MEMBER_KIND_SISTER = 4

/** The badge tone of a member status: active and in formation green, retired / infirm / exclaustrated amber, left and deceased grey. */
export const memberStatusTone = (status: number): 'success' | 'warning' | 'neutral' => (status <= 2 ? 'success' : status <= 5 ? 'warning' : 'neutral')

/** The display name of a member or a person option ("First Last"). */
export const memberName = (person: { firstName: string; lastName: string }): string => joinFilled([person.firstName, person.lastName], ' ')

/** The query of the Members tab (status and House filters). */
export const toMemberQuery = (presenceId: number, state: TableState, memberStatus: string | null, houseId: string | null = null): CongregationMemberQuery => ({
  presenceId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  memberStatus: toPositiveInt(memberStatus),
  houseId: toPositiveInt(houseId),
})

/** The select value of a person option: `r:{id}` for a religious person, `u:{id}` for a pastor. */
export const personValue = (person: { religiousPersonId: number | null; userId: number | null }): string =>
  person.userId === null ? `r:${String(person.religiousPersonId ?? 0)}` : `u:${String(person.userId)}`

/** The persons as select options ("First Last (Kind)"). */
export const toPersonOptions = (persons: readonly CongregationMemberPersonOption[]) =>
  persons.map((person) => ({ value: personValue(person), label: `${memberName(person)} (${statusText(MEMBER_KIND_OPTIONS, person.memberKind)})` }))

/** The person of the Add Member dialog as the two identifiers the API takes (exactly one is set). */
export const toPersonIds = (value: string): { religiousPersonId: number | null; userId: number | null } => {
  const id = toPositiveInt(value.slice(2)) ?? null
  return value.startsWith('u:') ? { religiousPersonId: null, userId: id } : { religiousPersonId: id, userId: null }
}

/** The empty member fields (status Active). */
export const EMPTY_MEMBER: CongregationMemberFormValues = Object.freeze({ entryDate: '', firstProfessionDate: '', perpetualProfessionDate: '', memberStatus: '1', statusDate: '', notes: '' })

/** The empty Add Member dialog. */
export const EMPTY_MEMBER_ADD: CongregationMemberAddFormValues = Object.freeze({ ...EMPTY_MEMBER, person: '' })

/** The member fields from the API row. */
export const toMemberFormValues = (member: CongregationMemberDetail): CongregationMemberFormValues => ({
  entryDate: toInputDate(member.entryDate),
  firstProfessionDate: toInputDate(member.firstProfessionDate),
  perpetualProfessionDate: toInputDate(member.perpetualProfessionDate),
  memberStatus: String(member.memberStatus),
  statusDate: toInputDate(member.statusDate),
  notes: member.notes ?? '',
})

/** The member fields of a save: empty optional fields are `null`. */
export const toMemberFields = (values: CongregationMemberFormValues): CongregationMemberFields => ({
  entryDate: emptyToUndefined(values.entryDate) ?? null,
  firstProfessionDate: emptyToUndefined(values.firstProfessionDate) ?? null,
  perpetualProfessionDate: emptyToUndefined(values.perpetualProfessionDate) ?? null,
  memberStatus: toPositiveInt(values.memberStatus) ?? 1,
  statusDate: emptyToUndefined(values.statusDate) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
})

/** The query of the Formation tab. */
export const toFormationQuery = (presenceId: number, state: TableState, formationStageId: string | null): CongregationFormationQuery => ({
  presenceId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  formationStageId: toPositiveInt(formationStageId),
})

/** The edit route of the person form that holds a member's formation rows, with the id it takes in `location.state`. */
export interface PersonFormTarget {
  path: string
  id: number
}

/**
 * The person form of a member (the Edit link of the Formation tab): a pastor opens the Pastors form (`/edit-priest`, his user id), a seminarian the Seminarians form, a
 * sister the Religious Women form and any other religious man the Religious Men form; `undefined` when the member has no person id.
 */
export const personFormTarget = (member: { religiousPersonId: number | null; userId: number | null; memberKind: number }): PersonFormTarget | undefined => {
  if (member.userId !== null) return { path: '/edit-priest', id: member.userId }
  if (member.religiousPersonId === null) return undefined
  const path = member.memberKind === MEMBER_KIND_SEMINARIAN ? '/edit-seminarian' : member.memberKind === MEMBER_KIND_SISTER ? '/edit-religious-woman' : '/edit-religious-man'
  return { path, id: member.religiousPersonId }
}

/*
 * RC4: assignments (RC7) and absences (RC8). The kinds, statuses and dates are previews; the API decides (the target in the diocese, the role of the kind, one current
 * residence, no overlapping absences) and derives the statuses on the server date.
 */

/** Where an Assignments or Away & Abroad tab lists: every member of a presence (Congregation Details), or one member (Member Details). */
export type CongregationScope = { presenceId: number; memberId?: undefined } | { presenceId: number; memberId: number }

/** The assignment kinds (`dbo.CongregationAssignment.AssignmentKind`). */
export const ASSIGNMENT_KIND_OPTIONS = Object.freeze([
  { value: '1', label: 'Residence' },
  { value: '2', label: 'Congregation Work' },
  { value: '3', label: 'Parish Institution' },
  { value: '4', label: 'Parish Ministry' },
  { value: '5', label: 'Diocesan Institution Or Office' },
  { value: '6', label: 'Other / External' },
] as const)

/** The kinds whose place is chosen from a list (house, congregation work, parish institution, parish). */
export const ASSIGNMENT_KIND_RESIDENCE = '1'
export const ASSIGNMENT_KIND_WORK = '2'
export const ASSIGNMENT_KIND_INSTITUTION = '3'
export const ASSIGNMENT_KIND_PARISH = '4'

/** The kinds whose place is free text (5 Diocesan Institution Or Office, 6 Other / External); only kind 6 has a country. */
export const ASSIGNMENT_KIND_OFFICE = '5'
export const ASSIGNMENT_KIND_EXTERNAL = '6'

/** True when the place of the kind is chosen from the target list. */
export const isListKind = (kind: string): boolean => kind === ASSIGNMENT_KIND_RESIDENCE || kind === ASSIGNMENT_KIND_WORK || kind === ASSIGNMENT_KIND_INSTITUTION || kind === ASSIGNMENT_KIND_PARISH

/** True when the place of the kind is a typed name. */
export const isPlaceKind = (kind: string): boolean => kind === ASSIGNMENT_KIND_OFFICE || kind === ASSIGNMENT_KIND_EXTERNAL

/** The role Other (`dbo.CongregationRole.Id` 19): it needs a role note. */
export const ROLE_OTHER_VALUE = '19'

/** The status filter of the Assignments tab (the API: 1 Current, 2 Ending In 30 Days, 3 Overdue, 4 Ended). */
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

/** The status filter of the Away & Abroad tab (2 Away Now also lists the overdue). */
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

/** The ended assignment status (no End action) and the returned absence status (no Record Return action). */
export const ASSIGNMENT_STATUS_ENDED = 4
export const ABSENCE_STATUS_RETURNED = 4

/** The place of an assignment as one text ("Name, Detail"). */
export const assignmentPlace = (row: { targetName: string | null; targetDetail: string | null; placeCountryName: string | null }): string =>
  joinFilled([row.targetName, row.targetDetail, row.placeCountryName])

/** The role of an assignment ("Role (Note)"). */
export const assignmentRole = (row: { roleName: string; roleNote: string | null }): string => (row.roleNote ? `${row.roleName} (${row.roleNote})` : row.roleName)

/** The targets as select options ("Name, Detail"). */
export const toTargetOptions = (targets: readonly CongregationAssignmentTarget[]) => targets.map((target) => ({ value: String(target.id), label: joinFilled([target.name, target.detail]) }))

/** The query of an Assignments tab. */
export const toAssignmentQuery = (scope: CongregationScope, state: TableState, kind: string | null, status: string | null): CongregationAssignmentQuery => ({
  ...(scope.memberId === undefined ? { presenceId: scope.presenceId } : { memberId: scope.memberId }),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  assignmentKind: toPositiveInt(kind),
  status: toPositiveInt(status),
})

/** The empty assignment dialog (a residence, not temporary). */
export const EMPTY_ASSIGNMENT: CongregationAssignmentFormValues = Object.freeze({
  memberId: '', assignmentKind: '1', targetId: '', placeName: '', placeCity: '', placeCountryId: '', roleId: '', roleNote: '', isTemporary: false, expectedEndDate: '', startDate: '', notes: '',
})

/** The target id of a row for the dialog's place select. */
const targetIdOf = (row: CongregationAssignment): number | null =>
  (row.assignmentKind === 1 ? row.houseId : row.assignmentKind === 2 ? row.workId : row.assignmentKind === 3 ? row.parishInstitutionId : row.assignmentKind === 4 ? row.parishId : null)

/** The assignment dialog from the list row. */
export const toAssignmentFormValues = (row: CongregationAssignment): CongregationAssignmentFormValues => ({
  memberId: String(row.memberId),
  assignmentKind: String(row.assignmentKind),
  targetId: idToText(targetIdOf(row)),
  placeName: row.placeName ?? '',
  placeCity: row.placeCity ?? '',
  placeCountryId: idToText(row.placeCountryId),
  roleId: String(row.roleId),
  roleNote: row.roleNote ?? '',
  isTemporary: row.isTemporary,
  expectedEndDate: toInputDate(row.expectedEndDate),
  startDate: toInputDate(row.startDate),
  notes: row.notes ?? '',
})

/** The fields of an assignment save: only the target columns of the kind, the expected end only when temporary, the role note only when given. */
export const toAssignmentFields = (values: CongregationAssignmentFormValues): CongregationAssignmentFields => {
  const kind = values.assignmentKind
  const target = toPositiveInt(values.targetId) ?? null
  return {
    assignmentKind: toPositiveInt(kind) ?? 1,
    houseId: kind === ASSIGNMENT_KIND_RESIDENCE ? target : null,
    workId: kind === ASSIGNMENT_KIND_WORK ? target : null,
    parishInstitutionId: kind === ASSIGNMENT_KIND_INSTITUTION ? target : null,
    parishId: kind === ASSIGNMENT_KIND_PARISH ? target : null,
    placeName: isPlaceKind(kind) ? emptyToUndefined(values.placeName) ?? null : null,
    placeCity: isPlaceKind(kind) ? emptyToUndefined(values.placeCity) ?? null : null,
    placeCountryId: kind === ASSIGNMENT_KIND_EXTERNAL ? toPositiveInt(values.placeCountryId) ?? null : null,
    roleId: toPositiveInt(values.roleId) ?? 0,
    roleNote: emptyToUndefined(values.roleNote) ?? null,
    isTemporary: values.isTemporary,
    expectedEndDate: values.isTemporary ? emptyToUndefined(values.expectedEndDate) ?? null : null,
    startDate: values.startDate,
    notes: emptyToUndefined(values.notes) ?? null,
  }
}

/** The query of an Away & Abroad tab. */
export const toAbsenceQuery = (scope: CongregationScope, state: TableState, status: string | null): CongregationAbsenceQuery => ({
  ...(scope.memberId === undefined ? { presenceId: scope.presenceId } : { memberId: scope.memberId }),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: toPositiveInt(status),
})

/** The empty absence dialog; the country defaults to the diocese's. */
export const emptyAbsence = (dioceseCountryId: number | null | undefined): CongregationAbsenceFormValues => ({
  memberId: '', absencePurposeId: '', countryId: idToText(dioceseCountryId ?? null), city: '', hostInstitution: '', addressAbroad: '', contactPhone: '', contactEmail: '',
  startDate: '', expectedReturnDate: '', returnDate: '', notes: '',
})

/** The absence dialog from the list row. */
export const toAbsenceFormValues = (row: CongregationAbsence): CongregationAbsenceFormValues => ({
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
export const toAbsenceFields = (values: CongregationAbsenceFormValues): CongregationAbsenceFields => ({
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

/** Members as select options ("Last, First") for the dialogs opened from Congregation Details. */
export const toMemberOptions = (members: readonly { id: number; firstName: string; lastName: string }[]) =>
  members.map((member) => ({ value: String(member.id), label: joinFilled([member.lastName, member.firstName]) }))

/*
 * RC5: the works of a presence. The API decides whether the parish and the parish institution are of the diocese (it sets the parish of a work given only its institution).
 */

/** The empty work dialog. */
export const EMPTY_WORK: CongregationWorkFormValues = Object.freeze({
  name: '', workTypeId: '', parishId: '', parishInstitutionId: '', startedOn: '', endedOn: '', addressLine1: '', addressLine2: '', city: '', zipCode: '', phone: '', email: '', website: '', notes: '',
  isActive: true,
})

/** The work dialog from the API row. */
export const toWorkFormValues = (work: CongregationWorkDetail): CongregationWorkFormValues => ({
  name: work.name,
  workTypeId: idToText(work.workTypeId),
  parishId: idToText(work.parishId),
  parishInstitutionId: idToText(work.parishInstitutionId),
  startedOn: toInputDate(work.startedOn),
  endedOn: toInputDate(work.endedOn),
  addressLine1: work.addressLine1 ?? '',
  addressLine2: work.addressLine2 ?? '',
  city: work.city ?? '',
  zipCode: formatUsZip(work.zipCode),
  phone: formatUsPhone(work.phone),
  email: work.email ?? '',
  website: work.website ?? '',
  notes: work.notes ?? '',
  isActive: work.isActive,
})

/** The fields of a work save; the country and state of an edited work are kept as they were read (the dialog does not edit them). */
export const toWorkFields = (values: CongregationWorkFormValues, existing?: CongregationWorkDetail): CongregationWorkFields => ({
  name: values.name.trim(),
  workTypeId: toPositiveInt(values.workTypeId) ?? 0,
  parishId: toPositiveInt(values.parishId) ?? null,
  parishInstitutionId: toPositiveInt(values.parishInstitutionId) ?? null,
  startedOn: emptyToUndefined(values.startedOn) ?? null,
  endedOn: emptyToUndefined(values.endedOn) ?? null,
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: emptyToUndefined(values.city) ?? null,
  stateId: existing?.stateId ?? null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  countryId: existing?.countryId ?? null,
  phone: emptyToUndefined(values.phone) ?? null,
  email: emptyToUndefined(values.email) ?? null,
  website: emptyToUndefined(values.website) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
  isActive: values.isActive,
})

/** The query of the Works tab. */
export const toWorkQuery = (presenceId: number, state: TableState, active: string | null, workTypeId: string | null): CongregationWorkQuery => ({
  presenceId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  isActive: active === null ? undefined : active === 'true',
  workTypeId: toPositiveInt(workTypeId),
})

/** The approval statuses of the Approvals inbox (RC8): 1 Pending, 2 Approved, 3 Declined. */
export const APPROVAL_STATUS_OPTIONS = Object.freeze([{ value: '1', label: 'Pending' }, { value: '2', label: 'Approved' }, { value: '3', label: 'Declined' }] as const)

/** The item kinds of the Approvals inbox (RC8): 1 Assignment, 2 Parish Link. */
export const APPROVAL_ITEM_KIND_OPTIONS = Object.freeze([{ value: '1', label: 'Assignment' }, { value: '2', label: 'Parish Link' }] as const)

/** The Pending status (text value of the select): the default filter of the inbox. */
export const APPROVAL_STATUS_PENDING_VALUE = '1'

/** The tabs whose records the congregation manages in its portal once it has an active portal user (RC20): the diocese only reads them. */
export const PORTAL_MANAGED_TABS: readonly CongregationDetailTabKey[] = ['houses', 'members', 'formation', 'assignments', 'absences', 'works']

/** Builds the query of the Approvals inbox from the table state and the filters (`presenceId` for the Approvals tab of one congregation). */
export const toApprovalQuery = (presenceId: number | undefined, state: TableState, itemKind: string | null, approvalStatus: string | null): CongregationApprovalQuery => ({
  presenceId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  itemKind: toPositiveInt(itemKind),
  approvalStatus: toPositiveInt(approvalStatus),
})

/** What an inbox item proposes, in words: the kind (assignment kind or link kind), the member of an assignment and the place. */
export const approvalItemKindText = (item: CongregationApprovalItem): string =>
  item.itemKind === 1 ? statusText(ASSIGNMENT_KIND_OPTIONS, item.assignmentKind ?? 0) : statusText(LINK_KIND_OPTIONS, item.linkKind ?? 0)

/** The one-line title of an inbox item for the decision dialog: "Member - Kind - Place" (the member only on an assignment). */
export const approvalItemTitle = (item: CongregationApprovalItem): string =>
  joinFilled([item.itemKind === 1 ? joinFilled([item.firstName, item.lastName], ' ') : item.congregationName, approvalItemKindText(item), item.placeName], ' - ')

/** The badge tone of an approval status: Pending warning, Approved success, Declined danger. */
export const approvalStatusTone = (status: number): 'warning' | 'success' | 'danger' => (status === 1 ? 'warning' : status === 2 ? 'success' : 'danger')
/** The record forms whose records the congregation manages in its portal (RC20): read only here while it has an active portal user. */
export const isPortalManagedForm = (form: CongregationRecordForm): boolean => PORTAL_MANAGED_TABS.includes(RECORD_FORM_TABS[form])
