import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Song, SongCategory, SongRow, SongFormValues, SongInput, SongQuery, SongUpdateInput } from '../types/Song.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined`. */
export const songIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state and the category filter (an id text, `''` for every category). */
export const toSongQuery = (categoryId: string, state: TableState): SongQuery => ({
  categoryId: toPositiveInt(categoryId),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The options of a category select. */
export const songCategoryOptions = (categories: SongCategory[]) => categories.map((category) => ({ value: idToText(category.id), label: category.name }))

/** A new form: nothing typed. */
export const emptySong = (): SongFormValues => ({ categoryId: '', title: '', link: '', lyrics: '' })

/** Fills the edit form from the API row. */
export const toSongFormValues = (song: Song): SongFormValues => ({ categoryId: idToText(song.categoryId), title: song.title, link: song.link, lyrics: song.lyrics ?? '' })

/** The JSON body of an add. */
export const toSongInput = (v: SongFormValues): SongInput => ({
  categoryId: toPositiveInt(v.categoryId) ?? 0,
  title: v.title.trim(),
  link: v.link.trim(),
  lyrics: emptyToUndefined(v.lyrics),
})

/** The JSON body of an update. */
export const toSongUpdateInput = (id: number, v: SongFormValues): SongUpdateInput => ({ ...toSongInput(v), id })

/** A CSV of the songs on the page (Song Name, Category, Song Link) for the Export button; a cell that starts with = + - or @ is kept as text so a spreadsheet does not run it. */
export const songsCsv = (rows: readonly SongRow[]): string => {
  const cell = (value: string): string => {
    const safe = /^[=+\-@]/.test(value) ? `'${value}` : value
    return /[",\n\r]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
  }
  const lines = [['Song Name', 'Category', 'Song Link'].join(',')]
  for (const row of rows) lines.push([row.title, row.categoryName, row.link].map(cell).join(','))
  return `${String.fromCharCode(0xfeff)}${lines.join('\r\n')}`
}
/** The text of a song's link: `Watch on YouTube` for a YouTube address, `Open Song Link` for any other. */
export const songLinkLabel = (link: string): string => {
  try {
    const host = new URL(link).hostname.toLowerCase()
    return host === 'youtu.be' || host.endsWith('youtube.com') ? 'Watch on YouTube' : 'Open Song Link'
  } catch {
    return 'Open Song Link'
  }
}
