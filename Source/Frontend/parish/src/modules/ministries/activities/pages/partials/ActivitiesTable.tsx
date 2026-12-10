import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useActivities, useDeleteActivity } from '../../hooks/useActivities'
import type { ActivityKind, ActivityRow } from '../../types/Activity.types'
import { activityStatusText, activityStatusTone, toActivityQuery } from '../../utils/activityUtils'

export interface ActivitiesTableProps {
  kind: ActivityKind
  /** The parent (none for the church). */
  parentId?: number
  /** The role may write on the parent page and the parent is active. */
  canWrite: boolean
  pageTitle: string
}

/**
 * The activities of one parent (legacy "Activities List"): paged, searched (prefix of the title) and sorted on the server (`startsAt`, latest first by default,
 * `title`, `status`), with Add, Edit / View and Delete. Edit and Delete are offered only while the parent is active and the role may write (the API refuses
 * otherwise too).
 */
export function ActivitiesTable({ kind, parentId, canWrite, pageTitle }: ActivitiesTableProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteActivity(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<ActivityRow | null>(null)
  const { data, isLoading, isFetching, error } = useActivities(kind, toActivityQuery(parentId, state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ActivityRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startsAt', header: 'Date And Start Time', accessorFn: (row) => formatDateTime(row.startsAt) },
    { id: 'headedBy', header: 'Headed By', accessorFn: (row) => row.headedBy ?? '-', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => activityStatusText(row.status), cell: ({ row }) => (
      <Badge tone={activityStatusTone(row.original.status)} dot>{activityStatusText(row.original.status)}</Badge>
    ) },
    actionsColumn<ActivityRow>((row) => [
      { key: 'edit', id: canWrite ? 'menuItemEditActivity' : 'menuItemViewActivity', label: canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-activity', { state: { kind, parentId, id: row.id } }) } },
      ...(canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteActivity', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [navigate, canWrite, kind, parentId])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblActivities"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="activities"
        emptyTitle="No Activities Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first activity.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        toolbarActions={
          <Show when={canWrite}>
            <Button id="btnAddActivity" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-activity', { state: { kind, parentId } }) }}>Add Activity</Button>
          </Show>
        }
      />
      <ConfirmDialog
        id="dlgDeleteActivity"
        open={toDelete !== null}
        title="Delete Activity"
        message="Are you sure to delete this Activity? This cannot be undone."
        recordName={toDelete?.title}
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
