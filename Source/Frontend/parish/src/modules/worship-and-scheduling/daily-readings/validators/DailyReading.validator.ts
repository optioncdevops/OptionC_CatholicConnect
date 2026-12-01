import { z } from 'zod'

/** The column sizes of Parish.DailyReading (script 088) and the rules of `DailyReadingDTOValidator` (`DailyReadingLimits`); the API is authoritative. */
export const DAILY_READING_FIELD_LIMITS = Object.freeze({ title: 50, bookName: 50, bibleVerse: 15, reference: 50, content: 20000 } as const)

/** The texts of the form rules (the same as the API validator, `ParishMessages`). */
export const DAILY_READING_MESSAGES = Object.freeze({
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 50 Characters Or Fewer.',
  dateRequired: 'Date Of Reading Is Required.',
  bookRequired: 'Book Name Is Required.',
  bookTooLong: 'Book Name Must Be 50 Characters Or Fewer.',
  verseRequired: 'Bible Verse Is Required.',
  verseTooLong: 'Bible Verse Must Be 15 Characters Or Fewer.',
  referenceTooLong: 'Reference Must Be 50 Characters Or Fewer.',
  contentRequired: 'Content Is Required.',
  contentTooLong: 'Content Must Be 20000 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/** The schema of the daily reading form: a preview of the API validator with the same texts; the server also checks that the title is free in the parish. */
export const dailyReadingSchema = z.object({
  title: text(DAILY_READING_FIELD_LIMITS.title, DAILY_READING_MESSAGES.titleTooLong).min(1, DAILY_READING_MESSAGES.titleRequired),
  readingDate: z.string().min(1, DAILY_READING_MESSAGES.dateRequired),
  bookName: text(DAILY_READING_FIELD_LIMITS.bookName, DAILY_READING_MESSAGES.bookTooLong).min(1, DAILY_READING_MESSAGES.bookRequired),
  bibleVerse: text(DAILY_READING_FIELD_LIMITS.bibleVerse, DAILY_READING_MESSAGES.verseTooLong).min(1, DAILY_READING_MESSAGES.verseRequired),
  reference: text(DAILY_READING_FIELD_LIMITS.reference, DAILY_READING_MESSAGES.referenceTooLong),
  content: text(DAILY_READING_FIELD_LIMITS.content, DAILY_READING_MESSAGES.contentTooLong).min(1, DAILY_READING_MESSAGES.contentRequired),
})