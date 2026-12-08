import { useMemo, useState } from 'react'
import { Archive, Pencil, Plus, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useArchiveStaff, useDeleteStaff, useStaffList } from '../hooks/useStaff'
import type { StaffRow } from '../types/Staff.types'
import { staffStatusTone, toStaffQuery } from '../utils/staffUtils'

const PAGE_TITLE = 'Staff'

/**
 * Staff (legacy `staff`, "Staff Details"): the staff accounts of the signed-in user's parish, paged, searched (prefix of the name, id or sign-in
 * e-mail) and sorted on the server (the column ids are the sort keys the API whitelists: `code`, `name`, `role`, `createdOn`, `status`). The API
 * refuses the user's own account, an Admin account for a user who is not Admin, and anything of another parish, with its message; an archived staff
 * member moves to Archive Users.
 */
export default function StaffListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/staff')
  const archive = useArchiveStaff()
  const remove = useDeleteStaff()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toArchive, setToArchive] = useState<StaffRow | null>(null)
  const [toDelete, setToDelete] = useState<StaffRow | null>(null)
  const { data, isLoading, isFetching, error } = useStaffList(toStaffQuery(state))
  //#endregion

  //#region Handlers
  const backAPage = () => {
    if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
  }

  const confirmArchive = () => {
    if (!toArchive) return
    archive.mutate(toArchive.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToArchive(null); backAPage() },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToArchive(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null); backAPage() },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile ?? '-', enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? row.loginEmail, enableSorting: false },
    { id: 'role', header: 'Primary Role', accessorKey: 'primaryRoleName' },
    { id: 'createdOn', header: 'Created Date', accessorFn: (row) => formatDate(row.createdAt) },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Disabled'), cell: ({ row }) => (
      <Stack gap={1}>
        <Badge tone={staffStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Disabled'}</Badge>
        <Show when={row.original.isLocked}><Badge tone="warning">Locked</Badge></Show>
      </Stack>
    ) },
    actionsColumn<StaffRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditStaff' : 'menuItemViewStaff', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-staff', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [
            { key: 'archive', id: 'menuItemArchiveStaff', label: 'Disable', icon: <Icon as={Archive} />, onSelect: () => { setToArchive(row) } },
            { key: 'delete', id: 'menuItemDeleteStaff', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Row gap={2}>
              <Button id="btnImportStaff" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate('/import-staff') }}>Import</Button>
              <Button id="btnAddStaff" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-staff') }}>Add Staff</Button>
            </Row>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblStaff"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-staff', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="staff"
        emptyTitle="No Staff Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first staff member.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgArchiveStaff"
        open={toArchive !== null}
        title="Disable Staff"
        message={toArchive ? `${joinFilled([toArchive.firstName, toArchive.lastName], ' ')} Will Be Disabled And Lose Sign-In Access.` : ''}
        confirmLabel="Disable"
        loading={archive.isPending}
        onConfirm={confirmArchive}
        onCancel={() => { setToArchive(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteStaff"
        open={toDelete !== null}
        title="Delete Staff"
        message={toDelete ? `${joinFilled([toDelete.firstName, toDelete.lastName], ' ')} Will Be Deleted With The Sign-In Account. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
