import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { DailyReading, DailyReadingFormValues, DailyReadingInput, DailyReadingQuery, DailyReadingUpdateInput } from '../types/DailyReading.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined`. */
export const dailyReadingIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state. */
export const toDailyReadingQuery = (state: TableState): DailyReadingQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A new form: nothing typed. */
export const emptyDailyReading = (): DailyReadingFormValues => ({ title: '', readingDate: '', bookName: '', bibleVerse: '', reference: '', content: '' })

/** Fills the edit form from the API row. */
export const toDailyReadingFormValues = (reading: DailyReading): DailyReadingFormValues => ({
  title: reading.title,
  readingDate: isoDatePart(reading.readingDate),
  bookName: reading.bookName,
  bibleVerse: reading.bibleVerse,
  reference: reading.reference ?? '',
  content: reading.content,
})

/** The JSON body of an add. */
export const toDailyReadingInput = (v: DailyReadingFormValues): DailyReadingInput => ({
  title: v.title.trim(),
  readingDate: v.readingDate,
  bookName: v.bookName.trim(),
  bibleVerse: v.bibleVerse.trim(),
  reference: emptyToUndefined(v.reference),
  content: v.content.trim(),
})

/** The JSON body of an update. */
export const toDailyReadingUpdateInput = (id: number, v: DailyReadingFormValues): DailyReadingUpdateInput => ({ ...toDailyReadingInput(v), id })