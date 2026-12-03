import { useCallback, useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, UserCheck, UserMinus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useEndAccess, useStaffList } from '../../hooks/useStaff'
import type { StaffRow } from '../../types/Staff.types'
import { USER_DETAILS_TITLE } from '../../utils/seminariansUtils'
import { STAFF_STATUS, STAFF_STATUS_LABEL, STAFF_STATUS_TONE, groupLabels, roleLabel, toStaffQuery } from '../../utils/staffUtils'
import { StaffFormModal } from './StaffFormModal'

/**
 * The Staff tab of User Details: the staff of the seminary (Admin, Formator, Faculty) with their permission groups and access dates, paged, searched and sorted on
 * the server. A religious assigned by a congregation arrives without a role until the Admin gives one. The Seminary API gates these calls on feature 12
 * (Administration > Staff Rights), so the page shows this tab only to a person whose menu holds that page.
 * Seminary API: `Staff/GetStaffList`, `Staff/EndStaffAccess` (the form calls the rest).
 */
export function StaffTab() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [toEnd, setToEnd] = useState<StaffRow | null>(null)
  //#endregion

  //#region Hooks
  const { data, isLoading, isFetching, error, refetch } = useStaffList(toStaffQuery(state))
  const endAccess = useEndAccess()
  //#endregion

  //#region Functions
  const openForm = useCallback((id: number | null) => {
    setEditingId(id)
    setFormOpen(true)
  }, [])
  //#endregion

  //#region Handlers
  const handleEndAccess = () => {
    if (!toEnd) return
    endAccess.mutate(toEnd.id, {
      onSuccess: (result) => { notify.result(USER_DETAILS_TITLE, result); setToEnd(null) },
      onError: (e) => { notify.failure(USER_DETAILS_TITLE, e); setToEnd(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffRow>[]>(() => [
    {
      id: 'name',
      header: 'Name',
      accessorKey: 'name',
      cell: ({ row }) => (
        <Stack gap={0}>
          <Text weight="semibold">{row.original.name}</Text>
          <Text size="xs" tone="muted">{row.original.email}</Text>
        </Stack>
      ),
    },
    {
      id: 'role',
      header: 'Role',
      enableSorting: false,
      accessorFn: (staff) => roleLabel(staff),
      cell: ({ row }) => (roleLabel(row.original) === '' ? <Badge tone="warning" dot>No Role Yet</Badge> : <Text>{roleLabel(row.original)}</Text>),
    },
    {
      id: 'groups',
      header: 'Permission Groups',
      enableSorting: false,
      accessorFn: (staff) => groupLabels(staff).join(', ') || '-',
      cell: ({ row }) => (groupLabels(row.original).length === 0 ? <Text tone="muted">-</Text> : <Row gap={1} wrap>{groupLabels(row.original).map((group) => <Badge key={group} tone="primary">{group}</Badge>)}</Row>),
    },
    { id: 'startDate', header: 'Start Date', accessorKey: 'startDate', cell: ({ row }) => formatDate(row.original.startDate) },
    { id: 'endDate', header: 'End Date', enableSorting: false, accessorFn: (staff) => staff.endDate ?? '', cell: ({ row }) => formatDate(row.original.endDate) || '-' },
    { id: 'status', header: 'Status', accessorFn: (staff) => STAFF_STATUS_LABEL[staff.status] ?? '', cell: ({ row }) => <Badge tone={STAFF_STATUS_TONE[row.original.status] ?? 'neutral'} dot>{STAFF_STATUS_LABEL[row.original.status] ?? ''}</Badge> },
    actionsColumn<StaffRow>((staff) => [
      roleLabel(staff) === ''
        ? { key: 'role', id: 'menuItemGiveRole', label: 'Give Role', icon: <Icon as={UserCheck} />, onSelect: () => { openForm(staff.id) } }
        : { key: 'edit', id: 'menuItemEditStaff', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { openForm(staff.id) } },
      {
        key: 'end', id: 'menuItemEndAccess', label: 'End Access', icon: <Icon as={UserMinus} />, tone: 'danger',
        disabled: staff.status === STAFF_STATUS.ended || staff.isAdministrator, disabledReason: staff.isAdministrator ? 'The Administrator Keeps Access.' : 'Access Has Ended.', onSelect: () => { setToEnd(staff) },
      },
    ], (staff) => staff.name),
  ], [openForm])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={USER_DETAILS_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblStaff"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(staff) => String(staff.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="staff"
        emptyTitle="No Staff Found"
        emptyDescription="Try another search, or add a staff member."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StaffFormModal open={formOpen} staffId={editingId} onClose={() => { setFormOpen(false) }} />
      <ConfirmDialog
        id="dlgEndAccess"
        open={toEnd !== null}
        title="End Access"
        message={`End the access of ${toEnd?.name ?? 'this person'} today? They can no longer sign in to this seminary.`}
        confirmLabel="End Access"
        tone="danger"
        confirmIcon={<Icon as={UserMinus} />}
        loading={endAccess.isPending}
        onConfirm={handleEndAccess}
        onCancel={() => { setToEnd(null) }}
      />
    </Stack>
  )
  //#endregion
}
