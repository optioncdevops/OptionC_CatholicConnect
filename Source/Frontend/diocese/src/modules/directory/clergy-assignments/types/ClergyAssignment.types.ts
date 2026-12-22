/** The seven tabs of Clergy Assignments And Records. */
export type AssignmentTabKey = 'parish' | 'cluster' | 'institution' | 'study' | 'outside' | 'office' | 'records'

/** The two tabs where a priest is moved to another parish or cluster. */
export type TransferTabKey = 'parish' | 'cluster'

/** The four tabs that keep a dated assignment with an Add button: institution, study, outside clergy and diocese office. */
export type PostTabKey = 'institution' | 'study' | 'outside' | 'office'

/** Every kind of entry in a priest's history: the tab it belongs to (the Clergy Records tab itself is not one). */
export type RecordTypeKey = Exclude<AssignmentTabKey, 'records'>

/** The state of an assignment, worked out by the server from its dates. */
export type AssignmentStatus = 'Current' | 'Ending Soon' | 'Overdue' | 'Ended'

/** Which assignments a post tab lists. */
export type AssignmentFilter = 'open' | 'ended' | 'all'

/** A priest on the Parish or Cluster tab: where he serves now and in which role. */
export interface TransferRow {
  id: number
  firstName: string
  lastName: string
  /** The parish served now; null for a priest who is not posted. */
  parishName: string | null
  /** The cluster the parish belongs to, or null. */
  clusterName: string | null
  roleName: string
  /** The time in the present post, already worded by the source ("1 Year 10 Months"); empty when not posted. */
  yearsInPost: string
}

/** A place a priest can be moved to: a parish, or a cluster (then `parishName` is its main parish). */
export interface TransferTarget {
  /** The name sent to the API. */
  value: string
  /** The text of the option. */
  label: string
  parishName: string
}

/** The parish or cluster and the role chosen for one priest. */
export interface TransferChoice {
  kind: TransferTabKey
  /** The name of the parish or cluster. */
  targetName: string
  /** The parish the move ends in (the main parish of a cluster). */
  parishName: string
  roleName: string
}

/** The choices of the transfer tabs, by priest id; a priest not in the map stays where he is. */
export type TransferSelection = ReadonlyMap<number, TransferChoice>

/** One move sent to the API. */
export interface TransferMove {
  clergyId: number
  kind: TransferTabKey
  targetName: string
  roleName: string
}

/** The body of a transfer. */
export interface ClergyTransferInput {
  moves: TransferMove[]
}

/** One line of the review of a transfer. */
export interface TransferReviewRow {
  clergyId: number
  name: string
  fromParish: string
  fromRole: string
  toParish: string
  toRole: string
}

/** One assignment of a priest (or of an outside priest) on an Institutions, Outside For Study, Outside Clergy or Diocese Office tab. */
export interface PostAssignment {
  id: number
  type: PostTabKey
  /** The diocesan priest; null for an outside priest. */
  userId: number | null
  name: string
  /** The home diocese or order of an outside priest; empty for a diocesan priest. */
  home: string
  place: string
  role: string
  city: string
  country: string
  /** `yyyy-MM-dd`. */
  start: string
  /** The expected end, `yyyy-MM-dd`; null when open ended. */
  expectedEnd: string | null
  /** The day the assignment ended, `yyyy-MM-dd`; null while it is open. */
  end: string | null
  /** The date of the letter of good standing of an outside priest, or null. */
  goodStandingOn: string | null
  /** True when the priest keeps his parish post while he holds the assignment. */
  keepsPost: boolean
  notes: string
  status: AssignmentStatus
  /** The parish post the priest holds meanwhile, a dash for an ended assignment, or the empty text for an outside priest. */
  postText: string
}

/** The body of the add or edit of an assignment. */
export interface PostAssignmentInput {
  /** Set to edit an assignment; left out to add one. */
  id?: number
  type: PostTabKey
  userId: number | null
  person: string
  home: string
  place: string
  role: string
  city: string
  country: string
  start: string
  expectedEnd: string | null
  goodStandingOn: string | null
  keepsPost: boolean
  notes: string
}

/** The values of the add or edit form: every field as text (a select or a date field holds text), the check box as a flag. */
export interface PostAssignmentFormValues {
  userId: string
  person: string
  home: string
  place: string
  role: string
  city: string
  country: string
  start: string
  expectedEnd: string
  goodStandingOn: string
  keepsPost: boolean
  notes: string
}

/** A diocesan priest who may be given an assignment. */
export interface ClergyPerson {
  id: number
  name: string
  /** The parish he serves now, or null. */
  parish: string | null
  isParishPriest: boolean
}

/** One entry of a priest's history (the table of the record dialog). */
export interface ClergyHistoryEntry {
  key: string
  type: RecordTypeKey
  place: string
  role: string
  start: string
  end: string | null
  status: AssignmentStatus
}

/** A priest on the Clergy Records tab, with his history. */
export interface ClergyRecord {
  id: string
  name: string
  home: string
  /** The kinds of assignment he holds now; empty for a priest who is not assigned. */
  types: RecordTypeKey[]
  /** The text of his present assignments, or "Not Assigned". */
  current: string
  /** The start of his present assignment, or null. */
  since: string | null
  history: ClergyHistoryEntry[]
}

/** Everything the page shows, in one answer. */
export interface ClergyAssignmentOverview {
  parish: TransferRow[]
  cluster: TransferRow[]
  institution: PostAssignment[]
  study: PostAssignment[]
  outside: PostAssignment[]
  office: PostAssignment[]
  records: ClergyRecord[]
  /** The priests who can be given an assignment. */
  people: ClergyPerson[]
  /** The parishes a priest may be moved to, and where an outside priest may serve. */
  parishOptions: string[]
  /** The clusters a priest may be moved to. */
  clusterOptions: TransferTarget[]
  /** The roles a priest may hold in a parish. */
  roleOptions: string[]
}

/** The words of one post tab: its Add button, its dialog and its column headers. */
export interface PostTabConfig {
  add: string
  noun: string
  place: string
  role: string
  until: string
  endLabel: string
  /** The places to choose from; empty for the outside clergy, who serve at a parish of the diocese. */
  places: string[]
  roles: string[]
}
