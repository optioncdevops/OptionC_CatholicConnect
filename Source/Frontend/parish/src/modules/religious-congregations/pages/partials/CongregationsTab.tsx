import { useMemo, useState } from 'react'
import { Eye } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useParishCongregations } from '../../hooks/useReligiousCongregations'
import type { ParishCongregationRow } from '../../types/ReligiousCongregation.types'
import { CONGREGATION_TYPE_OPTIONS, LINK_KIND_OPTIONS, labelOf, toParishCongregationQuery } from '../../utils/religiousCongregationUtils'
import { CongregationViewModal } from './CongregationViewModal'

export interface CongregationsTabProps {
  pageTitle: string
}

/**
 * The Congregations tab: the congregations linked to the parish (Serves In or Entrusted) or with a house or a work located in it, paged, searched (prefix of the name or the
 * abbreviation) and sorted on the server (`name`, `type`, `link`), with a Type filter and View (the read-only profile with the houses and works in the parish).
 */
export function CongregationsTab({ pageTitle }: CongregationsTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [congregationType, setCongregationType] = useState<string | null>(null)
  const [viewId, setViewId] = useState<number | undefined>(undefined)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useParishCongregations(toParishCongregationQuery(state, congregationType))
  //#endregion

  //#region Handlers
  const handleTypeChange = (value: string | null) => {
    setCongregationType(value)
    setState({ ...state, pageIndex: 0 })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ParishCongregationRow>[]>(() => [
    actionsColumn<ParishCongregationRow>((row) => [
      { key: 'view', id: 'menuItemViewCongregation', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewId(row.id) } },
    ]),
    { id: 'name', header: 'Congregation', accessorKey: 'congregationName' },
    { id: 'abbreviation', header: 'Abbreviation', accessorFn: (row) => row.abbreviation ?? '-', enableSorting: false },
    { id: 'type', header: 'Type', accessorFn: (row) => labelOf(CONGREGATION_TYPE_OPTIONS, row.congregationType) },
    {
      id: 'link',
      header: 'Link',
      accessorFn: (row) => labelOf(LINK_KIND_OPTIONS, row.linkKind),
      cell: ({ row }) => (row.original.linkKind === null ? '-' : <Badge tone={row.original.linkKind === 2 ? 'info' : 'neutral'}>{labelOf(LINK_KIND_OPTIONS, row.original.linkKind)}</Badge>),
    },
    { id: 'linkStartedOn', header: 'Since', accessorFn: (row) => formatDate(row.linkStartedOn), enableSorting: false },
    { id: 'houses', header: 'Houses Here', accessorKey: 'houseCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'works', header: 'Works Here', accessorKey: 'workCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'serving', header: 'Serving Here', accessorKey: 'servingCount', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id="filterCongregationType" label="Type" placeholder="All" clearable searchable={false} options={[...CONGREGATION_TYPE_OPTIONS]} value={congregationType} onChange={handleTypeChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishCongregations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by congregation name or abbreviation..."
        exportFileName="religious-congregations"
        emptyTitle="No Congregations Found"
        emptyDescription="No congregation serves in, is entrusted with, or has a house or a work in this parish."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={viewId !== undefined}>
        <CongregationViewModal id={viewId} pageTitle={pageTitle} onClose={() => { setViewId(undefined) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
