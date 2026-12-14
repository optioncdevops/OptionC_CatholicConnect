import { isoDatePart, monthName } from '@app/utilities/dateFormat'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { CandleFormValues, CandleInput, JournalEntryInput, JournalFormValues, JournalQuery, TodayNovena } from '../types/Today.types'

/** The first page size of the journal list and how much "Show More" adds; the API maximum is 100, so the list stops at 50 rows. */
export const JOURNAL_PAGE_STEP = 10
export const JOURNAL_PAGE_MAX = 50

/** Fixed texts of the Today tab. */
export const TODAY_TEXT = Object.freeze({
  saintTitle: 'Saint Of The Day',
  saintPatronOf: 'Patron of',
  candleNote: 'Your candle burns for 24 hours. In the parish, votive offerings help keep the sanctuary lamp lit.',
  candleBurning: 'Your candle is burning',
  journalSubtitle: 'A thought, grace or intention from today',
  noJournalEntries: 'No journal entries yet.',
} as const)

/** The query of the journal list. */
export const toJournalQuery = (pageSize: number): JournalQuery => ({ pageNumber: 1, pageSize })

/** The empty values of the journal form. */
export const emptyJournalFormValues = (): JournalFormValues => ({ entry: '' })

/** The empty values of the candle dialog. */
export const emptyCandleFormValues = (): CandleFormValues => ({ intention: '' })

/** The JSON body of a journal save. */
export const toJournalInput = (v: JournalFormValues): JournalEntryInput => ({ entry: v.entry.trim() })

/** The JSON body of a candle. */
export const toCandleInput = (v: CandleFormValues): CandleInput => ({ intention: v.intention.trim() })

/** The short date of a journal entry, `Dec 6`; empty when the date is not valid. */
export const shortEntryDate = (value: string): string => {
  const part = isoDatePart(value)
  const month = monthName(toPositiveInt(part.slice(5, 7)) ?? 0, 'short')
  const day = toPositiveInt(part.slice(8, 10))
  return month === '' || day === undefined ? '' : `${month} ${intToText(day)}`
}

/** The line under the burning candle: when it burns until, in the browser's time zone. */
export const candleBurnsUntil = (expiresAt: string): string => `Burns until ${formatUtcDateTime(expiresAt)}`

/** The count line of the candles burning in the parish. */
export const burningCandlesLine = (count: number): string => `${intToText(count)} ${count === 1 ? 'candle' : 'candles'} burning in the parish`

/** The progress line of a novena tile, `Day 3 of 9`. */
export const novenaDayLine = (novena: TodayNovena): string => `Day ${intToText(novena.dayNumber)} of ${intToText(novena.totalDays)}`
