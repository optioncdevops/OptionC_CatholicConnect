import { intToText } from '@app/utilities/valueConvert'
import type { CongregationRequestStatus } from '../types/CongregationRequest.types'

/** The routes of the request screens (rule F-22): the list and the review page (the id in `location.state`). */
export const CONGREGATION_REQUEST_PATHS = Object.freeze({
  list: '/congregation-requests',
  review: '/congregation-request',
} as const)

/** The request statuses (the API's values). */
export const CONGREGATION_REQUEST_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'Approved' },
  { value: '3', label: 'Rejected' },
  { value: '4', label: 'Withdrawn' },
] as const)

/** The congregation types (the API's values). */
export const CONGREGATION_REQUEST_TYPE_OPTIONS = Object.freeze([{ value: '1', label: 'Men' }, { value: '2', label: 'Women' }] as const)

/** The canonical rights (the API's values). */
const RIGHT_OPTIONS = Object.freeze([{ value: '1', label: 'Pontifical' }, { value: '2', label: 'Diocesan' }] as const)

/** The forms of a congregation (the API's values). */
const FORM_OPTIONS = Object.freeze([{ value: '1', label: 'Religious Institute' }, { value: '2', label: 'Society Of Apostolic Life' }] as const)

/** The badge tone of each status. */
export const CONGREGATION_REQUEST_STATUS_TONE: Readonly<Record<CongregationRequestStatus, 'warning' | 'success' | 'danger' | 'neutral'>> = Object.freeze({ 1: 'warning', 2: 'success', 3: 'danger', 4: 'neutral' })

/** The type value of a men's request (Clerical Or Lay applies only to it). */
export const MEN_TYPE = 1

/** The canonical right value of a Diocesan request (the requesting diocese becomes the home diocese on Approve As New). */
export const DIOCESAN_RIGHT = 2

/** The pending status, the only one a review can act on. */
export const PENDING_STATUS: CongregationRequestStatus = 1

const labelOf = (options: readonly { value: string; label: string }[], value: number | null | undefined): string => options.find((option) => option.value === intToText(value))?.label ?? ''

/** The status of a request as text. */
export const requestStatusLabel = (value: number): string => labelOf(CONGREGATION_REQUEST_STATUS_OPTIONS, value)

/** The type of a request as text ("Men" or "Women"). */
export const requestTypeLabel = (value: number): string => labelOf(CONGREGATION_REQUEST_TYPE_OPTIONS, value)

/** The canonical right of a similar congregation as text. */
export const rightLabel = (value: number): string => labelOf(RIGHT_OPTIONS, value)

/** The canonical right a request stated as text, or "Not Stated" (Approve As New then creates a Pontifical congregation). */
export const statedRightLabel = (value: number | null): string => (value === null ? 'Not Stated' : labelOf(RIGHT_OPTIONS, value))

/** The form a request stated as text, or "Not Stated" (Approve As New then creates a Religious Institute). */
export const statedFormLabel = (value: number | null): string => (value === null ? 'Not Stated' : labelOf(FORM_OPTIONS, value))

/** Clerical or lay of a request as text, or '' (women, or not stated). */
export const clericalLabel = (value: boolean | null): string => (value === null ? '' : value ? 'Clerical' : 'Lay')

/** The id the review page received in `location.state`, or `undefined` when there is none or it is not a positive whole number. */
export const requestIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}
