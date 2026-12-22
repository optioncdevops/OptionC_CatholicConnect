import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the grid (`GetSongs`); the sort keys the API whitelists are `title` (default) and `category`. */
export interface SongQuery extends PageQuery {
  categoryId?: number
}

/** One row of the grid (`SongListResult`). */
export interface SongRow {
  id: number
  categoryId: number
  categoryName: string
  title: string
  link: string
}

/** One song of the form (`SongResult`). */
export interface Song extends SongRow {
  lyrics: string | null
}

/** A song category of the parish. */
export interface SongCategory {
  id: number
  name: string
}

/** The values of the form: the category as an id text. */
export interface SongFormValues {
  categoryId: string
  title: string
  link: string
  lyrics: string
}

/** The JSON body of `SaveSong` (`SongDTO`); the parish is the token's. */
export interface SongInput {
  categoryId: number
  title: string
  link: string
  lyrics?: string
}

/** The JSON body of `UpdateSong` (`SongUpdateDTO`). */
export interface SongUpdateInput extends SongInput {
  id: number
}

/** How the list shows the songs: a grid of cards (the default) or the table. */
export type SongListView = 'cards' | 'table'

/** One order the card view offers: the key of its select option, its label and the table sort it sets (a sort key the API whitelists). */
export interface SongCardSort {
  value: string
  label: string
  sorting: { id: string; desc: boolean }
}

/** The value of the inline category form. */
export interface SongCategoryFormValues {
  name: string
}