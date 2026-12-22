import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Song, SongCardSort, SongCategory, SongFormValues, SongInput, SongListView, SongQuery, SongUpdateInput } from '../types/Song.types'

/** The two views of the list, cards first (the default view). */
export const SONG_LIST_VIEWS: readonly { key: SongListView; label: string }[] = Object.freeze([
  { key: 'cards', label: 'Cards' },
  { key: 'table', label: 'Table' },
])

/** The orders of the card view (the table sorts by its column headers instead). */
export const SONG_CARD_SORTS: readonly SongCardSort[] = Object.freeze([
  { value: 'title', label: 'Song Name', sorting: { id: 'title', desc: false } },
  { value: 'titleDesc', label: 'Song Name (Z To A)', sorting: { id: 'title', desc: true } },
  { value: 'category', label: 'Category', sorting: { id: 'category', desc: false } },
])

/** The card-view order that matches the table state, or `''` for the API's default order. */
export const songCardSortValue = (state: TableState): string => {
  const current = state.sorting[0]
  return SONG_CARD_SORTS.find((option) => option.sorting.id === current?.id && option.sorting.desc === current.desc)?.value ?? ''
}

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