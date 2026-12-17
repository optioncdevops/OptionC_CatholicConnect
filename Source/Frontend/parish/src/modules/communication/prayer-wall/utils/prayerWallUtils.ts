import { differenceInCalendarDays, format, isValid, parseISO } from 'date-fns'
import type { FieldOption } from '@app/components/formControls'
import { intToText, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { MyPrayerRequest, MyPrayerRequestQuery, PrayerRequestFormValues, PrayerRequestInput, PrayerWallQuery } from '../types/PrayerWall.types'

/** The category codes of the API (`PrayerCategory`). */
export const PRAYER_CATEGORY = Object.freeze({ healing: 1, reposeOfTheSoul: 2, family: 3, thanksgiving: 4, guidance: 5, other: 6 } as const)

/** The audience codes of the API (`PrayerAudience`). */
export const PRAYER_AUDIENCE = Object.freeze({ wall: 1, chain: 2, clergy: 3 } as const)

/** The status code of an active request (`PrayerStatus`). */
export const PRAYER_STATUS_ACTIVE = 1

/** The status code of a request the parish office hid from the wall. */
export const PRAYER_STATUS_HIDDEN = 3

/** The status code of a wall request that waits for the parish office to approve it. */
export const PRAYER_STATUS_PENDING = 4

/** The status code of a wall request the parish office did not approve. */
export const PRAYER_STATUS_DECLINED = 5

/** The line under a request that is not on the wall: what is happening to it and what the member can do. Empty for the other statuses. */
export const requestApprovalNote = (status: number): string =>
  status === PRAYER_STATUS_HIDDEN ? 'The parish office removed this request from the Prayer Wall. Only you can see it now.' : status === PRAYER_STATUS_PENDING ? 'Waiting for the parish office to approve it. It will appear on the Prayer Wall once approved.' : status === PRAYER_STATUS_DECLINED ? 'The parish office did not approve this request for the Prayer Wall. You can delete it and submit a new one.' : ''

/** The filter chips above the wall, in the order of the demo page (All has no category). */
export const WALL_CHIPS: readonly { id: string; label: string; category: number | undefined }[] = Object.freeze([
  { id: 'btnPrayerChipAll', label: 'All', category: undefined },
  { id: 'btnPrayerChipHealing', label: 'Healing', category: PRAYER_CATEGORY.healing },
  { id: 'btnPrayerChipFamily', label: 'Family', category: PRAYER_CATEGORY.family },
  { id: 'btnPrayerChipThanksgiving', label: 'Thanksgiving', category: PRAYER_CATEGORY.thanksgiving },
  { id: 'btnPrayerChipGuidance', label: 'Guidance', category: PRAYER_CATEGORY.guidance },
  { id: 'btnPrayerChipRepose', label: 'Repose Of The Soul', category: PRAYER_CATEGORY.reposeOfTheSoul },
  { id: 'btnPrayerChipOther', label: 'Other', category: PRAYER_CATEGORY.other },
])

/** The Category select of the form, in the order of the demo page. */
export const CATEGORY_OPTIONS: readonly FieldOption[] = Object.freeze([
  { value: intToText(PRAYER_CATEGORY.healing), label: 'Healing' },
  { value: intToText(PRAYER_CATEGORY.reposeOfTheSoul), label: 'Repose Of The Soul' },
  { value: intToText(PRAYER_CATEGORY.family), label: 'Family' },
  { value: intToText(PRAYER_CATEGORY.thanksgiving), label: 'Thanksgiving' },
  { value: intToText(PRAYER_CATEGORY.guidance), label: 'Guidance' },
  { value: intToText(PRAYER_CATEGORY.other), label: 'Other' },
])

/** The audience choices of the form with the demo's descriptions; the prayer chain line names the size of the chain; the wall line tells a member that the parish office approves the request first (staff post at once). */
export const audienceOptions = (chainMemberCount: number, needsApproval: boolean): FieldOption[] => [
  { value: intToText(PRAYER_AUDIENCE.wall), label: 'Parish Prayer Wall', description: needsApproval ? 'First name only, for 30 days, after the parish office approves it' : 'First name only, for 30 days' },
  { value: intToText(PRAYER_AUDIENCE.chain), label: 'Prayer Chain Only', description: `Shared with ${intToText(chainMemberCount)} prayer-chain members` },
  { value: intToText(PRAYER_AUDIENCE.clergy), label: 'Clergy Only', description: 'Shared with the priests of the parish' },
]

/** The first page size of the wall and how much "Show More" adds; the API maximum is 100, so the wall stops at the largest multiple below it. */
export const WALL_PAGE_STEP = 12
export const WALL_PAGE_MAX = 96

/** The query of the wall. */
export const toWallQuery = (category: number | undefined, pageSize: number): PrayerWallQuery => ({ category, pageNumber: 1, pageSize })

/** The query of My Prayer Requests (newest first, decided by the API). */
export const toMyRequestsQuery = (pageSize: number): MyPrayerRequestQuery => ({ pageNumber: 1, pageSize })

/** A new form: the Parish Prayer Wall audience, as the demo preselects it. */
export const emptyPrayerRequest = (): PrayerRequestFormValues => ({ prayFor: '', category: intToText(PRAYER_CATEGORY.healing), intention: '', postedAs: '', audience: intToText(PRAYER_AUDIENCE.wall), isAnonymous: false, includeInPrayersOfFaithful: false })

/** The JSON body of a save. */
export const toPrayerRequestInput = (v: PrayerRequestFormValues): PrayerRequestInput => ({
  prayFor: v.prayFor.trim(),
  category: toNumberOrUndefined(v.category) ?? PRAYER_CATEGORY.other,
  intention: v.intention.trim(),
  postedAs: v.postedAs.trim(),
  audience: toNumberOrUndefined(v.audience) ?? PRAYER_AUDIENCE.wall,
  isAnonymous: v.isAnonymous,
  includeInPrayersOfFaithful: v.includeInPrayersOfFaithful,
})

/** The status line of one of my requests, as the demo writes it: the status and the prayers, or the Mass intention note. */
export const myRequestStatusLine = (request: MyPrayerRequest): string =>
  request.includedInMassIntentions ? 'Included in Mass intentions' : `${request.statusName} · ${intToText(request.prayedCount)} praying`

/** Matches a date-time that already carries `Z` or an offset (the API sends the posted time as UTC without it). */
const HAS_OFFSET = /(Z|[+-]\d{2}:?\d{2})$/i

/** The posted date of a wall card as the demo shows it: Today, Yesterday, then `Dec 5` (the year is added for another year); `-` when empty or not a date. */
export const postedLabel = (postedAt: string | null | undefined, now: Date = new Date()): string => {
  const text = postedAt?.trim() ?? ''
  if (text === '') return '-'
  const posted = parseISO(HAS_OFFSET.test(text) ? text : `${text}Z`)
  if (!isValid(posted)) return '-'
  const days = differenceInCalendarDays(now, posted)
  if (days === 0) return 'Today'
  if (days === 1) return 'Yesterday'
  return format(posted, posted.getFullYear() === now.getFullYear() ? 'MMM d' : 'MMM d, yyyy')
}
