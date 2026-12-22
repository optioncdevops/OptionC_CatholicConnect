import { useEffect, useState } from 'react'
import { Music } from '@app/components/icons/fontAwesome'
import { DataTablePagination, RowActionsMenu, type RowActionItem, type TableState } from '@app/components/dataTable'
import { InputField, Select } from '@app/components/formControls'
import { FilterBar, Grid, Show, Stack, Text } from '@app/components/layout'
import { EmptyState, Icon, PrimaryCard, SecondaryCard, Skeleton, TextLink } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useLatest } from '@app/hooks/useLatest'
import type { SongRow } from '../../types/Song.types'
import { SONG_CARD_SORTS, songCardSortValue } from '../../utils/songUtils'

/** Placeholder cards while a page loads. */
const SKELETON_KEYS = ['one', 'two', 'three', 'four', 'five', 'six'] as const

interface SongCardGridProps {
  /** The songs of the current page. */
  rows: SongRow[]
  /** Every song that matches the query (the paging). */
  total: number
  /** The table state the page keeps: the card view and the table share the page, the search and the sort. */
  state: TableState
  onStateChange: (state: TableState) => void
  loading: boolean
  /** The actions of one song, the same as the table's action column. */
  actions: (row: SongRow) => RowActionItem[]
  emptyDescription: string
}

/**
 * The card view of the Song Library: the search (prefix of the name, debounced) and the order, one card per song (name, category, link and the row actions)
 * three to a row, and the paging bar. Still paged, searched and sorted on the server (F-14): every change goes back to the page through `onStateChange`.
 */
export default function SongCardGrid({ rows, total, state, onStateChange, loading, actions, emptyDescription }: SongCardGridProps) {
  //#region States
  const [searchText, setSearchText] = useState(state.search)
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const latest = useLatest({ state, onStateChange })
  //#endregion

  //#region Effects
  useEffect(() => {
    const { state: current, onStateChange: change } = latest.current
    if (search !== current.search) change({ ...current, search, pageIndex: 0 })
  }, [search, latest])
  //#endregion

  //#region Handlers
  const changeSort = (value: string | null) => {
    const option = SONG_CARD_SORTS.find((item) => item.value === value)
    onStateChange({ ...state, sorting: option ? [option.sorting] : [], pageIndex: 0 })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardSongs">
      <Stack gap={4}>
        <FilterBar>
          <InputField id="txtSearchSongs" label="Search" placeholder="Search by song name" value={searchText} onChange={(e) => { setSearchText(e.target.value) }} />
          <Select
            id="ddlSongCardSort"
            label="Sort By"
            placeholder="Default order"
            value={songCardSortValue(state)}
            onChange={changeSort}
            options={SONG_CARD_SORTS.map(({ value, label }) => ({ value, label }))}
            searchable={false}
          />
        </FilterBar>
        {loading ? (
          <Grid cols={3}>
            {SKELETON_KEYS.map((key) => <Skeleton key={key} height="lg" />)}
          </Grid>
        ) : rows.length === 0 ? (
          <EmptyState title="No Songs Found" description={emptyDescription} icon={<Icon as={Music} size="md" />} />
        ) : (
          <Grid id="gridSongs" cols={3}>
            {rows.map((row) => (
              <SecondaryCard
                key={row.id}
                id={`cardSong${String(row.id)}`}
                title={row.title}
                description={row.categoryName}
                actions={<RowActionsMenu rowDomId={`gridSongsRow${String(row.id)}`} suffix={String(row.id)} rowLabel={row.title} items={actions(row)} />}
              >
                {row.link ? (
                  <Text as="span" breakWords><TextLink id={`lnkSongCard${String(row.id)}`} href={row.link}>{row.link}</TextLink></Text>
                ) : (
                  <Text tone="muted">No Song Link</Text>
                )}
              </SecondaryCard>
            ))}
          </Grid>
        )}
        <Show when={total > 0}>
          <DataTablePagination
            id="gridSongs"
            flush
            pageIndex={state.pageIndex}
            pageSize={state.pageSize}
            total={total}
            onPageChange={(pageIndex) => { onStateChange({ ...state, pageIndex }) }}
            onPageSizeChange={(pageSize) => { onStateChange({ ...state, pageSize, pageIndex: 0 }) }}
          />
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
