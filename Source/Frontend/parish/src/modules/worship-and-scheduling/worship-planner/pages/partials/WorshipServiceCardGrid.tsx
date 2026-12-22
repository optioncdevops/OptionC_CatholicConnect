import { useEffect, useState } from 'react'
import { CalendarDays, Church, Clock, MapPin } from '@app/components/icons/fontAwesome'
import { DataTablePagination, RowActionsMenu, type RowActionItem, type TableState } from '@app/components/dataTable'
import { InputField, Select } from '@app/components/formControls'
import { FilterBar, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, EmptyState, Icon, PrimaryCard, SecondaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useLatest } from '@app/hooks/useLatest'
import { formatDate } from '@app/utilities/dateFormat'
import type { WorshipServiceRow } from '../../types/WorshipPlanner.types'
import { WORSHIP_SERVICE_CARD_SORTS, timeRange, worshipServiceCardSortValue } from '../../utils/worshipPlannerUtils'

/** Placeholder cards while a page loads. */
const SKELETON_KEYS = ['one', 'two', 'three', 'four', 'five', 'six'] as const

interface WorshipServiceCardGridProps {
  /** The services of the current page. */
  rows: WorshipServiceRow[]
  /** Every service that matches the query (the paging). */
  total: number
  /** The table state the page keeps: the card view and the table share the page, the search and the sort. */
  state: TableState
  onStateChange: (state: TableState) => void
  loading: boolean
  /** The actions of one service, the same as the table's action column. */
  actions: (row: WorshipServiceRow) => RowActionItem[]
  emptyDescription: string
}

/**
 * The card view of Worship Services: the search (prefix of the title, debounced) and the order, one card per service (title, date, time, place and a Template
 * badge, with the row actions) three to a row, and the paging bar. Still paged, searched and sorted on the server (F-14): every change goes back to the page
 * through `onStateChange`.
 */
export default function WorshipServiceCardGrid({ rows, total, state, onStateChange, loading, actions, emptyDescription }: WorshipServiceCardGridProps) {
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
    const option = WORSHIP_SERVICE_CARD_SORTS.find((item) => item.value === value)
    onStateChange({ ...state, sorting: option ? [option.sorting] : [], pageIndex: 0 })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardWorshipServices">
      <Stack gap={4}>
        <FilterBar>
          <InputField id="txtSearchWorshipServices" label="Search" placeholder="Search by service title" value={searchText} onChange={(e) => { setSearchText(e.target.value) }} />
          <Select
            id="ddlWorshipServiceCardSort"
            label="Sort By"
            placeholder="Default order"
            value={worshipServiceCardSortValue(state)}
            onChange={changeSort}
            options={WORSHIP_SERVICE_CARD_SORTS.map(({ value, label }) => ({ value, label }))}
            searchable={false}
          />
        </FilterBar>
        {loading ? (
          <Grid cols={3}>
            {SKELETON_KEYS.map((key) => <Skeleton key={key} height="lg" />)}
          </Grid>
        ) : rows.length === 0 ? (
          <EmptyState title="No Worship Services Found" description={emptyDescription} icon={<Icon as={Church} size="md" />} />
        ) : (
          <Grid id="gridWorshipServices" cols={3}>
            {rows.map((row) => (
              <SecondaryCard
                key={row.id}
                id={`cardWorshipService${String(row.id)}`}
                title={row.title}
                description={row.isTemplate ? <Badge tone="info">Template</Badge> : undefined}
                actions={<RowActionsMenu rowDomId={`gridWorshipServicesRow${String(row.id)}`} suffix={String(row.id)} rowLabel={row.title} items={actions(row)} />}
              >
                <Stack gap={2}>
                  <Row gap={2}><Icon as={CalendarDays} /><Text>{formatDate(row.serviceDate)}</Text></Row>
                  <Row gap={2}><Icon as={Clock} /><Text>{timeRange(row.startsAt, row.endsAt)}</Text></Row>
                  <Row gap={2}><Icon as={MapPin} /><Text breakWords>{row.place || '-'}</Text></Row>
                </Stack>
              </SecondaryCard>
            ))}
          </Grid>
        )}
        <Show when={total > 0}>
          <DataTablePagination
            id="gridWorshipServices"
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
