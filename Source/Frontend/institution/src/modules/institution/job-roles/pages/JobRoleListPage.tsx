import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteJobRole, useJobRoleList } from '../hooks/useJobRoles'
import type { JobRoleRow } from '../types/JobRole.types'
import { JOB_ROLE_STATUS_OPTIONS, toJobRoleQuery } from '../utils/jobRoleUtils'
import { JobRoleModal } from './partials/JobRoleModal'

const PAGE_TITLE = 'Job Roles'

/** The dialog target: an add (no id) or an edit of one role. */
interface ModalTarget {
  editId?: number
}

/**
 * Job Roles (IN32, `JobRole/*`, feature 5): the institution's own positions, bound on the server (rule F-14; sort keys `name`, `category`, `displayOrder`, `status`).
 * Add and Edit open a dialog (name, category, display order, active); a role held by current staff cannot be deleted, only deactivated (the page disables Delete
 * from the count the API sends, and the API refuses it again). Manage access shows the actions; View access only the list.
 */
export default function JobRoleListPage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.jobRoles)
  const remove = useDeleteJobRole()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [modal, setModal] = useState<ModalTarget | null>(null)
  const [toDelete, setToDelete] = useState<JobRoleRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useJobRoleList(toJobRoleQuery(state, status))
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<JobRoleRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'displayOrder', header: 'Display Order', accessorKey: 'displayOrder', meta: { align: 'right' } },
    { id: 'currentStaff', header: 'Current Staff', accessorKey: 'currentStaffCount', enableSorting: false, meta: { align: 'right' } },
    {
      id: 'systemCode',
      header: 'Seeded',
      enableSorting: false,
      accessorFn: (row) => (row.systemCode ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.systemCode ? <Badge tone="info">Seeded</Badge> : '-'),
    },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    ...(access.canWrite
      ? [actionsColumn<JobRoleRow>((row) => [
          { key: 'edit', id: 'menuItemEditJobRole', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setModal({ editId: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteJobRole', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: row.currentStaffCount > 0, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddJobRole" startIcon={<Icon as={Plus} />} onClick={() => { setModal({}) }}>Add Job Role</Button>
          </Show>
        }
      />
      <FilterBar>
        <Select id="filterJobRoleStatus" label="Status" placeholder="All" clearable searchable={false} options={JOB_ROLE_STATUS_OPTIONS} value={status} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblJobRoles"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="job-roles"
        emptyTitle="No Job Roles Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first job role.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <JobRoleModal open={modal !== null} editId={modal?.editId} pageTitle={PAGE_TITLE} onClose={() => { setModal(null) }} />
      <ConfirmDialog
        id="dlgDeleteJobRole"
        open={toDelete !== null}
        title="Delete Job Role"
        message="Are you sure to delete this job role? This cannot be undone."
        recordName={toDelete?.name}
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
