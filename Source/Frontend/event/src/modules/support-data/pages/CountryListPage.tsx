import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { useCountryList } from '../hooks/useSupportData'
import type { CountryRow } from '../types/SupportData.types'
import { READ_ONLY_LIST_NOTICE, toPageQuery } from '../utils/supportDataUtils'

const PAGE_TITLE = 'Countries'

/** The global countries, read only for every role (they are maintained in the Parish Acutis app). Bound on the server (rule F-14): the only sort key is `name`. */
export default function CountryListPage() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCountryList(toPageQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CountryRow>[]>(() => [
    { id: 'name', header: 'Country', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorKey: 'code', enableSorting: false },
    {
      id: 'hasStates',
      header: 'Has States',
      enableSorting: false,
      accessorFn: (row) => (row.hasStates ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.hasStates ? <Badge tone="info">Yes</Badge> : '-'),
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader title={PAGE_TITLE} />
      <Alert tone="info" title={PAGE_TITLE}>{READ_ONLY_LIST_NOTICE}</Alert>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCountries"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search By Country"
        emptyTitle="No Countries Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
