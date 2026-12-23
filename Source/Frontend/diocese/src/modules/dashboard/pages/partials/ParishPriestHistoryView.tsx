import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { actionsColumn, DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { History } from '@app/components/icons/fontAwesome'
import { Alert, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useHealthParishDirectory } from '../../hooks/useHealthDashboard'
import type { HealthParishRow, HealthPeriod } from '../../types/HealthDashboard.types'
import { PriestHistoryModal } from './PriestHistoryModal'

const PAGE_SIZE = 6

export interface ParishPriestHistoryViewProps {
  period: HealthPeriod
  pageTitle: string
}

/** Parish Priest History: the parishes of the diocese with their basic details; the History icon of a row opens that parish's priest history (timeline and profile) in a dialog. */
export function ParishPriestHistoryView({ period, pageTitle }: ParishPriestHistoryViewProps) {
  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: PAGE_SIZE })
  const [parish, setParish] = useState<{ id: number; name: string }>()
  //#endregion

  //#region Hooks
  const sort = state.sorting[0]
  const parishes = useHealthParishDirectory({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: state.search, sortBy: sort?.id, sortDescending: sort?.desc }, true)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<HealthParishRow>[]>(() => [
    actionsColumn<HealthParishRow>((row) => [{ key: 'history', id: 'ibtnPriestHistory', label: 'Priest History', icon: <Icon as={History} size="sm" />, onSelect: () => { setParish({ id: row.id, name: row.name }) } }], (row) => row.name),
    { id: 'name', header: 'Parish', accessorKey: 'name' },
    { id: 'vicariateName', header: 'Deanery', accessorFn: (row) => row.vicariateName ?? '-' },
    { id: 'pastorName', header: 'Current Parish Priest', accessorFn: (row) => row.pastorName ?? 'No Parish Priest' },
    { id: 'priestCount', header: 'Parish Priests To Date', accessorFn: (row) => row.priestCount ?? 0 },
    { id: 'establishedOn', header: 'Established', accessorFn: (row) => formatDate(row.establishedOn) },
  ], [])
  //#endregion

  //#region Render
  return (
    <SecondaryCard title="Parish Priest History">
      {parishes.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(parishes.error)}</Alert> : null}
      <DataTable id="tblParishPriests" level="secondary" embedded columns={columns} data={parishes.data?.items ?? []} getRowId={(row) => String(row.id)} hidePrint columnMenu={false} loading={parishes.isLoading || parishes.isFetching} server={{ total: parishes.data?.totalCount ?? 0, state, onStateChange: setState }} emptyTitle="No Parishes Found" />
      <PriestHistoryModal parish={parish} period={period} pageTitle={pageTitle} onClose={() => { setParish(undefined) }} />
    </SecondaryCard>
  )
  //#endregion
}
