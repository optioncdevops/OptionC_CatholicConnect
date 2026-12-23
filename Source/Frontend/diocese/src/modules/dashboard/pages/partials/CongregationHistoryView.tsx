import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { actionsColumn, DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { History } from '@app/components/icons/fontAwesome'
import { Alert, Badge, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useHealthCongregations } from '../../hooks/useHealthDashboard'
import type { CongregationRow } from '../../types/HealthDashboard.types'
import { CongregationHistoryModal } from './CongregationHistoryModal'

const PAGE_SIZE = 6

export interface CongregationHistoryViewProps {
  pageTitle: string
}

/** Congregation History: the religious congregations serving the diocese with their basic details; the History icon of a row opens its leadership and presence history in a dialog. A congregation is not tied to one parish. */
export function CongregationHistoryView({ pageTitle }: CongregationHistoryViewProps) {
  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: PAGE_SIZE })
  const [congregation, setCongregation] = useState<{ id: number; name: string }>()
  //#endregion

  //#region Hooks
  const sort = state.sorting[0]
  const congregations = useHealthCongregations({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: state.search, sortBy: sort?.id, sortDescending: sort?.desc }, true)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationRow>[]>(() => [
    actionsColumn<CongregationRow>((row) => [{ key: 'history', id: 'ibtnCongregationHistory', label: 'Congregation History', icon: <Icon as={History} size="sm" />, onSelect: () => { setCongregation({ id: row.id, name: row.name }) } }], (row) => row.name),
    { id: 'name', header: 'Congregation', accessorKey: 'name' },
    { id: 'manageBy', header: 'Type', accessorKey: 'manageBy' },
    { id: 'provincialSuperior', header: 'Provincial Superior', accessorFn: (row) => row.provincialSuperior ?? '-' },
    { id: 'parishesServed', header: 'Parishes Served', accessorKey: 'parishesServed' },
    { id: 'communities', header: 'Communities', accessorKey: 'communities' },
    { id: 'establishedOn', header: 'Established', accessorFn: (row) => (row.establishedOn ? formatDate(row.establishedOn) : '-') },
    { id: 'isActive', header: 'Status', cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <SecondaryCard title="Congregation History">
      {congregations.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(congregations.error)}</Alert> : null}
      <DataTable id="tblCongregationHistory" level="secondary" embedded columns={columns} data={congregations.data?.items ?? []} getRowId={(row) => String(row.id)} hidePrint columnMenu={false} loading={congregations.isLoading || congregations.isFetching} server={{ total: congregations.data?.totalCount ?? 0, state, onStateChange: setState }} emptyTitle="No Congregations Found" />
      <CongregationHistoryModal congregation={congregation} pageTitle={pageTitle} onClose={() => { setCongregation(undefined) }} />
    </SecondaryCard>
  )
  //#endregion
}
