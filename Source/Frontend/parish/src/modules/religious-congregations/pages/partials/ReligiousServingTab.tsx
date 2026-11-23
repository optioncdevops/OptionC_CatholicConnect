import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useReligiousServing } from '../../hooks/useReligiousCongregations'
import type { ReligiousServingRow } from '../../types/ReligiousCongregation.types'
import {
  CONGREGATION_TYPE_OPTIONS,
  SERVING_KIND_OPTIONS,
  SERVING_STATUS_OPTIONS,
  congregationTitle,
  labelOf,
  memberName,
  servingRole,
  servingStatusTone,
  toParishCongregationQuery,
} from '../../utils/religiousCongregationUtils'

export interface ReligiousServingTabProps {
  pageTitle: string
}

/**
 * The Religious Serving Here tab: the current assignments of religious to the parish, to its institutions and to the works located in it, paged, searched (prefix of the member's
 * name or the congregation) and sorted on the server (`member`, `congregation`, `place`, `role`, `startDate`, `expectedEndDate`), with a Type filter. Read only.
 */
export function ReligiousServingTab({ pageTitle }: ReligiousServingTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [congregationType, setCongregationType] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useReligiousServing(toParishCongregationQuery(state, congregationType))
  //#endregion

  //#region Handlers
  const handleTypeChange = (value: string | null) => {
    setCongregationType(value)
    setState({ ...state, pageIndex: 0 })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ReligiousServingRow>[]>(() => [
    { id: 'member', header: 'Member', accessorFn: (row) => memberName(row) },
    { id: 'congregation', header: 'Congregation', accessorFn: (row) => congregationTitle(row) },
    { id: 'place', header: 'Place', accessorFn: (row) => `${row.placeName ?? '-'} (${labelOf(SERVING_KIND_OPTIONS, row.assignmentKind)})` },
    { id: 'role', header: 'Role', accessorFn: (row) => servingRole(row) },
    { id: 'temporary', header: 'Temporary', accessorFn: (row) => (row.isTemporary ? 'Yes' : 'No'), enableSorting: false },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'expectedEndDate', header: 'Expected End Date', accessorFn: (row) => formatDate(row.expectedEndDate) },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => labelOf(SERVING_STATUS_OPTIONS, row.assignmentStatus),
      cell: ({ row }) => <Badge tone={servingStatusTone(row.original.assignmentStatus)} dot>{labelOf(SERVING_STATUS_OPTIONS, row.original.assignmentStatus)}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id="filterServingCongregationType" label="Type" placeholder="All" clearable searchable={false} options={[...CONGREGATION_TYPE_OPTIONS]} value={congregationType} onChange={handleTypeChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblReligiousServing"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by member or congregation..."
        exportFileName="religious-serving-here"
        emptyTitle="No Religious Serving Here"
        emptyDescription="No religious has a current assignment to this parish, its institutions or the works located in it."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
