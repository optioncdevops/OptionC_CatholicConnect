import { useMemo, useState } from 'react'
import { Eye, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { MultiSelect, Select, toDropdownOptions } from '@app/components/formControls'
import { FilterBar, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { idToText } from '@app/utilities/valueConvert'
import { useTalentFilters, useTalentPlaces, useTalentSearch } from '../hooks/useTalent'
import type { TalentFilters, TalentRow } from '../types/Talent.types'
import {
  INITIAL_TALENT_FILTERS, TALENT_PATHS, countText, hasTalentFilters, instantText, lookupOptions, ownPlaceChoice, ownPlaceOptions, ownPlaceSelected, placePickerChoice, placePickerOptions,
  reachText, reachTone, skillsText, talentName, talentRowId, toTalentPlaceQuery, toTalentQuery, wantsText, withinMax, withinPageSize,
} from '../utils/talentUtils'
import { DEFAULT_TALENT_SORT, PLACE_KIND_OPTIONS, TALENT_HINTS, TALENT_LIMITS, TALENT_SORT_OPTIONS } from '../validators/Talent.validator'

const PAGE_TITLE = 'Talent Search'

/**
 * Talent Search (`/talent-search`, posters only; PHASE.md JP7 T1, D7-4, D7-18): the Open to Work adults in the unit's reach, searched by keywords (the
 * table's debounced search), filtered by Where (a Parish Poster: its own three places; a Diocese or Organization Poster: a place type and a place searched
 * on the server through `Job/GetAudiencePlaces`; anywhere in the reach by default), skills (up to 5), employment and workplace types, sorted and paged on
 * the server. Each row says why the person is in reach; a row opens the profile with the person's id in `location.state`.
 */
export default function TalentSearchPage() {
  //#region Hooks
  const navigate = useNavigate()
  const filterOptions = useTalentFilters()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<TalentFilters>(INITIAL_TALENT_FILTERS)
  const [placeSearch, setPlaceSearch] = useState('')
  const debouncedPlaceSearch = useDebounce(placeSearch, appConfig.searchDebounceMs)
  const anyPlace = filterOptions.data?.anyPlace ?? false
  const places = useTalentPlaces(anyPlace ? toTalentPlaceQuery(filters.placeKind, debouncedPlaceSearch) : undefined)
  const list = useTalentSearch(toTalentQuery(filters, state))
  //#endregion

  //#region Functions
  const skills = useMemo(() => toDropdownOptions(lookupOptions(filterOptions.data?.skills)), [filterOptions.data])
  const employmentTypes = useMemo(() => toDropdownOptions(lookupOptions(filterOptions.data?.employmentTypes)), [filterOptions.data])
  const workplaceTypes = useMemo(() => toDropdownOptions(lookupOptions(filterOptions.data?.workplaceTypes)), [filterOptions.data])
  const ownPlaces = useMemo(() => ownPlaceOptions(filterOptions.data?.ownPlaces), [filterOptions.data])
  const placeOptions = useMemo(() => placePickerOptions(places.data, filters.place), [places.data, filters.place])
  const open = (row: TalentRow) => { void navigate(TALENT_PATHS.profile, { state: { id: row.id } }) }
  const emptyReach = !list.isLoading && !list.isFetching && !list.error && (list.data?.totalCount ?? 0) === 0
  //#endregion

  //#region Handlers
  /** A filter change returns to the first page. */
  const changeFilters = (change: Partial<TalentFilters>) => {
    setFilters((current) => ({ ...current, ...change }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changePlaceKind = (value: string | null) => {
    setPlaceSearch('')
    changeFilters({ placeKind: value ?? '', place: null })
  }

  const clearFilters = () => {
    setPlaceSearch('')
    changeFilters({ ...INITIAL_TALENT_FILTERS, sortBy: filters.sortBy })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<TalentRow>[]>(() => {
    const rowActions = (row: TalentRow): RowActionItem[] => [
      { key: 'view', id: 'menuItemViewTalentProfile', label: 'View Profile', icon: <Icon as={Eye} />, onSelect: () => { void navigate(TALENT_PATHS.profile, { state: { id: row.id } }) } },
    ]
    return [
      {
        id: 'person',
        header: 'Person',
        accessorFn: (row) => talentName(row),
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text weight="semibold" breakWords>{talentName(row.original)}</Text>
            <Show when={row.original.headline}>
              <Text tone="muted" breakWords>{row.original.headline}</Text>
            </Show>
          </Stack>
        ),
      },
      {
        id: 'place',
        header: 'Place',
        accessorFn: (row) => row.placeName ?? '',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text breakWords>{row.original.placeName ?? '-'}</Text>
            <Row gap={2} wrap>
              <Badge tone={reachTone(row.original.reach)} dot>{reachText(row.original.reach)}</Badge>
            </Row>
          </Stack>
        ),
      },
      {
        id: 'skills',
        header: 'Skills',
        accessorFn: (row) => skillsText(row),
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text breakWords>{skillsText(row.original) || '-'}</Text>
            {row.original.matchedSkills > 0 ? <Row gap={2} wrap><Badge tone="primary">{`${countText(row.original.matchedSkills)} Matched`}</Badge></Row> : null}
          </Stack>
        ),
      },
      { id: 'wants', header: 'Wants', accessorFn: (row) => wantsText(row), enableSorting: false, cell: ({ row }) => <Text breakWords>{wantsText(row.original) || '-'}</Text> },
      {
        id: 'verifiedCount',
        header: 'Verified',
        accessorFn: (row) => countText(row.verifiedCount),
        enableSorting: false,
        cell: ({ row }) => (row.original.verifiedCount > 0 ? <Badge tone="gold">{countText(row.original.verifiedCount)}</Badge> : <Text tone="subtle">-</Text>),
      },
      { id: 'profileUpdatedAt', header: 'Updated', accessorFn: (row) => instantText(row.profileUpdatedAt), enableSorting: false },
      {
        id: 'invitedCount',
        header: 'Invited',
        accessorFn: (row) => countText(row.invitedCount),
        enableSorting: false,
        cell: ({ row }) => (row.original.invitedCount > 0 ? <Badge tone="info">{countText(row.original.invitedCount)}</Badge> : <Text tone="subtle">-</Text>),
      },
      actionsColumn<TalentRow>(rowActions, (row) => talentName(row)),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnClearTalentFilters" variant="outline" startIcon={<Icon as={X} />} disabled={!hasTalentFilters(filters)} onClick={clearFilters}>Clear Filters</Button>}
      />
      <PagePanel>
        {filterOptions.error ? <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(filterOptions.error)}</Alert> : null}
        {places.error ? <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(places.error)}</Alert> : null}
        <Show when={emptyReach}>
          <Alert tone="info" title={PAGE_TITLE}>{TALENT_HINTS.emptyReach}</Alert>
        </Show>
        <FilterBar tight>
          {anyPlace ? (
            <>
              <Select id="filterTalentPlaceKind" label="Place Type" placeholder="Anywhere In Your Reach" value={filters.placeKind} onChange={changePlaceKind} options={PLACE_KIND_OPTIONS} searchable={false} />
              <Select id="filterTalentPlace" label="Where" placeholder="Select place" value={idToText(filters.place?.id)} disabled={filters.placeKind === ''}
                onChange={(value) => { changeFilters({ place: placePickerChoice(filters.placeKind, value, placeOptions) }) }} onSearch={setPlaceSearch} options={placeOptions} loading={places.isFetching} />
            </>
          ) : (
            <Select id="filterTalentPlace" label="Where" placeholder="Anywhere In Your Reach" value={ownPlaceSelected(filters.place)}
              onChange={(value) => { changeFilters({ place: ownPlaceChoice(filterOptions.data?.ownPlaces, value) }) }} options={ownPlaces} searchable={false} />
          )}
          <MultiSelect name="filterTalentSkills" label="Skills" placeholder={TALENT_HINTS.skills} options={skills} value={filters.skillIds}
            onValueChange={(value) => { changeFilters({ skillIds: withinMax(value, filters.skillIds, TALENT_LIMITS.skillsMax) }) }} />
          <MultiSelect name="filterTalentEmploymentTypes" label="Employment Type" placeholder="Any" options={employmentTypes} value={filters.employmentTypeIds}
            onValueChange={(value) => { changeFilters({ employmentTypeIds: withinMax(value, filters.employmentTypeIds, TALENT_LIMITS.employmentTypesMax) }) }} />
          <MultiSelect name="filterTalentWorkplaceTypes" label="Workplace Type" placeholder="Any" options={workplaceTypes} value={filters.workplaceTypeIds}
            onValueChange={(value) => { changeFilters({ workplaceTypeIds: withinMax(value, filters.workplaceTypeIds, TALENT_LIMITS.workplaceTypesMax) }) }} />
          <Select id="filterTalentSort" label="Sort By" value={filters.sortBy} onChange={(value) => { changeFilters({ sortBy: value ?? DEFAULT_TALENT_SORT }) }} options={TALENT_SORT_OPTIONS} searchable={false} clearable={false} />
        </FilterBar>
        <DataTable
          id="tblTalent"
          level="secondary"
          columns={columns}
          data={list.data?.items ?? []}
          getRowId={talentRowId}
          onRowClick={open}
          loading={list.isLoading || list.isFetching}
          error={list.error ? errorMessage(list.error) : null}
          onRetry={() => { void list.refetch() }}
          hidePrint
          columnMenu={false}
          emptyTitle="No People Found"
          emptyDescription="Try other keywords or fewer filters."
          server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
