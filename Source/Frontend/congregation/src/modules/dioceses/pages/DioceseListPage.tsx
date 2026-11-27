import { useMemo, useState } from 'react'
import { Eye } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { usePresences } from '../hooks/useDioceses'
import type { PresenceSummary } from '../types/Diocese.types'
import { PRESENCE_STATUS_OPTIONS, presenceStatusTone, statusText, toPresenceQuery } from '../utils/dioceseUtils'
import { PresenceDetailModal } from './partials/PresenceDetailModal'

const PAGE_TITLE = 'Dioceses'

/**
 * Dioceses: the dioceses where the congregation is present within the province (`Presence/GetPresences`), with Province, Arrived On, Agreement Valid To,
 * Houses, Members, Away Now and Status, paged, sorted and searched on the server, and View (the agreement and the diocese's contact). Read only: the diocese
 * owns the presence (RC14).
 */
export default function DioceseListPage() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [viewing, setViewing] = useState<PresenceSummary | null>(null)
  //#endregion

  //#region Hooks
  const { data, isLoading, isFetching, error } = usePresences(toPresenceQuery(state, status))
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PresenceSummary>[]>(() => [
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'province', header: 'Province', accessorFn: (row) => row.provinceName ?? '-' },
    { id: 'arrivedOn', header: 'Arrived On', accessorFn: (row) => formatDate(row.arrivedOn) },
    { id: 'agreementValidTo', header: 'Agreement Valid To', accessorFn: (row) => formatDate(row.agreementValidTo) },
    { id: 'houses', header: 'Houses', accessorFn: (row) => intToText(row.houseCount), enableSorting: false },
    { id: 'members', header: 'Members', accessorFn: (row) => intToText(row.memberCount), enableSorting: false },
    { id: 'awayNow', header: 'Away Now', accessorFn: (row) => intToText(row.awayNowCount), enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(PRESENCE_STATUS_OPTIONS, row.status),
      cell: ({ row }) => <Badge tone={presenceStatusTone(row.original.status)} dot>{statusText(PRESENCE_STATUS_OPTIONS, row.original.status)}</Badge>,
    },
    actionsColumn<PresenceSummary>((row) => [
      { key: 'view', id: 'menuItemViewDiocese', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ]),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <FilterBar>
        <Select id="filterDioceseStatus" label="Status" placeholder="All" clearable searchable={false} options={[...PRESENCE_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDioceses"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by diocese..."
        exportFileName="dioceses"
        emptyTitle="No Dioceses Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {viewing ? <PresenceDetailModal id={viewing.id} title={viewing.dioceseName} onClose={() => { setViewing(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
