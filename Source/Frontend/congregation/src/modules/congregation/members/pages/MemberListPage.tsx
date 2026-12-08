import { useMemo, useState } from 'react'
import { ArrowRightLeft, Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { formatDate } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { TransferMemberModal } from '../components/TransferMemberModal'
import { useDeleteMember, useMemberHouses, useMemberPresences, useMembers } from '../hooks/useMembers'
import type { MemberSummary } from '../types/Member.types'
import {
  MEMBER_KIND_OPTIONS,
  MEMBER_PATHS,
  MEMBER_STATUS_OPTIONS,
  memberListName,
  memberStatusTone,
  statusText,
  toLookupOptions,
  toMemberQuery,
  toPresenceOptions,
} from '../utils/memberUtils'

const PAGE_TITLE = 'Members'

/**
 * Members: the members of the congregation in every diocese of the scope (a Local Superior: the residents of the own house), with Name, Kind, Diocese, House, House
 * Role, Status, Away and the profession dates, paged, sorted and searched on the server, with the Diocese, House and Status filters. A Provincial adds (the
 * member form creates the religious person, RC18), transfers to another diocese and deletes; both roles view and edit (a preview: the API decides).
 */
export default function MemberListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.members)
  const role = usePortalRole()
  const presences = useMemberPresences()
  const remove = useDeleteMember()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [presenceId, setPresenceId] = useState<string | null>(null)
  const [houseId, setHouseId] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [toTransfer, setToTransfer] = useState<MemberSummary | null>(null)
  const [toDelete, setToDelete] = useState<MemberSummary | null>(null)
  //#endregion

  //#region Functions
  const houses = useMemberHouses(toPositiveInt(presenceId))
  const { data, isLoading, isFetching, error } = useMembers(toMemberQuery(state, presenceId, houseId, status))
  const canManage = access.canWrite && role.isProvincial
  //#endregion

  //#region Handlers
  const handlePresenceChange = (value: string | null) => {
    setPresenceId(value)
    setHouseId(null)
    setState({ ...state, pageIndex: 0 })
  }

  const handleHouseChange = (value: string | null) => {
    setHouseId(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => memberListName(row) },
    { id: 'kind', header: 'Kind', accessorFn: (row) => statusText(MEMBER_KIND_OPTIONS, row.memberKind) },
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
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
    // Edit, Delete, then the other actions (owner order 2026-12-07).
    actionsColumn<MemberSummary>((row) => [
      ...(access.canWrite
        ? [{ key: 'edit', id: 'menuItemEditMember', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(MEMBER_PATHS.edit, { state: { id: row.id } }) } }]
        : []),
      ...(canManage
        ? [{ key: 'delete', id: 'menuItemDeleteMember', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
      { key: 'view', id: 'menuItemViewMember', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(MEMBER_PATHS.details, { state: { id: row.id } }) } },
      ...(canManage
        ? [{ key: 'transfer', id: 'menuItemTransferMember', label: 'Transfer', icon: <Icon as={ArrowRightLeft} />, onSelect: () => { setToTransfer(row) } }]
        : []),
    ]),
  ], [access.canWrite, canManage, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={canManage ? <Button id="btnAddMember" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MEMBER_PATHS.add) }}>Add Member</Button> : undefined}
      />
      <FilterBar>
        <Select id="filterMemberDiocese" label="Diocese" placeholder="All" clearable options={toPresenceOptions(presences.data ?? [])} value={presenceId} onChange={handlePresenceChange} loading={presences.isFetching} />
        <Select id="filterMemberHouse" label="House" placeholder="All" clearable options={toLookupOptions(houses.data ?? [])} value={houseId} onChange={handleHouseChange} loading={houses.isFetching} />
        <Select id="filterMemberStatus" label="Status" placeholder="All" clearable searchable={false} options={[...MEMBER_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMembers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by first or last name..."
        exportFileName="members"
        emptyTitle="No Members Found"
        emptyDescription={canManage ? 'Try a different search, or add the first member.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {toTransfer ? <TransferMemberModal pageTitle={PAGE_TITLE} member={toTransfer} onClose={() => { setToTransfer(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteMember"
        open={toDelete !== null}
        title="Delete Member"
        message="Are you sure to delete this Member from the congregation?"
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
