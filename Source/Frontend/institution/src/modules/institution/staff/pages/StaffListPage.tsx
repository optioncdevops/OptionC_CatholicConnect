import { useMemo, useState } from 'react'
import { CalendarCheck, Eye, FileSpreadsheet, Pencil, Plus, ShieldCheck, Trash2, UserCheck, UserMinus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteStaff, useSetStaffAdmin, useSetStaffSignIn, useStaffJobRoles, useStaffList } from '../hooks/useStaff'
import type { StaffRow } from '../types/Staff.types'
import { ADMIN_PORTAL_ROLE, DEFAULT_STAFF_STATUS, STAFF_PATHS, STAFF_SOURCE_OPTIONS, STAFF_STATUS_OPTIONS, sourceTone, toJobRoleOptions, toStaffQuery } from '../utils/staffUtils'
import { EndStaffModal } from './partials/EndStaffModal'

const PAGE_TITLE = 'Staff'

/** A confirmed row action: delete, Can Sign In on / off, Admin on / off. */
interface PendingAction {
  kind: 'delete' | 'signIn' | 'admin'
  row: StaffRow
  value: boolean
}

/**
 * Staff (feature 3, IN10, IN15, IN25): the institution's staff bound on the server (rule F-14; sort keys `name`, `jobRole`, `category`, `source`, `dateFrom`, `dateTo`) with
 * Status, Job Role and Source filters. Manage access adds, edits, ends and deletes rows and imports staff; a row assigned by a congregation is read only (IN25). Only the
 * Institution Admin switches Can Sign In (account and invitation) and marks a row Admin; the server checks every rule again.
 */
export default function StaffListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.staff)
  const user = useSession((state) => state.user)
  const jobRoles = useStaffJobRoles()
  const remove = useDeleteStaff()
  const signIn = useSetStaffSignIn()
  const admin = useSetStaffAdmin()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(DEFAULT_STAFF_STATUS)
  const [jobRole, setJobRole] = useState<string | null>(null)
  const [source, setSource] = useState<string | null>(null)
  const [pending, setPending] = useState<PendingAction | null>(null)
  const [toEnd, setToEnd] = useState<StaffRow | null>(null)
  //#endregion

  //#region Functions
  const isAdmin = user?.roleId === ADMIN_PORTAL_ROLE
  const { data, isLoading, isFetching, error } = useStaffList(toStaffQuery(state, status, jobRole, source))
  const jobRoleOptions = useMemo(() => toJobRoleOptions(jobRoles.data ?? []), [jobRoles.data])
  const busy = remove.isPending || signIn.isPending || admin.isPending
  //#endregion

  //#region Handlers
  const handleFilter = (set: (value: string | null) => void) => (value: string | null) => {
    set(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmPending = () => {
    if (!pending) return
    const done = { onSuccess: (result: Parameters<typeof notify.result>[1]) => { notify.result(PAGE_TITLE, result); setPending(null) }, onError: (e: unknown) => { notify.failure(PAGE_TITLE, e); setPending(null) } }
    if (pending.kind === 'delete') remove.mutate(pending.row.id, done)
    else if (pending.kind === 'signIn') signIn.mutate({ id: pending.row.id, canSignIn: pending.value }, done)
    else admin.mutate({ id: pending.row.id, isPortalAdmin: pending.value }, done)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffRow>[]>(() => [
    actionsColumn<StaffRow>((row) => {
      const current = row.dateTo === null
      return [
        { key: 'view', id: 'menuItemViewStaff', label: 'View Details', icon: <Icon as={Eye} />, onSelect: () => { void navigate(STAFF_PATHS.details, { state: { id: row.id } }) } },
        ...(access.canWrite && !row.isReadOnly && current
          ? [
              { key: 'edit', id: 'menuItemEditStaff', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(STAFF_PATHS.edit, { state: { id: row.id } }) } },
              { key: 'end', id: 'menuItemEndStaff', label: 'End Role', icon: <Icon as={CalendarCheck} />, onSelect: () => { setToEnd(row) } },
            ]
          : []),
        ...(isAdmin && current
          ? [
              row.canSignIn
                ? { key: 'signInOff', id: 'menuItemRemoveSignIn', label: 'Remove Sign In', icon: <Icon as={UserMinus} />, onSelect: () => { setPending({ kind: 'signIn', row, value: false }) } }
                : { key: 'signInOn', id: 'menuItemGiveSignIn', label: 'Give Sign In', icon: <Icon as={UserCheck} />, disabled: !row.hasEmail, disabledReason: 'Add An Email Before Switching Can Sign In On.', onSelect: () => { setPending({ kind: 'signIn', row, value: true }) } },
              { key: 'admin', id: 'menuItemToggleAdmin', label: row.isPortalAdmin ? 'Remove Admin' : 'Make Admin', icon: <Icon as={ShieldCheck} />, onSelect: () => { setPending({ kind: 'admin', row, value: !row.isPortalAdmin }) } },
            ]
          : []),
        ...(access.canWrite && !row.isReadOnly
          ? [{ key: 'delete', id: 'menuItemDeleteStaff', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setPending({ kind: 'delete', row, value: true }) } }]
          : []),
      ]
    }, (row) => row.name),
    {
      id: 'name',
      header: 'Name',
      accessorKey: 'name',
      cell: ({ row }) => (
        <Stack gap={0}>
          <Text weight="semibold">{row.original.name}</Text>
          <Text size="xs" tone="muted">{row.original.email ?? '-'}</Text>
        </Stack>
      ),
    },
    { id: 'jobRole', header: 'Job Role', accessorKey: 'jobRoleName' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'source', header: 'Source', accessorKey: 'sourceName', cell: ({ row }) => <Badge tone={sourceTone(row.original.source)}>{row.original.sourceName}</Badge> },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : '-') },
    {
      id: 'canSignIn',
      header: 'Can Sign In',
      enableSorting: false,
      accessorFn: (row) => (row.canSignIn ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.canSignIn ? 'success' : 'neutral'} dot>{row.original.canSignIn ? 'Yes' : 'No'}</Badge>,
    },
    {
      id: 'admin',
      header: 'Admin',
      enableSorting: false,
      accessorFn: (row) => (row.isPortalAdmin ? 'Admin' : '-'),
      cell: ({ row }) => (row.original.isPortalAdmin ? <Badge tone="info">Admin</Badge> : '-'),
    },
  ], [access.canWrite, isAdmin, navigate])
  //#endregion

  //#region Render
  const confirmTitle = pending?.kind === 'delete' ? 'Delete Staff Row' : pending?.kind === 'signIn' ? (pending.value ? 'Give Sign In' : 'Remove Sign In') : pending?.value ? 'Make Admin' : 'Remove Admin'
  const confirmMessage = pending?.kind === 'delete'
    ? 'Are you sure to delete this staff row? Use End Role when the person has left; Delete is for a row entered by mistake.'
    : pending?.kind === 'signIn'
      ? (pending.value ? 'Are you sure to give sign-in access to this staff member? An invitation is sent to the email of the row.' : 'Are you sure to remove the sign-in access of this staff member?')
      : pending?.value ? 'Are you sure to make this staff member an institution admin?' : 'Are you sure to remove this staff member as institution admin?'

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <Row gap={2}>
            <Button id="btnImportStaff" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} onClick={() => { void navigate(STAFF_PATHS.import) }}>Import Staff</Button>
            <Button id="btnAddStaff" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(STAFF_PATHS.add) }}>Add Staff</Button>
          </Row>
        ) : undefined}
      />
      <FilterBar>
        <Select id="filterStaffStatus" label="Status" placeholder="All" clearable searchable={false} options={STAFF_STATUS_OPTIONS} value={status} onChange={handleFilter(setStatus)} />
        <Select id="filterStaffJobRole" label="Job Role" placeholder="All" clearable options={jobRoleOptions} value={jobRole} onChange={handleFilter(setJobRole)} />
        <Select id="filterStaffSource" label="Source" placeholder="All" clearable searchable={false} options={STAFF_SOURCE_OPTIONS} value={source} onChange={handleFilter(setSource)} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblStaff"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="staff"
        emptyTitle="No Staff Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first staff person.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <EndStaffModal row={toEnd} pageTitle={PAGE_TITLE} onClose={() => { setToEnd(null) }} />
      <ConfirmDialog
        id="dlgStaffAction"
        open={pending !== null}
        title={confirmTitle}
        message={confirmMessage}
        recordName={pending?.row.name}
        confirmLabel={pending?.kind === 'delete' ? 'Delete' : 'Confirm'}
        tone={pending?.kind === 'delete' ? 'danger' : undefined}
        loading={busy}
        onConfirm={confirmPending}
        onCancel={() => { setPending(null) }}
      />
    </Stack>
  )
  //#endregion
}
