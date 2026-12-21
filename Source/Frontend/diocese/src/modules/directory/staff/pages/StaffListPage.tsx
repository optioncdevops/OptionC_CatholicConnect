import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { joinFilled } from '@app/utilities/valueConvert'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { useDeleteStaff, useStaffList } from '../hooks/useStaff'
import type { StaffSummary } from '../types/Staff.types'
import { STAFF_PATHS, isStaffEditable, toStaffQuery } from '../utils/staffUtils'

const PAGE_TITLE = 'Staff Details'

/**
 * The staff directory of the diocese (legacy `/staff`): every diocese-portal account, the administrator and the staff, with the role, paged, sorted and searched on the server.
 * Only an account with a staff record that is not the administrator can be opened, edited or deleted here (the administrator is managed from User Rights); the API refuses the others.
 */
export default function StaffListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(STAFF_PATHS.list)
  const remove = useDeleteStaff()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<StaffSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useStaffList(toStaffQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffSummary>[]>(() => [
    { id: 'code', header: 'Staff Id', accessorFn: (staff) => staff.code ?? '-' },
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorFn: (staff) => staff.lastName ?? '-' },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (staff) => formatPhoneDisplay(staff.mobile) || '-' },
    { id: 'email', header: 'Email', accessorFn: (staff) => staff.email ?? '-' },
    {
      id: 'role',
      header: 'Role',
      accessorFn: (staff) => (staff.isAdministrator ? joinFilled([staff.roleName, 'Administrator'], ', ') : staff.roleName ?? '-'),
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Text>{row.original.roleName ?? '-'}</Text>
          <Show when={row.original.isAdministrator}>
            <Badge tone="info">Administrator</Badge>
          </Show>
        </Row>
      ),
    },
    {
      id: 'isActive',
      header: 'Status',
      accessorFn: (staff) => (staff.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    actionsColumn<StaffSummary>((staff) => (!isStaffEditable(staff) ? [] : [
          { key: 'edit', id: access.canWrite ? 'menuItemEditStaff' : 'menuItemViewStaff', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate(STAFF_PATHS.edit, { state: { id: staff.id } }) } },
          ...(access.canWrite ? [
            { key: 'delete', id: 'menuItemDeleteStaff', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(staff) } }
          ] : []),
        ]), (staff) => joinFilled([staff.firstName, staff.lastName], ' ')),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <Row gap={2}>
            <Button id="btnImportStaff" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate(STAFF_PATHS.import) }}>Import</Button>
            <Button id="btnAddStaff" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(STAFF_PATHS.add) }}>Add Staff</Button>
          </Row>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblStaff"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="staff-details"
        onRowClick={(row) => { if (isStaffEditable(row)) void navigate(STAFF_PATHS.edit, { state: { id: row.id } }) }}
        emptyTitle="No Staff Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first staff member.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteStaff"
        open={toDelete !== null}
        title="Delete Staff"
        message="Are you sure to delete this Staff Member? This cannot be undone."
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
