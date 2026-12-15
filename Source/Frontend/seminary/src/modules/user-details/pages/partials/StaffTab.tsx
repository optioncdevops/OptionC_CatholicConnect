import { useCallback, useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, UserCheck, UserMinus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useEndAccess, useSetStaffActive, useStaffList } from '../../hooks/useStaff'
import type { StaffRow } from '../../types/Staff.types'
import { USER_DETAILS_TITLE } from '../../utils/seminariansUtils'
import { STAFF_PATHS, STAFF_STATUS, STAFF_STATUS_LABEL, STAFF_STATUS_TONE, groupLabels, toStaffQuery } from '../../utils/staffUtils'

/**
 * The Staff tab of User Details: the staff of the seminary (Admin, Formator, Faculty) with their permission groups and access dates, paged, searched and sorted on
 * the server. A religious assigned by a congregation arrives without a role until the Admin gives one. The Seminary API gates these calls on feature 12
 * (Administration > Staff Rights), so the page shows this tab only to a person whose menu holds that page.
 * Seminary API: `Staff/GetStaffList`, `Staff/EndStaffAccess` (the Add Staff and Edit Staff page calls the rest).
 */
export function StaffTab() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toEnd, setToEnd] = useState<StaffRow | null>(null)
  //#endregion

  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error, refetch } = useStaffList(toStaffQuery(state))
  const endAccess = useEndAccess()
  const { mutate: setActive, isPending: settingActive } = useSetStaffActive()
  //#endregion

  //#region Functions
  const openForm = useCallback((id: number) => { void navigate(STAFF_PATHS.edit, { state: { id } }) }, [navigate])
  //#endregion

  //#region Handlers
  const handleActive = useCallback((staff: StaffRow, isActive: boolean) => {
    setActive({ id: staff.id, isActive }, {
      onSuccess: (result) => { notify.result(USER_DETAILS_TITLE, result) },
      onError: (e) => { notify.failure(USER_DETAILS_TITLE, e) },
    })
  }, [setActive])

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
      accessorFn: (staff) => staff.roleNames,
      cell: ({ row }) => (row.original.roleNames === '' ? <Badge tone="warning" dot>No Role Yet</Badge> : <Text>{row.original.roleNames}</Text>),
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
    {
      id: 'active',
      header: 'Active',
      enableSorting: false,
      accessorFn: (staff) => (staff.status === STAFF_STATUS.ended ? 'Access Ended' : staff.accountIsActive ? 'Active' : 'Inactive'),
      // Access that has ended cannot sign in, whatever the account switch says: the switch shows off and locked, so the grid never reads "Ended" and "Active" together.
      cell: ({ row }) => {
        const ended = row.original.status === STAFF_STATUS.ended
        return (
          <CommonSwitch name={`chkActive${String(row.original.id)}`} label={ended ? 'Access Ended' : row.original.accountIsActive ? 'Active' : 'Inactive'} size="sm" checked={!ended && row.original.accountIsActive} disabled={ended || row.original.isAdministrator || settingActive} onCheckedChange={(checked) => { handleActive(row.original, checked) }} />
        )
      },
    },
    actionsColumn<StaffRow>((staff) => [
      staff.roleNames === ''
        ? { key: 'role', id: 'menuItemGiveRole', label: 'Give Role', icon: <Icon as={UserCheck} />, onSelect: () => { openForm(staff.id) } }
        : { key: 'edit', id: 'menuItemEditStaff', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { openForm(staff.id) } },
      {
        key: 'end', id: 'menuItemEndAccess', label: 'End Access', icon: <Icon as={UserMinus} />, tone: 'danger',
        disabled: staff.status === STAFF_STATUS.ended || staff.isAdministrator, disabledReason: staff.isAdministrator ? 'The Administrator Keeps Access.' : 'Access Has Ended.', onSelect: () => { setToEnd(staff) },
      },
    ], (staff) => staff.name),
  ], [openForm, handleActive, settingActive])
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
      <ConfirmDialog
        id="dlgEndAccess"
        open={toEnd !== null}
        title="End Access"
        message="Are you sure to end the access of this staff member today? They can no longer sign in to this seminary."
        confirmLabel="End Access"
        tone="warning"
        confirmIcon={<Icon as={UserMinus} />}
        loading={endAccess.isPending}
        onConfirm={handleEndAccess}
        onCancel={() => { setToEnd(null) }}
      />
    </Stack>
  )
  //#endregion
}
