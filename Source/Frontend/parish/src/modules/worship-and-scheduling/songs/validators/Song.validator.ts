import { z } from 'zod'

/** The column sizes of Parish.Song (script 088) and Parish.SongCategory (script 058) and the rules of `SongDTOValidator` (`SongLimits`); the API is authoritative. */
export const SONG_FIELD_LIMITS = Object.freeze({ title: 50, link: 1000, lyrics: 20000, categoryName: 100 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const SONG_MESSAGES = Object.freeze({
  categoryRequired: 'Category Is Required.',
  titleRequired: 'Song Name Is Required.',
  titleTooLong: 'Song Name Must Be 50 Characters Or Fewer.',
  linkRequired: 'Song Link Is Required.',
  linkTooLong: 'Song Link Must Be 1000 Characters Or Fewer.',
  linkInvalid: 'Song Link Must Be A Valid Web Address.',
  lyricsTooLong: 'Lyrics Must Be 20000 Characters Or Fewer.',
  categoryNameRequired: 'Category Name Is Required.',
  categoryNameTooLong: 'Category Name Must Be 100 Characters Or Fewer.',
} as const)

/** An absolute http or https address (the API checks the same with `Uri`). */
const WEB_ADDRESS = /^https?:\/\/[^\s/$.?#].[^\s]*$/i

const text = (max: number, message: string) => z.string().trim().max(max, message)

/** The schema of the song form: a preview of the API validator with the same texts; the server also checks the category and that the name is free. */
export const songSchema = z.object({
  categoryId: z.string().min(1, SONG_MESSAGES.categoryRequired),
  title: text(SONG_FIELD_LIMITS.title, SONG_MESSAGES.titleTooLong).min(1, SONG_MESSAGES.titleRequired),
  link: text(SONG_FIELD_LIMITS.link, SONG_MESSAGES.linkTooLong).min(1, SONG_MESSAGES.linkRequired).refine((value) => WEB_ADDRESS.test(value), SONG_MESSAGES.linkInvalid),
  lyrics: text(SONG_FIELD_LIMITS.lyrics, SONG_MESSAGES.lyricsTooLong),
})

/** The schema of the inline category form. */
export const songCategorySchema = z.object({
  name: text(SONG_FIELD_LIMITS.categoryName, SONG_MESSAGES.categoryNameTooLong).min(1, SONG_MESSAGES.categoryNameRequired),
})