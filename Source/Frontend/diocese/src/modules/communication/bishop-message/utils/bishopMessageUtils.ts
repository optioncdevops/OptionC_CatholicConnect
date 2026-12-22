import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import { shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import type {
  BishopMessage,
  BishopMessageFormValues,
  BishopMessageHistoryQuery,
  BishopMessageInput,
} from '../types/BishopMessage.types'

/** The starting date filter of Message History: the last month, from the same day a month ago to today (`yyyy-MM-dd`). */
export const defaultBishopMessageRange = (): { from: string; to: string } => {
  const today = todayIsoDate()
  return { from: shiftIsoDate(today, -1), to: today }
}

/** The page title and toast title of the Bishop's Message screen. */
export const BISHOP_MESSAGE_TITLE = "Bishop's Message"

/** The route of the Bishop's Message screen (also the menu route that carries the feature right). */
export const BISHOP_MESSAGE_PATH = '/bishop-message'

/** The change types of a version, as the API sends them. */
export const BISHOP_MESSAGE_CHANGE = Object.freeze({ created: 1, updated: 2, restored: 3 } as const)

/** Fills the form from the API record. */
export const toBishopMessageFormValues = (message: BishopMessage): BishopMessageFormValues => ({ message: message.message })

/** The body of a save call: the text trimmed and the version the person saw (a newer one is refused by the API). */
export const toBishopMessageInput = (values: BishopMessageFormValues, versionNo: number | undefined): BishopMessageInput => ({
  message: values.message.trim(),
  expectedVersionNo: versionNo !== undefined && versionNo > 0 ? versionNo : 0,
})

/** The query of the Message History from the table state and the filters (the page number counts from 1; a blank filter is left out). */
export const toBishopMessageHistoryQuery = (state: TableState, dateFrom: string, dateTo: string, fallbackTimeZoneId?: string): BishopMessageHistoryQuery => {
  const base: PageQuery = { pageNumber: state.pageIndex + 1, pageSize: state.pageSize }
  return {
    ...base,
    ...(state.search.trim() !== '' ? { search: state.search.trim() } : {}),
    ...(dateFrom !== '' ? { dateFrom } : {}),
    ...(dateTo !== '' ? { dateTo } : {}),
    ...(fallbackTimeZoneId !== undefined && fallbackTimeZoneId !== '' ? { timeZoneId: fallbackTimeZoneId } : {}),
  }
}
