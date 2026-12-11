import { useMemo, useState } from 'react'
import { Eye, Pencil, Play, Plus, PowerOff, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn, type RowActionItem } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useDeleteJobAlert, useJobAlerts, useSetJobAlertPaused } from '../hooks/useJobAlerts'
import type { JobAlertRow } from '../types/JobAlert.types'
import {
  JOB_ALERT_PATHS, isJobAlertLimitReached, jobAlertFiltersText, jobAlertFrequencyName, jobAlertRowId, jobAlertRunText, jobAlertStatus,
  toJobAlertState,
} from '../utils/jobAlertUtils'
import { JOB_ALERT_HINTS } from '../validators/JobAlert.validator'

const PAGE_TITLE = 'Job Alerts'

/**
 * Job Alerts (`/job-alerts`, Job Seekers only; PHASE.md JP6 A1): the seeker's saved searches (at most 10, a bounded list, so the table holds it whole) with
 * Add Alert (`/add-job-alert`; disabled at 10, with the reason), and per row View Jobs (Alert Jobs, the id in `location.state`), Edit (`/edit-job-alert`, the id in `location.state`), Pause / Resume and Delete after a
 * confirmation. An alert paused by the system after five failed runs shows "Paused: Could Not Be Run"; Resume clears it.
 */
export default function JobAlertListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error, refetch } = useJobAlerts()
  const setPaused = useSetJobAlertPaused()
  const remove = useDeleteJobAlert()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<JobAlertRow | null>(null)
  const rows = data ?? []
  const full = isJobAlertLimitReached(data)
  //#endregion

  //#region Handlers
  const openJobs = (row: JobAlertRow) => { void navigate(JOB_ALERT_PATHS.jobs, { state: toJobAlertState(row.id) }) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<JobAlertRow>[]>(() => {
    const togglePaused = (row: JobAlertRow) => {
      setPaused.mutate({ id: row.id, isPaused: !(row.isPaused || row.pausedBySystem) }, {
        onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
        onError: (e) => { notify.failure(PAGE_TITLE, e) },
      })
    }
    const rowActions = (row: JobAlertRow): RowActionItem[] => {
      const paused = row.isPaused || row.pausedBySystem
      return [
        { key: 'jobs', id: 'menuItemViewAlertJobs', label: 'View Jobs', icon: <Icon as={Eye} />, onSelect: () => { void navigate(JOB_ALERT_PATHS.jobs, { state: toJobAlertState(row.id) }) } },
        { key: 'edit', id: 'menuItemEditJobAlert', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(JOB_ALERT_PATHS.edit, { state: toJobAlertState(row.id) }) } },
        paused
          ? { key: 'resume', id: 'menuItemResumeJobAlert', label: 'Resume', icon: <Icon as={Play} />, disabled: setPaused.isPending, onSelect: () => { togglePaused(row) } }
          : { key: 'pause', id: 'menuItemPauseJobAlert', label: 'Pause', icon: <Icon as={PowerOff} />, disabled: setPaused.isPending, onSelect: () => { togglePaused(row) } },
        { key: 'delete', id: 'menuItemDeleteJobAlert', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
      ]
    }
    return [
      { id: 'name', header: 'Name', accessorKey: 'name', enableSorting: false, cell: ({ row }) => <Text weight="medium" breakWords>{row.original.name}</Text> },
      { id: 'filters', header: 'Filters', accessorFn: (row) => jobAlertFiltersText(row.summary), enableSorting: false, cell: ({ row }) => <Text tone="muted" breakWords>{jobAlertFiltersText(row.original.summary)}</Text> },
      { id: 'frequency', header: 'Frequency', accessorFn: (row) => jobAlertFrequencyName(row.frequency), enableSorting: false },
      { id: 'lastRunAt', header: 'Last Run', accessorFn: (row) => jobAlertRunText(row.lastRunAt), enableSorting: false },
      { id: 'nextRunAt', header: 'Next Run', accessorFn: (row) => ((row.isPaused || row.pausedBySystem) ? '' : jobAlertRunText(row.nextRunAt)), enableSorting: false },
      {
        id: 'unreadCount',
        header: 'New Jobs',
        accessorKey: 'unreadCount',
        enableSorting: false,
        cell: ({ row }) => (row.original.unreadCount > 0 ? <Badge tone="primary">{row.original.unreadCount}</Badge> : null),
      },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => jobAlertStatus(row).label,
        enableSorting: false,
        cell: ({ row }) => {
          const status = jobAlertStatus(row.original)
          return <Badge tone={status.tone} dot>{status.label}</Badge>
        },
      },
      actionsColumn<JobAlertRow>(rowActions, (row) => row.name),
    ]
  }, [setPaused, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnAddJobAlert" startIcon={<Icon as={Plus} />} disabled={full || isLoading} onClick={() => { void navigate(JOB_ALERT_PATHS.add) }}>Add Alert</Button>}
      />
      <PagePanel>
        <Alert tone="info">{full ? JOB_ALERT_HINTS.full : JOB_ALERT_HINTS.list}</Alert>
        <DataTable
          level="secondary"
          id="tblJobAlerts"
          columns={columns}
          data={rows}
          getRowId={jobAlertRowId}
          onRowClick={openJobs}
          loading={isLoading || isFetching}
          error={error ? errorMessage(error) : null}
          onRetry={() => { void refetch() }}
          searchable={false}
          hidePrint
          columnMenu={false}
          emptyTitle="No Job Alerts Yet"
          emptyDescription="Add an alert, or use Save As Alert on Find Jobs, to hear about new jobs that match your search."
        />
      </PagePanel>
      <ConfirmDialog
        id="dlgDeleteJobAlert"
        open={toDelete !== null}
        title="Delete Job Alert"
        message="Are you sure to delete this job alert? The jobs it has found are deleted too. This cannot be undone."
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
