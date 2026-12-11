import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One prayer request for the parish staff (`PrayerRequestResult`): the real requester, never hidden by the anonymous flag. */
export interface PrayerRequestRow {
  id: number
  prayFor: string
  intention: string
  category: number
  categoryName: string
  audience: number
  audienceName: string
  requesterName: string
  requesterEmail: string | null
  isAnonymous: boolean
  includeInPrayersOfFaithful: boolean
  includedInMassIntentions: boolean
  status: number
  statusName: string
  prayedCount: number
  createdAt: string
  /** The signed-in user already offered a prayer for the request. */
  hasPrayed: boolean
  /** The signed-in user created the request. */
  isMine: boolean
}

/** The query of the grid: the page, the search (prefix of Pray For) and the three filters. */
export interface PrayerRequestQuery extends PageQuery {
  audience?: number
  category?: number
  status?: number
}

/** The JSON body of `UpdatePrayerRequestStatus`. */
export interface PrayerRequestStatusInput {
  id: number
  status: number
}

/** The JSON body of `SetPrayerRequestMassIntention`. */
export interface PrayerRequestMassIntentionInput {
  id: number
  includedInMassIntentions: boolean
}

/** One member of the prayer chain (`PrayerChainMemberResult`). */
export interface PrayerChainMember {
  id: number
  memberId: number
  memberName: string
  email: string | null
  isActive: boolean
}

/** The query of the prayer chain grid. */
export type PrayerChainQuery = PageQuery

/** The JSON body of `SavePrayerChainMember`. */
export interface PrayerChainMemberInput {
  memberId: number
}

/** The values of the Add Member form. */
export interface PrayerChainMemberFormValues {
  memberId: string
}

/** One member of the parish the picker offers (`Member/GetMembers`, the columns the picker reads). */
export interface PrayerMemberOption {
  id: number
  code: string
  fullName: string
}

/** The query of the member picker (a page of the members of the parish, searched on the server). */
export type PrayerMemberQuery = PageQuery
