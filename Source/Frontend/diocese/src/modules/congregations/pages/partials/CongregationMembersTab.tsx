import { useMemo, useState } from 'react'
import { Eye, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useCongregationHouseOptions, useCongregationMembers, useDeleteCongregationMember } from '../../hooks/useCongregationDetails'
import type { CongregationDetailTabProps, CongregationMemberSummary } from '../../types/Congregation.types'
import { MEMBER_KIND_OPTIONS, MEMBER_STATUS_OPTIONS, memberName, memberStatusTone, statusText, toLookupOptions, toMemberQuery } from '../../utils/congregationUtils'
import { AddMemberModal } from './AddMemberModal'

/**
 * The Members tab: the members of the congregation in the diocese (religious persons and, on the Men menu, pastors), paged, sorted and searched (first or last name prefix) on the
 * server, with the Status and House filters, the House, House Role (the current residence) and Away columns (RC4), Add Member (an existing person), View (Member Details) and
 * Delete (unlink; the person stays and the member's open assignments end today).
 */
export function CongregationMembersTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteCongregationMember(kind)
  const houses = useCongregationHouseOptions(kind, presence.id)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [house, setHouse] = useState<string | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<CongregationMemberSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationMembers(kind, toMemberQuery(presence.id, state, status, house))
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleHouseChange = (value: string | null) => {
    setHouse(value)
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
  const columns = useMemo<ColumnDef<CongregationMemberSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) },
    { id: 'kind', header: 'Kind', accessorFn: (row) => statusText(MEMBER_KIND_OPTIONS, row.memberKind) },
    { id: 'house', header: 'House', accessorFn: (row) => row.houseName ?? '-' },
    { id: 'houseRole', header: 'House Role', accessorFn: (row) => row.houseRoleName ?? '-', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(MEMBER_STATUS_OPTIONS, row.memberStatus),
      cell: ({ row }) => <Badge tone={memberStatusTone(row.original.memberStatus)} dot>{statusText(MEMBER_STATUS_OPTIONS, row.original.memberStatus)}</Badge>,
    },
    {
      id: 'away',
      header: 'Away',
      accessorFn: (row) => (row.isAway ? 'Away' : '-'),
      enableSorting: false,
      cell: ({ row }) => (row.original.isAway ? <Badge tone="warning" dot>Away</Badge> : '-'),
    },
    { id: 'entryDate', header: 'Entry Date', accessorFn: (row) => formatDate(row.entryDate) },
    { id: 'firstProfessionDate', header: 'First Profession', accessorFn: (row) => formatDate(row.firstProfessionDate) },
    { id: 'perpetualProfessionDate', header: 'Perpetual Profession', accessorFn: (row) => formatDate(row.perpetualProfessionDate) },
    actionsColumn<CongregationMemberSummary>((row) => [
      { key: 'view', id: `menuItemView${kind.label}Member`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(kind.memberPath, { state: { id: row.id } }) } },
      ...(canWrite
        ? [{ key: 'delete', id: `menuItemDelete${kind.label}Member`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [canWrite, kind, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}MemberStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...MEMBER_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
        <Select id={`filter${kind.label}MemberHouse`} label="House" placeholder="All" clearable options={toLookupOptions(houses.data?.houses ?? [])} value={house} onChange={handleHouseChange} loading={houses.isFetching} />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnAdd${kind.label}Member`} startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Member</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Members`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by first or last name..."
        exportFileName={`${kind.exportFileName}-members`}
        emptyTitle="No Members Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first member.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={adding}>
        <AddMemberModal kind={kind} presenceId={presence.id} onClose={() => { setAdding(false) }} />
      </Show>
      <ConfirmDialog
        id={`dlgDelete${kind.label}Member`}
        open={toDelete !== null}
        title="Delete Member"
        message={`Remove ${toDelete ? memberName(toDelete) : 'This Member'} From The Congregation? The Person Is Kept.`}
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
