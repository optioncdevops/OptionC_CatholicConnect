import { useCallback, useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, Plus, Send, UserCheck, UserMinus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, TabPanel, Tabs } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { useEndAccess, useResendInvitation, useStaffList } from '../hooks/useStaffRights'
import type { StaffRow } from '../types/StaffRights.types'
import { ROLE_FILTER_OPTIONS, STATUS_OPTIONS, STATUS_TONE, filterStaff } from '../utils/staffRightsUtils'
import { StaffFormModal } from './partials/StaffFormModal'
import { UserRightsMatrix } from './partials/UserRightsMatrix'

const PAGE_TITLE = 'Staff And Rights'

type TabKey = 'staff' | 'rights'

/**
 * Administration > Staff And Rights: the staff of the seminary (Admin, Formator, Faculty) with their permission groups, Confidential Documents right and
 * access dates, and User Rights (a tick per menu per person). A religious assigned by a congregation arrives without a role until the Admin gives one.
 */
export default function StaffRightsPage() {
  //#region Hooks
  const me = useSession((state) => state.user?.id)
  const { data = [], isLoading, isFetching, error, refetch } = useStaffList()
  const endAccess = useEndAccess()
  const { mutate: resendInvitation } = useResendInvitation()
  //#endregion

  //#region States
  const [tab, setTab] = useState<TabKey>('staff')
  const [role, setRole] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [editing, setEditing] = useState<StaffRow | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [toEnd, setToEnd] = useState<StaffRow | null>(null)
  //#endregion

  //#region Functions
  const rows = useMemo(() => filterStaff(data, role, status), [data, role, status])
  const openForm = useCallback((staff: StaffRow | null) => {
    setEditing(staff)
    setFormOpen(true)
  }, [])
  //#endregion

  //#region Handlers
  const handleEndAccess = () => {
    if (!toEnd) return
    endAccess.mutate(toEnd.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToEnd(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToEnd(null) },
    })
  }
  const handleResend = useCallback((staff: StaffRow) => {
    resendInvitation(staff.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [resendInvitation])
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
      accessorKey: 'roleLabel',
      cell: ({ row }) => (row.original.roles.length === 0 ? <Badge tone="warning" dot>No Role Yet</Badge> : <Text>{row.original.roleLabel}</Text>),
    },
    {
      id: 'groups',
      header: 'Permission Groups',
      accessorFn: (staff) => staff.groups.join(', ') || '-',
      cell: ({ row }) => (row.original.groups.length === 0 ? <Text tone="muted">-</Text> : <Row gap={1} wrap>{row.original.groups.map((group) => <Badge key={group} tone="primary">{group}</Badge>)}</Row>),
    },
    {
      id: 'confidential',
      header: 'Confidential Documents',
      accessorFn: (staff) => (staff.confidential ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.confidential ? 'gold' : 'neutral'}>{row.original.confidential ? 'Yes' : 'No'}</Badge>,
    },
    { id: 'startDate', header: 'Start Date', accessorKey: 'startDate', cell: ({ row }) => formatDate(row.original.startDate) },
    { id: 'endDate', header: 'End Date', accessorFn: (staff) => staff.endDate ?? '', cell: ({ row }) => formatDate(row.original.endDate) || '-' },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={STATUS_TONE[row.original.status]} dot>{row.original.status}</Badge> },
    { id: 'source', header: 'Source', accessorKey: 'source' },
    actionsColumn<StaffRow>((staff) => [
      staff.roles.length === 0
        ? { key: 'role', id: 'menuItemGiveRole', label: 'Give Role', icon: <Icon as={UserCheck} />, onSelect: () => { openForm(staff) } }
        : { key: 'edit', id: 'menuItemEditStaff', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { openForm(staff) } },
      { key: 'resend', id: 'menuItemResendInvitation', label: 'Resend Invitation', icon: <Icon as={Send} />, disabled: staff.status === 'Ended', disabledReason: 'Access Has Ended.', onSelect: () => { handleResend(staff) } },
      {
        key: 'end', id: 'menuItemEndAccess', label: 'End Access', icon: <Icon as={UserMinus} />, tone: 'danger',
        disabled: staff.status === 'Ended' || `staff-${String(staff.id)}` === me, disabledReason: staff.status === 'Ended' ? 'Access Has Ended.' : 'You Cannot End Your Own Access.', onSelect: () => { setToEnd(staff) },
      },
    ], (staff) => staff.name),
  ], [me, openForm, handleResend])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        breadcrumbs={[{ label: 'Administration' }, { label: PAGE_TITLE }]}
        actions={tab === 'staff' ? <Button id="btnAddStaff" startIcon={<Icon as={Plus} />} onClick={() => { openForm(null) }}>Add Staff</Button> : undefined}
      />
      <Tabs id="tabsStaffRights" value={tab} onChange={setTab} items={[{ key: 'staff', id: 'tabStaff', label: 'Staff' }, { key: 'rights', id: 'tabUserRights', label: 'User Rights' }]} />
      <Show when={tab === 'staff'}>
        <TabPanel tabsId="tabsStaffRights" tabKey="staff" tabId="tabStaff">
          <Stack gap={4}>
            <Show when={error}>
              <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
            </Show>
            <DataTable
              id="tblStaff"
              columns={columns}
              data={rows}
              getRowId={(staff) => String(staff.id)}
              loading={isLoading || isFetching}
              error={error ? errorMessage(error) : undefined}
              onRetry={() => { void refetch() }}
              exportFileName="staff-and-rights"
              filters={(
                <Row gap={3} wrap align="end">
                  <Select id="filterRole" label="Role" placeholder="All roles" options={ROLE_FILTER_OPTIONS} value={role} onChange={setRole} searchable={false} />
                  <Select id="filterStatus" label="Status" placeholder="All statuses" options={STATUS_OPTIONS} value={status} onChange={setStatus} searchable={false} />
                </Row>
              )}
              emptyTitle="No Staff Found"
              emptyDescription="Try another filter, or add a staff member."
            />
          </Stack>
        </TabPanel>
      </Show>
      <Show when={tab === 'rights'}>
        <TabPanel tabsId="tabsStaffRights" tabKey="rights" tabId="tabUserRights">
          <UserRightsMatrix />
        </TabPanel>
      </Show>
      <StaffFormModal open={formOpen} staff={editing} onClose={() => { setFormOpen(false) }} />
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
