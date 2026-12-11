import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One intention of the Prayer Wall (`PrayerWallResult`): the name shown is the name the member typed, else the first name and the initial of the last name, or Anonymous, decided by the API. */
export interface PrayerWallRow {
  id: number
  prayFor: string
  category: number
  categoryName: string
  intention: string
  postedBy: string
  postedAt: string
  prayedCount: number
  hasPrayed: boolean
  isMine: boolean
}

/** The line above the wall and the size of the prayer chain (`PrayerWallSummaryResult`). */
export interface PrayerWallSummary {
  intentionCount: number
  prayerCount: number
  chainMemberCount: number
}

/** The query of the wall: the page and the optional category chip. */
export interface PrayerWallQuery {
  category?: number
  pageNumber: number
  pageSize: number
}

/** The query of My Prayer Requests. */
export type MyPrayerRequestQuery = PageQuery

/** One request of the signed-in member (`MyPrayerRequestResult`). */
export interface MyPrayerRequest {
  id: number
  prayFor: string
  intention: string
  category: number
  categoryName: string
  audience: number
  audienceName: string
  isAnonymous: boolean
  createdAt: string
  status: number
  statusName: string
  prayedCount: number
  includedInMassIntentions: boolean
}

/** The values of the Submit A Prayer Request form. */
export interface PrayerRequestFormValues {
  prayFor: string
  category: string
  intention: string
  postedAs: string
  audience: string
  isAnonymous: boolean
  includeInPrayersOfFaithful: boolean
}

/** The JSON body of `SavePrayerRequest` (`PrayerRequestDTO`). */
export interface PrayerRequestInput {
  prayFor: string
  category: number
  intention: string
  postedAs: string
  audience: number
  isAnonymous: boolean
  includeInPrayersOfFaithful: boolean
}
