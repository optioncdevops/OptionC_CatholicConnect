import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { actionsColumn, DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { History } from '@app/components/icons/fontAwesome'
import { Alert, Badge, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useHealthInstitutionDirectory } from '../../hooks/useHealthDashboard'
import type { InstitutionRow } from '../../types/HealthDashboard.types'
import { formatCount } from '../../utils/dashboardUtils'
import { InstitutionHistoryModal } from './InstitutionHistoryModal'

const PAGE_SIZE = 6

export interface InstitutionDirectoryViewProps {
  pageTitle: string
}

/** Institution Directory: the Catholic institutions of the diocese (schools, hospitals, charities, retreat centers, campus ministries) with their parish, deanery and head; the History icon of a row opens its history in a dialog. */
export function InstitutionDirectoryView({ pageTitle }: InstitutionDirectoryViewProps) {
  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: PAGE_SIZE })
  const [institution, setInstitution] = useState<{ id: number; name: string }>()
  //#endregion

  //#region Hooks
  const sort = state.sorting[0]
  const directory = useHealthInstitutionDirectory({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: state.search, sortBy: sort?.id, sortDescending: sort?.desc }, true)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionRow>[]>(() => [
    actionsColumn<InstitutionRow>((row) => [{ key: 'history', id: 'ibtnInstitutionHistory', label: 'Institution History', icon: <Icon as={History} size="sm" />, onSelect: () => { setInstitution({ id: row.id, name: row.name }) } }], (row) => row.name),
    { id: 'name', header: 'Institution', accessorKey: 'name' },
    { id: 'typeName', header: 'Type', accessorKey: 'typeName' },
    { id: 'parishName', header: 'Parish', accessorFn: (row) => row.parishName ?? '-' },
    { id: 'vicariateName', header: 'Deanery', accessorFn: (row) => row.vicariateName ?? '-' },
    { id: 'headName', header: 'Principal Or Director', accessorFn: (row) => row.headName ?? '-' },
    { id: 'enrolment', header: 'Students', accessorFn: (row) => (row.enrolment === null ? '-' : formatCount(row.enrolment)) },
    { id: 'establishedOn', header: 'Established', accessorFn: (row) => (row.establishedOn ? formatDate(row.establishedOn) : '-') },
    { id: 'isActive', header: 'Status', cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <SecondaryCard title="Institution Directory">
      {directory.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(directory.error)}</Alert> : null}
      <DataTable id="tblInstitutionDirectory" level="secondary" embedded columns={columns} data={directory.data?.items ?? []} getRowId={(row) => String(row.id)} hidePrint columnMenu={false} loading={directory.isLoading || directory.isFetching} server={{ total: directory.data?.totalCount ?? 0, state, onStateChange: setState }} emptyTitle="No Institutions Found" />
      <InstitutionHistoryModal institution={institution} pageTitle={pageTitle} onClose={() => { setInstitution(undefined) }} />
    </SecondaryCard>
  )
  //#endregion
}
