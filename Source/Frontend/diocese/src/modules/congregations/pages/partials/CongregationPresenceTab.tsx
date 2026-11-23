import { useMemo, useState } from 'react'
import { Eye, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { usePendingApprovalCounts } from '../../hooks/useCongregationApprovals'
import { useCongregationList, useDeleteCongregation } from '../../hooks/useCongregations'
import type { CongregationPresenceSummary } from '../../types/Congregation.types'
import { PRESENCE_STATUS_OPTIONS, statusText, toCongregationListQuery, type CongregationKindConfig } from '../../utils/congregationUtils'

export interface CongregationPresenceTabProps {
  kind: CongregationKindConfig
  canWrite: boolean
}

/** The Congregations tab: the congregations of the type present in the diocese, paged, sorted and searched on the server, with a Status filter, View (Congregation Details), Edit and Delete; Pending Approvals (RC8) counts what waits in the Approvals tab. */
export function CongregationPresenceTab({ kind, canWrite }: CongregationPresenceTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteCongregation(kind)
  const pending = usePendingApprovalCounts(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<CongregationPresenceSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationList(kind, toCongregationListQuery(state, status))
  const pendingCounts = pending.data
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(kind.title, result); setToDelete(null) },
      onError: (e) => { notify.failure(kind.title, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationPresenceSummary>[]>(() => [
    { id: 'name', header: 'Congregation', accessorKey: 'congregationName' },
    { id: 'abbreviation', header: 'Abbreviation', accessorFn: (row) => row.abbreviation ?? '-' },
    { id: 'province', header: 'Province', accessorFn: (row) => row.provinceName ?? '-' },
    { id: 'houses', header: 'Houses', accessorKey: 'houseCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'members', header: 'Members', accessorKey: 'memberCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'awayNow', header: 'Away Now', accessorKey: 'awayNowCount', enableSorting: false, meta: { align: 'right' } },
    {
      id: 'pending',
      header: 'Pending Approvals',
      accessorFn: (row) => pendingCounts?.get(row.id) ?? 0,
      enableSorting: false,
      meta: { align: 'right' },
      cell: ({ row }) => {
        const count = pendingCounts?.get(row.original.id) ?? 0
        return count > 0 ? <Badge tone="warning">{count}</Badge> : count
      },
    },
    { id: 'arrivedOn', header: 'Arrived On', accessorFn: (row) => formatDate(row.arrivedOn) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(PRESENCE_STATUS_OPTIONS, row.status),
      cell: ({ row }) => <Badge tone={row.original.status === 1 ? 'success' : 'neutral'} dot>{statusText(PRESENCE_STATUS_OPTIONS, row.original.status)}</Badge>,
    },
    actionsColumn<CongregationPresenceSummary>((row) => [
      { key: 'view', id: `menuItemView${kind.label}Congregation`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(kind.detailPath, { state: { id: row.id } }) } },
      ...(canWrite
        ? [
            { key: 'edit', id: `menuItemEdit${kind.label}Congregation`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(kind.editPath, { state: { id: row.id } }) } },
            { key: 'delete', id: `menuItemDelete${kind.label}Congregation`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [canWrite, kind, navigate, pendingCounts])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}CongregationStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...PRESENCE_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Congregations`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or abbreviation..."
        exportFileName={kind.exportFileName}
        emptyTitle="No Congregations Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first congregation.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id={`dlgDelete${kind.label}Congregation`}
        open={toDelete !== null}
        title="Delete Congregation"
        message={`Delete ${toDelete?.congregationName ?? 'This Congregation'} From The Diocese? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
