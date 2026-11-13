import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the grid (`GetDailyReadings`); the sort keys the API whitelists are `readingDate` (default, latest first), `title` and `bookName`. */
export type DailyReadingQuery = PageQuery

/** One row of the grid (`DailyReadingListResult`). */
export interface DailyReadingRow {
  id: number
  title: string
  readingDate: string
  bookName: string
  bibleVerse: string
  reference: string | null
}

/** One reading of the form (`DailyReadingResult`). */
export interface DailyReading extends DailyReadingRow {
  content: string
}

/** The values of the form: the date as `yyyy-MM-dd`. */
export interface DailyReadingFormValues {
  title: string
  readingDate: string
  bookName: string
  bibleVerse: string
  reference: string
  content: string
}

/** The JSON body of `SaveDailyReading` (`DailyReadingDTO`); the parish is the token's. */
export interface DailyReadingInput {
  title: string
  readingDate: string
  bookName: string
  bibleVerse: string
  reference?: string
  content: string
}

/** The JSON body of `UpdateDailyReading` (`DailyReadingUpdateDTO`). */
export interface DailyReadingUpdateInput extends DailyReadingInput {
  id: number
}