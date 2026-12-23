import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useDeleteRosaryGathering, useRosaryGatherings } from '../../hooks/usePrayerContent'
import type { RosaryGatheringRow } from '../../types/PrayerContent.types'
import { isAccessDenied } from '../../utils/prayerContentUtils'
import { RosaryGatheringModal } from './RosaryGatheringModal'

interface RosaryGatheringsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Rosary Gatherings in one table (title, schedule, tag), searched and paged on the server. */
export function RosaryGatheringsSection({ pageTitle, canWrite }: RosaryGatheringsSectionProps) {
  //#region Hooks
  const remove = useDeleteRosaryGathering()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<RosaryGatheringRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<RosaryGatheringRow | null>(null)
  const { data, isLoading, isFetching, error } = useRosaryGatherings({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: emptyToUndefined(state.search), sortBy: 'title', sortDescending: false })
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
  const columns = useMemo<ColumnDef<RosaryGatheringRow>[]>(() => [
    { id: 'title', header: 'Title', accessorFn: (row) => row.title, enableSorting: false },
    { id: 'whenText', header: 'Schedule', accessorFn: (row) => row.whenText ?? '-', enableSorting: false },
    { id: 'tag', header: 'Tag', accessorFn: (row) => row.tag || '-', enableSorting: false },
    actionsColumn<RosaryGatheringRow>((row) => [
      ...(canWrite
        ? [
          { key: 'edit', id: 'menuItemEditRosaryGathering', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteRosaryGathering', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} actions={canWrite && !isAccessDenied(error) ? <Button id="btnAddRosaryGathering" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Gathering</Button> : undefined} />
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <DataTable
          id="tblRosaryGatherings"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="rosary-gatherings"
          emptyTitle="No Rosary Gatherings"
          emptyDescription="Add the rosary gatherings members see on the Rosary tab."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      {adding ? <RosaryGatheringModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <RosaryGatheringModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteRosaryGathering"
        open={toDelete !== null}
        title="Delete Rosary Gathering"
        message="Are you sure to delete this rosary gathering?"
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
