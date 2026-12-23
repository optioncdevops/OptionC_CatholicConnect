import { useMemo, useState } from 'react'
import { Ban, Copy, Eye, Pencil, Plus, RotateCcw, Send, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate, formatUtcDateTime, isoDatePart } from '@app/utilities/dateFormat'
import { JobPublishModal, type JobPublishTarget } from '../components/JobPublishModal'
import { JobReopenModal } from '../components/JobReopenModal'
import { useCloseJob, useDeleteJob, useDuplicateJob, useJobList } from '../hooks/useJobs'
import type { JobFilters, JobRow } from '../types/Job.types'
import { INITIAL_JOB_FILTERS, JOB_PATHS, jobActions, jobStateName, jobStateTone, jobStepIndex, toJobQuery } from '../utils/jobUtils'
import { JOB_STATE_OPTIONS } from '../validators/Job.validator'

const PAGE_TITLE = 'My Jobs'

/**
 * My Jobs (`/my-jobs`, posters only): the jobs of the poster's unit, paged, searched (title, hiring unit, type, location, state, closing and created date) and sorted (Title, State, Closing Date, Created)
 * on the server, with the State filter. Row actions follow the state: Edit (Draft, Scheduled, Open), Publish (Draft), Close (Scheduled, Open), Reopen
 * (Closed, asks a new closing date), Duplicate (any state, opens the copy), Delete (Draft only, asks first) and View.
 */
export default function JobListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const close = useCloseJob()
  const duplicate = useDuplicateJob()
  const remove = useDeleteJob()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<JobFilters>(INITIAL_JOB_FILTERS)
  const [toPublish, setToPublish] = useState<JobPublishTarget | null>(null)
  const [toReopen, setToReopen] = useState<JobPublishTarget | null>(null)
  const [toClose, setToClose] = useState<JobRow | null>(null)
  const [toDelete, setToDelete] = useState<JobRow | null>(null)
  const { data, isLoading, isFetching, error, refetch } = useJobList(toJobQuery(filters, state))
  //#endregion

  //#region Handlers
  const changeState = (value: string | null) => {
    setFilters({ state: value ?? '' })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmClose = () => {
    if (!toClose) return
    close.mutate(toClose.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToClose(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToClose(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<JobRow>[]>(() => {
    const duplicateJob = (row: JobRow) => {
      duplicate.mutate(row.id, {
        onSuccess: (result) => {
          notify.result(PAGE_TITLE, result)
          if (typeof result.data === 'number') void navigate(JOB_PATHS.edit, { state: { id: result.data } })
        },
        onError: (e) => { notify.failure(PAGE_TITLE, e) },
      })
    }
    const rowActions = (row: JobRow): RowActionItem[] => {
      const allowed = jobActions(row.state)
      const target = { id: row.id, title: row.title }
      return [
        { key: 'view', id: 'menuItemViewJob', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(JOB_PATHS.details, { state: { id: row.id } }) } },
        ...(allowed.edit ? [{ key: 'edit', id: 'menuItemEditJob', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(JOB_PATHS.edit, { state: { id: row.id } }) } }] : []),
        ...(allowed.publish ? [{ key: 'publish', id: 'menuItemPublishJob', label: 'Publish', icon: <Icon as={Send} />, onSelect: () => { setToPublish(target) } }] : []),
        ...(allowed.close ? [{ key: 'close', id: 'menuItemCloseJob', label: 'Close', icon: <Icon as={Ban} />, onSelect: () => { setToClose(row) } }] : []),
        ...(allowed.reopen ? [{ key: 'reopen', id: 'menuItemReopenJob', label: 'Reopen', icon: <Icon as={RotateCcw} />, onSelect: () => { setToReopen(target) } }] : []),
        { key: 'duplicate', id: 'menuItemDuplicateJob', label: 'Duplicate', icon: <Icon as={Copy} />, disabled: duplicate.isPending, onSelect: () => { duplicateJob(row) } },
        ...(allowed.remove ? [{ key: 'delete', id: 'menuItemDeleteJob', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
      ]
    }
    return [
      { id: 'title', header: 'Title', accessorKey: 'title' },
      { id: 'hiringName', header: 'Hiring For', accessorKey: 'hiringName', enableSorting: false },
      { id: 'employmentType', header: 'Employment Type', accessorKey: 'employmentTypeName', enableSorting: false },
      { id: 'location', header: 'Location', accessorKey: 'location', enableSorting: false },
      {
        id: 'state',
        header: 'State',
        accessorFn: (row) => jobStateName(row.state),
        cell: ({ row }) => <Badge tone={jobStateTone(row.original.state)} dot>{jobStateName(row.original.state)}</Badge>,
      },
      { id: 'closingDate', header: 'Closing Date', accessorFn: (row) => formatDate(isoDatePart(row.closingDate)) },
      { id: 'createdAt', header: 'Created', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
      actionsColumn<JobRow>(rowActions, (row) => row.title),
    ]
  }, [navigate, duplicate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnAddJob" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(JOB_PATHS.add) }}>Add Job</Button>}
      />
      <DataTable
        id="tblJobs"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate(JOB_PATHS.details, { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        filters={<Select id="filterJobState" label="State" placeholder="All" value={filters.state} onChange={changeState} options={JOB_STATE_OPTIONS} />}
        exportFileName="my-jobs"
        emptyTitle="No Jobs Found"
        emptyDescription="Try a different search or state, or add the first job."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <JobPublishModal
        job={toPublish}
        pageTitle={PAGE_TITLE}
        onClose={() => { setToPublish(null) }}
        onAudience={toPublish ? () => { setToPublish(null); void navigate(JOB_PATHS.edit, { state: { id: toPublish.id, step: jobStepIndex('audience') } }) } : undefined}
      />
      <JobReopenModal job={toReopen} pageTitle={PAGE_TITLE} onClose={() => { setToReopen(null) }} />
      <ConfirmDialog
        id="dlgCloseJob"
        open={toClose !== null}
        title="Close Job"
        message="Are you sure to close this job? It will no longer take applications. You can reopen it later."
        confirmLabel="Close Job"
        tone="warning"
        loading={close.isPending}
        onConfirm={confirmClose}
        onCancel={() => { setToClose(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteJob"
        open={toDelete !== null}
        title="Delete Job"
        message="Are you sure to delete this job? This cannot be undone."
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
