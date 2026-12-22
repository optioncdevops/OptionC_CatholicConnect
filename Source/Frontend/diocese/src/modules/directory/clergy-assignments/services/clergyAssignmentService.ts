import type { ApiResult } from '@app/api/unwrapEnvelope'
import { shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import type {
  AssignmentStatus,
  ClergyAssignmentOverview,
  ClergyHistoryEntry,
  ClergyPerson,
  ClergyRecord,
  ClergyTransferInput,
  PostAssignment,
  PostAssignmentInput,
  PostTabKey,
  RecordTypeKey,
  TransferRow,
  TransferTarget,
} from '../types/ClergyAssignment.types'
import { SAMPLE_ASSIGNMENTS, SAMPLE_CLUSTERS, SAMPLE_PARISH_OPTIONS, SAMPLE_ROLE_OPTIONS, SAMPLE_STUDY_PEOPLE, SAMPLE_TRANSFER_ROWS, type SeedAssignment } from './clergyAssignmentSampleData'

/** The answers of the prototype; the API will send the same statuses and messages (rule F-11). */
const OK = 200
const REFUSED = 400
const MESSAGES = Object.freeze({
  transferred: 'Transferred Successfully.',
  saved: 'Saved Successfully.',
  updated: 'Updated Successfully.',
  duplicate: 'This Priest Already Holds An Open Assignment There.',
  parishPriest: 'Only One Parish Priest Can Be Assigned To A Parish.',
} as const)

const PARISH_PRIEST = 'Parish Priest'
const NOT_ASSIGNED = 'Not Assigned'
const NEW_POST_TEXT = 'Less Than A Month'
/** The days in which an open assignment counts as "Ending Soon". */
const ENDING_SOON_DAYS = 60

/** One line of a priest's parish history, kept apart from the assignments. */
interface StoredHistory {
  key: string
  personId: number
  type: 'parish' | 'cluster'
  place: string
  role: string
  start: string
  end: string | null
}

/** An assignment as stored: the name, the status and the parish post are worked out when it is read. */
type StoredAssignment = Omit<PostAssignment, 'name' | 'status' | 'postText'> & { person: string }

interface Store {
  people: TransferRow[]
  history: StoredHistory[]
  assignments: StoredAssignment[]
  clusters: TransferTarget[]
  nextAssignmentId: number
  nextHistoryId: number
}

const answer = <T>(data: T, statusMessage = '', statusCode = OK): Promise<ApiResult<T>> => Promise.resolve({ data, statusCode, statusMessage })

const fullName = (person: { firstName: string; lastName: string }): string => `${person.firstName} ${person.lastName}`

/** Open (not ended) assignments first, then by name. */
const byOpenThenName = (a: { end: string | null; name: string }, b: { end: string | null; name: string }): number =>
  (a.end === null ? 0 : 1) - (b.end === null ? 0 : 1) || a.name.localeCompare(b.name)

/** The status of an assignment from its dates: ended, overdue (the expected end has passed), ending soon (within 60 days) or current. */
const statusOf = (item: { end: string | null; expectedEnd: string | null }, today: string): AssignmentStatus => {
  if (item.end) return 'Ended'
  if (item.expectedEnd && item.expectedEnd < today) return 'Overdue'
  if (item.expectedEnd && item.expectedEnd <= shiftIsoDate(today, 0, ENDING_SOON_DAYS)) return 'Ending Soon'
  return 'Current'
}

/** The working copy of the prototype data, built once: a transfer or an assignment changes it, so the lists show the change after they are refreshed. */
const createStore = (): Store => {
  const today = todayIsoDate()
  const ago = (days: number): string => shiftIsoDate(today, 0, -days)
  const people: TransferRow[] = [...SAMPLE_TRANSFER_ROWS, ...SAMPLE_STUDY_PEOPLE].map((row) => ({ ...row }))
  const clusters: TransferTarget[] = []
  for (const cluster of SAMPLE_CLUSTERS) {
    const leader = people.find((person) => person.id === cluster.priestId)
    if (!leader?.parishName) continue
    leader.clusterName = cluster.name
    clusters.push({ value: cluster.name, label: `${cluster.name} - ${leader.parishName}`, parishName: leader.parishName })
  }

  const history: StoredHistory[] = []
  let nextHistoryId = 1
  people.forEach((person, index) => {
    if (!person.parishName) return
    const start = ago(40 + ((person.id * 137) % 3400))
    history.push({ key: `p${String(nextHistoryId++)}`, personId: person.id, type: person.clusterName ? 'cluster' : 'parish', place: person.parishName, role: person.roleName, start, end: null })
    if (index % 3 === 0) {
      history.push({ key: `p${String(nextHistoryId++)}`, personId: person.id, type: 'parish', place: SAMPLE_PARISH_OPTIONS[(index * 7) % SAMPLE_PARISH_OPTIONS.length] ?? person.parishName, role: 'Associate Pastor', start: shiftIsoDate(start, 0, -1400), end: start })
    }
  })

  const assignments: StoredAssignment[] = SAMPLE_ASSIGNMENTS.map((seed: SeedAssignment, index) => ({
    id: index + 1,
    type: seed.type,
    userId: seed.userId,
    person: seed.person ?? '',
    home: seed.home ?? '',
    place: seed.place,
    role: seed.role,
    city: seed.city ?? '',
    country: seed.country ?? '',
    start: ago(seed.startAgoDays),
    expectedEnd: seed.expectedEndInDays === null ? null : shiftIsoDate(today, 0, seed.expectedEndInDays),
    end: seed.endedAgoDays === undefined ? null : ago(seed.endedAgoDays),
    goodStandingOn: seed.standingAgoDays === undefined ? null : ago(seed.standingAgoDays),
    keepsPost: seed.keepsPost ?? true,
    notes: '',
  }))
  const store: Store = { people, history, assignments, clusters, nextAssignmentId: assignments.length + 1, nextHistoryId }
  for (const item of assignments) {
    if (item.userId !== null && !item.keepsPost && !item.end) endParishPost(store, item.userId, item.start)
  }
  return store
}

/** The person of an id. */
const personOf = (store: Store, id: number | null): TransferRow | undefined => (id === null ? undefined : store.people.find((person) => person.id === id))

/** The priest's name for an assignment: a diocesan priest by id, an outside priest by the name typed. */
const nameOf = (store: Store, item: StoredAssignment): string => {
  const person = personOf(store, item.userId)
  return person ? fullName(person) : item.person
}

/** True while the priest is away on an open study assignment. */
const isStudying = (store: Store, id: number): boolean => store.assignments.some((item) => item.userId === id && item.type === 'study' && !item.end)

/** Ends the priest's parish post on the given day: he is no longer posted. */
function endParishPost(store: Store, id: number, day: string): void {
  const person = personOf(store, id)
  if (!person?.parishName) return
  for (const entry of store.history) if (entry.personId === id && !entry.end) entry.end = day
  Object.assign(person, { parishName: null, clusterName: null, yearsInPost: '' })
}

/** The assignments of a tab as the page shows them. */
const postRows = (store: Store, type: PostTabKey, today: string): PostAssignment[] =>
  store.assignments
    .filter((item) => item.type === type)
    .map((item): PostAssignment => {
      const person = personOf(store, item.userId)
      return {
        ...item,
        name: nameOf(store, item),
        status: statusOf(item, today),
        postText: item.userId === null ? '' : item.end ? '-' : (person?.parishName ?? 'None'),
      }
    })
    .sort(byOpenThenName)

/** The priests of a transfer tab, sorted by first name. */
const transferRows = (rows: TransferRow[]): TransferRow[] => rows.map((row) => ({ ...row })).sort((a, b) => fullName(a).localeCompare(fullName(b)))

/** The clergy records: every diocesan priest with his parish history and assignments, and each outside priest on his own. */
const recordRows = (store: Store, today: string): ClergyRecord[] => {
  const build = (id: string, name: string, home: string, entries: ClergyHistoryEntry[]): ClergyRecord => {
    const history = [...entries].sort((a, b) => (a.end === null ? 0 : 1) - (b.end === null ? 0 : 1) || b.start.localeCompare(a.start))
    const open = history.filter((entry) => entry.end === null)
    const types: RecordTypeKey[] = [...new Set(open.map((entry) => entry.type))]
    return { id, name, home, types, current: open.map((entry) => `${entry.role}, ${entry.place}`).join('; ') || NOT_ASSIGNED, since: open[0]?.start ?? null, history }
  }
  const assignmentEntry = (item: StoredAssignment): ClergyHistoryEntry => ({ key: `a${String(item.id)}`, type: item.type, place: item.place, role: item.role, start: item.start, end: item.end, status: statusOf(item, today) })
  const home = 'Diocese of Maple Valley'
  const diocesan = [...store.people]
    .sort((a, b) => fullName(a).localeCompare(fullName(b)))
    .map((person) => build(
      String(person.id),
      fullName(person),
      home,
      [
        ...store.history.filter((entry) => entry.personId === person.id).map((entry): ClergyHistoryEntry => ({ key: entry.key, type: entry.type, place: entry.place, role: entry.role, start: entry.start, end: entry.end, status: entry.end ? 'Ended' : 'Current' })),
        ...store.assignments.filter((item) => item.userId === person.id).map(assignmentEntry),
      ],
    ))
  const outside = store.assignments.filter((item) => item.userId === null).map((item) => build(`o${String(item.id)}`, nameOf(store, item), item.home, [assignmentEntry(item)]))
  return [...diocesan, ...outside]
}

/** The priests who can be given an assignment: everyone who is not away studying. */
const peopleOptions = (store: Store): ClergyPerson[] =>
  store.people
    .filter((person) => !isStudying(store, person.id))
    .map((person) => ({ id: person.id, name: fullName(person), parish: person.parishName, isParishPriest: person.roleName === PARISH_PRIEST && person.parishName !== null }))
    .sort((a, b) => a.name.localeCompare(b.name))

const store = createStore()

/**
 * Clergy Assignments And Records. PROTOTYPE: answers from `clergyAssignmentSampleData` (no API call yet). Each method keeps the shape of the real call,
 * an `ApiResult` with the API's message (rule F-11), so the hooks and the page do not change when `httpClient` replaces the sample data.
 */
export const clergyAssignmentService = {
  /** Every list of the page: the seven tabs and the choices of the transfer and of the add dialogs. */
  getOverview: (): Promise<ApiResult<ClergyAssignmentOverview>> => {
    const today = todayIsoDate()
    return answer({
      parish: transferRows(store.people.filter((person) => !person.clusterName && !isStudying(store, person.id))),
      cluster: transferRows(store.people.filter((person) => person.clusterName)),
      institution: postRows(store, 'institution', today),
      study: postRows(store, 'study', today),
      outside: postRows(store, 'outside', today),
      office: postRows(store, 'office', today),
      records: recordRows(store, today),
      people: peopleOptions(store),
      parishOptions: [...SAMPLE_PARISH_OPTIONS],
      clusterOptions: store.clusters.map((cluster) => ({ ...cluster })),
      roleOptions: [...SAMPLE_ROLE_OPTIONS],
    })
  },

  /** Moves the priests of the transfer, all or none; the answer's data is the number of priests moved. */
  transfer: (input: ClergyTransferInput): Promise<ApiResult<number>> => {
    const today = todayIsoDate()
    const planned = input.moves.map((move) => ({ move, person: personOf(store, move.clergyId), target: move.kind === 'cluster' ? store.clusters.find((cluster) => cluster.value === move.targetName)?.parishName : move.targetName }))
    const priestParishes = planned.filter((item) => item.move.roleName === PARISH_PRIEST).map((item) => item.target)
    if (new Set(priestParishes).size !== priestParishes.length) return answer(0, MESSAGES.parishPriest, REFUSED)
    for (const { move, person, target } of planned) {
      if (!person || !target) continue
      for (const entry of store.history) if (entry.personId === person.id && !entry.end) entry.end = today
      store.history.push({ key: `p${String(store.nextHistoryId++)}`, personId: person.id, type: move.kind, place: target, role: move.roleName, start: today, end: null })
      Object.assign(person, { parishName: target, clusterName: move.kind === 'cluster' ? move.targetName : null, roleName: move.roleName, yearsInPost: NEW_POST_TEXT })
    }
    return answer(input.moves.length, MESSAGES.transferred)
  },

  /** Adds an assignment, or changes one when the input holds its id. */
  saveAssignment: (input: PostAssignmentInput): Promise<ApiResult<number>> => {
    if (input.id !== undefined) {
      const stored = store.assignments.find((item) => item.id === input.id)
      if (!stored) return answer(0, MESSAGES.duplicate, REFUSED)
      Object.assign(stored, { place: input.place, role: input.role, city: input.city, country: input.country, start: input.start, expectedEnd: input.expectedEnd, goodStandingOn: input.goodStandingOn, home: input.home, notes: input.notes })
      if (input.userId === null) stored.person = input.person
      return answer(stored.id, MESSAGES.updated)
    }
    if (input.userId !== null && store.assignments.some((item) => item.userId === input.userId && item.type === input.type && item.place === input.place && !item.end)) {
      return answer(0, MESSAGES.duplicate, REFUSED)
    }
    if (input.type === 'study') for (const item of store.assignments) if (item.userId === input.userId && !item.end) item.end = input.start
    const keepsPost = input.type !== 'study' && input.keepsPost
    if (input.userId !== null && !keepsPost) endParishPost(store, input.userId, input.start)
    const id = store.nextAssignmentId++
    store.assignments.push({
      id,
      type: input.type,
      userId: input.userId,
      person: input.person,
      home: input.home,
      place: input.place,
      role: input.role,
      city: input.city,
      country: input.country,
      start: input.start,
      expectedEnd: input.expectedEnd,
      end: null,
      goodStandingOn: input.goodStandingOn,
      keepsPost,
      notes: input.notes,
    })
    return answer(id, MESSAGES.saved)
  },

  /** Ends an assignment today (for a study assignment: records the return). */
  endAssignment: (id: number): Promise<ApiResult<number>> => {
    const stored = store.assignments.find((item) => item.id === id)
    if (stored) stored.end = todayIsoDate()
    return answer(id, MESSAGES.updated)
  },
}

