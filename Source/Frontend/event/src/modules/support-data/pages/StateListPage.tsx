import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useCountryOptions, useStateList } from '../hooks/useSupportData'
import type { StateRow } from '../types/SupportData.types'
import { COUNTRY_OPTIONS_QUERY, READ_ONLY_LIST_NOTICE, toStateQuery } from '../utils/supportDataUtils'

const PAGE_TITLE = 'States'

/** The global states, read only for every role (they are maintained in the Parish Acutis app), with a country filter. Bound on the server (rule F-14): the only sort key is `name`. */
export default function StateListPage() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [countryFilter, setCountryFilter] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const countries = useCountryOptions(COUNTRY_OPTIONS_QUERY)
  const { data, isLoading, isFetching, error } = useStateList(toStateQuery(state, countryFilter))
  //#endregion

  //#region Handlers
  const selectCountryFilter = (value: string | null) => {
    setCountryFilter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StateRow>[]>(() => [
    { id: 'name', header: 'State', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorKey: 'code', enableSorting: false },
    { id: 'countryName', header: 'Country', accessorKey: 'countryName', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader title={PAGE_TITLE} />
      <Alert tone="info" title={PAGE_TITLE}>{READ_ONLY_LIST_NOTICE}</Alert>
      <Show when={countries.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(countries.error)}</Alert>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select
          id="filterCountry"
          label="Filter By Country"
          placeholder="All countries"
          value={countryFilter}
          loading={countries.isLoading}
          options={(countries.data ?? []).map((country) => ({ value: String(country.id), label: country.name }))}
          onChange={selectCountryFilter}
        />
      </FilterBar>
      <DataTable
        id="tblStates"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search By State"
        emptyTitle="No States Found"
        emptyDescription="Try a different search or country."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
