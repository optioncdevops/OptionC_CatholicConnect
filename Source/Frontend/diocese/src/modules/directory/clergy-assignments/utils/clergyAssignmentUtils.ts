import { todayIsoDate } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AssignmentFilter,
  AssignmentStatus,
  AssignmentTabKey,
  ClergyAssignmentOverview,
  ClergyPerson,
  ClergyRecord,
  PostAssignment,
  PostAssignmentFormValues,
  PostAssignmentInput,
  PostTabConfig,
  PostTabKey,
  RecordTypeKey,
  TransferChoice,
  TransferMove,
  TransferReviewRow,
  TransferRow,
  TransferSelection,
  TransferTabKey,
  TransferTarget,
} from '../types/ClergyAssignment.types'
import { PARISH_PRIEST_ROLE } from '../validators/ClergyAssignment.validator'

/** The route of the page (menu "Clergy Assignments", Directory). */
export const CLERGY_ASSIGNMENT_ROUTES = Object.freeze({ page: '/clergy-assignments' } as const)

/** The tabs in the order of the page; the first is the one that opens. */
export const ASSIGNMENT_TABS: readonly { key: AssignmentTabKey; label: string }[] = [
  { key: 'parish', label: 'Parish' },
  { key: 'cluster', label: 'Cluster' },
  { key: 'institution', label: 'Institutions' },
  { key: 'study', label: 'Outside For Study' },
  { key: 'outside', label: 'Outside Clergy' },
  { key: 'office', label: 'Diocese Office' },
  { key: 'records', label: 'Clergy Records' },
]

export const DEFAULT_ASSIGNMENT_TAB: AssignmentTabKey = 'parish'

/** The first status code of a refusal: an answer at or above it is a refusal and a dialog stays open. */
const FIRST_REFUSAL_STATUS = 400

/** True when the API refused the call (a warning or an error), so the dialog that sent it stays open. */
export const isRefused = (result: { statusCode: number }): boolean => result.statusCode >= FIRST_REFUSAL_STATUS

/** The tone of the badge of each status. */
export const STATUS_TONES: Readonly<Record<AssignmentStatus, 'success' | 'warning' | 'danger' | 'neutral'>> = {
  Current: 'success',
  'Ending Soon': 'warning',
  Overdue: 'danger',
  Ended: 'neutral',
}

/** The words of each post tab: the Add button, the dialog title, the column headers and the choices of the dialog. */
export const POST_TAB_CONFIG: Readonly<Record<PostTabKey, PostTabConfig>> = {
  institution: {
    add: 'Assign To Institution',
    noun: 'Institution Assignment',
    place: 'Institution',
    role: 'Role',
    until: 'Expected End',
    endLabel: 'End Assignment',
    places: ['St. Clare Hospital', 'Holy Family Nursing Home', 'Maple Valley Catholic High School', 'Good Shepherd Retreat Center', 'Catholic Charities Center', 'Marian College', 'Bethany Hospice'],
    roles: ['Chaplain', 'Religion Teacher', 'Spiritual Director', 'Administrator', 'Board Member'],
  },
  study: {
    add: 'Send For Study',
    noun: 'Study Assignment',
    place: 'University Or Institute',
    role: 'Program',
    until: 'Expected Return',
    endLabel: 'Record Return',
    places: ['Pontifical University, Rome', 'Liturgical Institute, Rome', 'Theological Faculty, Chicago', 'School of Canon Law, Washington'],
    roles: ['Licentiate in Canon Law', 'Licentiate in Liturgy', 'Doctorate in Sacred Scripture', 'Master of Divinity', 'Sabbatical Studies'],
  },
  outside: {
    add: 'Add Outside Clergy',
    noun: 'Outside Clergy Assignment',
    place: 'Serving At Parish',
    role: 'Ministry',
    until: 'Faculties Valid Until',
    endLabel: 'End Assignment',
    places: [],
    roles: ['Parochial Vicar', 'Weekend Assistant', 'Hospital Chaplain', 'Temporary Administrator'],
  },
  office: {
    add: 'Assign To Office',
    noun: 'Diocese Office Assignment',
    place: 'Office',
    role: 'Position',
    until: 'Term Ends',
    endLabel: 'End Assignment',
    places: ['Office of the Bishop', 'Chancery', 'Tribunal', 'Vocations Office', 'Finance Office', 'Office for Worship', 'Office for Clergy'],
    roles: ['Vicar General', 'Chancellor', 'Judicial Vicar', 'Director of Vocations', 'Vicar for Clergy', 'Episcopal Vicar', 'Director'],
  },
}

/** The kinds of entry in a priest's history, as the people of the diocese call them. */
export const RECORD_TYPE_LABELS: Readonly<Record<RecordTypeKey, string>> = {
  parish: 'Parish',
  cluster: 'Cluster',
  institution: 'Institution',
  study: 'Outside For Study',
  outside: 'Outside Clergy',
  office: 'Diocese Office',
}

/** The value of the filter choice for a priest who holds no assignment. */
export const NOT_ASSIGNED_FILTER = 'none'

/** The choices of the Assignment Type filter of the Clergy Records tab. */
export const RECORD_TYPE_OPTIONS: readonly { value: string; label: string }[] = [
  ...Object.entries(RECORD_TYPE_LABELS).map(([value, label]) => ({ value, label })),
  { value: NOT_ASSIGNED_FILTER, label: 'Not Assigned' },
]

/** The choices of the Show filter of a post tab. */
export const ASSIGNMENT_FILTER_OPTIONS: readonly { value: AssignmentFilter; label: string }[] = [
  { value: 'open', label: 'Open Assignments' },
  { value: 'ended', label: 'Ended Assignments' },
  { value: 'all', label: 'All' },
]

/** The text of a parish choice that leaves the priest where he is. */
export const KEEP_CURRENT_PLACE = 'Keep Current Parish'

/** The placeholder of the Transfer To control of each transfer tab. */
export const TRANSFER_PLACEHOLDERS: Readonly<Record<TransferTabKey, string>> = { parish: 'Select New Parish', cluster: 'Select Cluster' }

/** How many rows each tab holds, for the number beside its name (the open assignments of a post tab); the Clergy Records tab shows none. */
export const tabCount = (overview: ClergyAssignmentOverview, key: AssignmentTabKey): number | null => {
  if (key === 'records') return null
  if (key === 'parish' || key === 'cluster') return overview[key].length
  return overview[key].filter((item) => item.end === null).length
}

/** The full name of a priest, for a control's label. */
export const personName = (person: { firstName: string; lastName: string }): string => `${person.firstName} ${person.lastName}`.trim()

/** The parish a priest serves (with his cluster), or the text for a priest who is not posted. */
export const currentParishText = (row: TransferRow): string => {
  const parish = row.parishName ?? 'Not Posted'
  return row.clusterName ? `${parish} (${row.clusterName})` : parish
}

/** The time in the present post, or a dash when there is none. */
export const yearsInPostText = (row: TransferRow): string => (row.yearsInPost === '' ? '-' : row.yearsInPost)

/** The `{ value, label }` options of a list of names. */
export const toNameOptions = (names: readonly string[]): { value: string; label: string }[] => names.map((name) => ({ value: name, label: name }))

/** The parishes or clusters a priest may be moved to: every one except where he serves now. */
export const transferTargets = (row: TransferRow, kind: TransferTabKey, parishOptions: readonly string[], clusterOptions: readonly TransferTarget[]): { value: string; label: string }[] =>
  kind === 'cluster'
    ? clusterOptions.filter((cluster) => cluster.value !== row.clusterName).map((cluster) => ({ value: cluster.value, label: cluster.label }))
    : toNameOptions(parishOptions.filter((name) => name !== row.parishName))

/** True when another priest of the transfer is already made parish priest of the parish. */
const parishPriestTaken = (selection: TransferSelection, parishName: string, exceptId: number): boolean =>
  [...selection.entries()].some(([id, choice]) => id !== exceptId && choice.parishName === parishName && choice.roleName === PARISH_PRIEST_ROLE)

/** The choices after a parish or cluster is picked for a priest: the empty choice removes the move; a first choice keeps the present role unless the parish already has a parish priest. */
export const withTransferTarget = (selection: TransferSelection, row: TransferRow, kind: TransferTabKey, targetName: string, clusterOptions: readonly TransferTarget[]): TransferSelection => {
  const next = new Map(selection)
  const parishName = kind === 'cluster' ? (clusterOptions.find((cluster) => cluster.value === targetName)?.parishName ?? '') : targetName
  if (targetName === '' || parishName === '') {
    next.delete(row.id)
    return next
  }
  const role = selection.get(row.id)?.roleName ?? row.roleName
  next.set(row.id, { kind, targetName, parishName, roleName: role === PARISH_PRIEST_ROLE && parishPriestTaken(selection, parishName, row.id) ? 'Pastor' : role })
  return next
}

/** The choices after a role is picked for a priest who is being moved. */
export const withTransferRole = (selection: TransferSelection, row: TransferRow, roleName: string): TransferSelection => {
  const choice = selection.get(row.id)
  return choice ? new Map(selection).set(row.id, { ...choice, roleName }) : selection
}

/** The roles a moved priest may take: every role, and not Parish Priest where another priest of the transfer already takes it in the same parish. */
export const roleChoices = (selection: TransferSelection, row: TransferRow, roleOptions: readonly string[]): { value: string; label: string }[] => {
  const choice = selection.get(row.id)
  const taken = choice !== undefined && parishPriestTaken(selection, choice.parishName, row.id)
  return toNameOptions(roleOptions.filter((role) => !(taken && role === PARISH_PRIEST_ROLE)))
}

/** The moves of the choices, in the order they were made. */
export const toTransferMoves = (selection: TransferSelection): TransferMove[] =>
  [...selection.entries()].map(([clergyId, choice]: [number, TransferChoice]) => ({ clergyId, kind: choice.kind, targetName: choice.targetName, roleName: choice.roleName }))

/** The parish the move ends in, for the one-parish-priest check. */
export const moveParish = (selection: TransferSelection, move: TransferMove): string => selection.get(move.clergyId)?.parishName ?? move.targetName

/** The lines of the review of a transfer. */
export const toTransferReview = (selection: TransferSelection, rows: readonly TransferRow[]): TransferReviewRow[] =>
  [...selection.entries()].flatMap(([id, choice]) => {
    const row = rows.find((item) => item.id === id)
    return row ? [{ clergyId: id, name: personName(row), fromParish: currentParishText(row), fromRole: row.roleName, toParish: choice.kind === 'cluster' ? `Cluster: ${choice.targetName}` : choice.targetName, toRole: choice.roleName }] : []
  })

/** True when an assignment belongs to the filter of a post tab. */
export const matchesAssignmentFilter = (item: PostAssignment, filter: AssignmentFilter): boolean => filter === 'all' || (filter === 'open') === (item.end === null)

/** True when a clergy record belongs to the chosen assignment type ('' is every type). */
export const matchesRecordType = (record: ClergyRecord, type: string): boolean =>
  type === '' || (type === NOT_ASSIGNED_FILTER ? record.types.length === 0 : record.types.some((item) => item === type))

/** The text of the assignment types of a record. */
export const recordTypeLabels = (record: ClergyRecord): string => record.types.map((type) => RECORD_TYPE_LABELS[type]).join(', ') || 'Not Assigned'

/** The places to choose from in the dialog of a tab: the fixed list of the tab, or the parishes of the diocese for the outside clergy. */
export const placeChoices = (type: PostTabKey, parishOptions: readonly string[]): { value: string; label: string }[] =>
  toNameOptions(type === 'outside' ? parishOptions : POST_TAB_CONFIG[type].places)

/** The priests of the add dialog, each with his parish. */
export const personChoices = (people: readonly ClergyPerson[]): { value: string; label: string }[] =>
  people.map((person) => ({ value: String(person.id), label: `${person.name} (${person.parish ?? 'Not Posted'})` }))

/** The starting values of the add dialog: today as the start date, and the parish post kept except for a study assignment. */
export const emptyAssignmentForm = (type: PostTabKey): PostAssignmentFormValues => ({
  userId: '', person: '', home: '', place: '', role: '', city: '', country: '', start: todayIsoDate(), expectedEnd: '', goodStandingOn: '', keepsPost: type !== 'study', notes: '',
})

/** The values of the edit dialog from the assignment chosen. */
export const toAssignmentForm = (item: PostAssignment): PostAssignmentFormValues => ({
  userId: item.userId === null ? '' : String(item.userId),
  person: item.userId === null ? item.name : '',
  home: item.home,
  place: item.place,
  role: item.role,
  city: item.city,
  country: item.country,
  start: item.start,
  expectedEnd: item.expectedEnd ?? '',
  goodStandingOn: item.goodStandingOn ?? '',
  keepsPost: item.keepsPost,
  notes: item.notes,
})

/** The body of the add or edit call from the form values. */
export const toAssignmentInput = (type: PostTabKey, values: PostAssignmentFormValues, editing?: PostAssignment): PostAssignmentInput => ({
  ...(editing ? { id: editing.id } : {}),
  type,
  userId: type === 'outside' ? null : (editing?.userId ?? toPositiveInt(values.userId) ?? null),
  person: type === 'outside' ? values.person.trim() : '',
  home: type === 'outside' ? values.home.trim() : '',
  place: values.place,
  role: values.role,
  city: type === 'study' ? values.city.trim() : '',
  country: type === 'study' ? values.country.trim() : '',
  start: values.start,
  expectedEnd: values.expectedEnd === '' ? null : values.expectedEnd,
  goodStandingOn: type === 'outside' && values.goodStandingOn !== '' ? values.goodStandingOn : null,
  keepsPost: type !== 'study' && values.keepsPost,
  notes: values.notes.trim(),
})

/** The warning shown when the chosen priest leaves his parish post: a study assignment, or any assignment with "Keeps Current Parish Post" unticked; empty when nothing ends. */
export const parishPostWarning = (person: ClergyPerson | undefined, type: PostTabKey, keepsPost: boolean): string => {
  if (!person?.parish || (type !== 'study' && keepsPost)) return ''
  return `${person.name} leaves ${person.parish} on the start date.${person.isParishPriest ? ' The parish will then have no parish priest.' : ''}`
}
