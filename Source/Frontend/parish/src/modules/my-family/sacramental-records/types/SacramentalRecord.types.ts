/** One member whose records the signed-in member may see (`SacramentalRecord/GetMySacramentalRecordMembers`): the member, or every member of the family for its head. */
export interface SacramentalRecordMember {
  id: number
  fullName: string
  relationshipName: string
  isSelf: boolean
}

/** The register of an entry: 1 Baptism, 2 Holy Eucharist, 3 Confirmation, 4 Matrimony, 5 Funeral, 6 Anointing Of The Sick. */
export type SacramentalRecordKind = 1 | 2 | 3 | 4 | 5 | 6

/** One register entry (`SacramentalRecord/GetMySacramentalRecords`), from any parish, oldest first. */
export interface SacramentalRecord {
  kind: SacramentalRecordKind
  entryId: number
  memberId: number
  memberName: string
  /** ISO date (for a funeral, the burial date). */
  sacramentDate: string
  code: string
  place: string
  ministerName: string
  parishName: string
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  spouseName: string | null
}

/** Whether a viewable member has received the four sacraments of the status card (`SacramentalRecord/GetMySacramentStatus`, script 885): a register entry in any parish or a date in the member's sacrament summary. */
export interface SacramentStatus {
  id: number
  fullName: string
  relationshipName: string
  isSelf: boolean
  hasBaptism: boolean
  hasEucharist: boolean
  hasConfirmation: boolean
  hasMatrimony: boolean
}

/** The query of the records: the member filter (empty: every viewable member). */
export interface SacramentalRecordQuery {
  memberId?: number
}
