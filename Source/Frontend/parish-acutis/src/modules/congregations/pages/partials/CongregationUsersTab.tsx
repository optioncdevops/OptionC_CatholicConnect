import { useMemo, useState } from 'react'
import { Ban, KeyRound, Pencil, Plus } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { loadAllCongregationUsers, useCongregationUserList, useDeactivateCongregationUser } from '../../hooks/useCongregationUsers'
import type { CongregationUserListQuery, CongregationUserSummary } from '../../types/CongregationUser.types'
import CongregationUserFormModal from './CongregationUserFormModal'
import CongregationUserPasswordModal from './CongregationUserPasswordModal'

const PAGE_TITLE = 'Congregation Details'

/** The label of a portal role. */
const ROLE_LABELS: Readonly<Record<number, string>> = { 1: 'Provincial', 2: 'Local Superior' }

/**
 * The Users tab of a saved congregation (Religious Congregations RC6): the Congregation portal accounts, paged on the server (sort keys `name`, `email`, `role`,
 * `province`, `house`, `diocese`, `status`, `lastSignInAt`). Acutis onboards the congregation by adding its Provincials (one per province when it has provinces);
 * the Provincials invite the Local Superiors in the portal. Every account can be edited, deactivated and given a new password here.
 */
export default function CongregationUsersTab({ congregationId, canWrite }: { congregationId: number; canWrite: boolean }) {
  //#region Hooks
  const deactivate = useDeactivateCongregationUser(congregationId)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [formOpen, setFormOpen] = useState(false)
  const [editUser, setEditUser] = useState<CongregationUserSummary>()
  const [passwordUser, setPasswordUser] = useState<CongregationUserSummary>()
  const [deactivateId, setDeactivateId] = useState<number | null>(null)
  //#endregion

  //#region Functions
  const query: CongregationUserListQuery = {
    congregationId,
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useCongregationUserList(query)
  //#endregion

  //#region Handlers
  const handleAdd = () => {
    setEditUser(undefined)
    setFormOpen(true)
  }

  const handleConfirmDeactivate = () => {
    if (deactivateId === null) return
    deactivate.mutate(deactivateId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setDeactivateId(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setDeactivateId(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationUserSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => `${row.firstName} ${row.lastName}`.trim() },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'role', header: 'Role', accessorFn: (row) => ROLE_LABELS[row.role] ?? '' },
    { id: 'province', header: 'Province', accessorFn: (row) => row.provinceName ?? '' },
    { id: 'house', header: 'House', accessorFn: (row) => row.houseName ?? '' },
    { id: 'diocese', header: 'Diocese', accessorFn: (row) => row.dioceseName ?? '' },
    { id: 'lastSignInAt', header: 'Last Sign In', accessorFn: (row) => formatDateTime(row.lastSignInAt) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    ...(canWrite
      ? [actionsColumn<CongregationUserSummary>((row) => [
        { key: 'edit', id: 'menuItemEditUser', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditUser(row); setFormOpen(true) } },
        { key: 'password', id: 'menuItemResetUserPassword', label: 'Reset Password', icon: <Icon as={KeyRound} />, disabled: !row.isActive, onSelect: () => { setPasswordUser(row) } },
        { key: 'deactivate', id: 'menuItemDeactivateUser', label: 'Deactivate', icon: <Icon as={Ban} />, tone: 'danger' as const, disabled: !row.isActive, onSelect: () => { setDeactivateId(row.id) } },
      ])]
      : []),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={canWrite}>
        <Row justify="end">
          <Button id="btnAddProvincial" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add Provincial</Button>
        </Row>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCongregationUsers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="congregation-users"
        exportAll={{ load: () => loadAllCongregationUsers(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
        emptyTitle="No Users Found"
        emptyDescription={canWrite ? 'Add the Provincial who signs in to the Congregation portal.' : 'This congregation has no portal users.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <CongregationUserFormModal congregationId={congregationId} user={editUser} open={formOpen} pageTitle={PAGE_TITLE} onClose={() => { setFormOpen(false); setEditUser(undefined) }} />
      <CongregationUserPasswordModal congregationId={congregationId} user={passwordUser} pageTitle={PAGE_TITLE} onClose={() => { setPasswordUser(undefined) }} />
      <ConfirmDialog
        id="dlgDeactivateUser"
        open={deactivateId !== null}
        title="Deactivate User"
        message="This User Will No Longer Be Able To Sign In To The Congregation Portal."
        confirmLabel="Deactivate"
        tone="danger"
        loading={deactivate.isPending}
        onConfirm={handleConfirmDeactivate}
        onCancel={() => { setDeactivateId(null) }}
      />
    </Stack>
  )
  //#endregion
}
