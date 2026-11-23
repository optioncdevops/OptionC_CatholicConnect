import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useDeleteMassPlace, useMassPlaces } from '../../hooks/useMassSchedule'
import type { MassPlace } from '../../types/MassSchedule.types'
import { MassPlaceDialog } from './MassPlaceDialog'

export interface MassPlacesCardProps {
  canWrite: boolean
  pageTitle: string
}

/** The places of the parish (legacy place list of the schedule page): added, renamed and deleted here; a place a schedule uses cannot be deleted. */
export function MassPlacesCard({ canWrite, pageTitle }: MassPlacesCardProps) {
  //#region Hooks
  const places = useMassPlaces()
  const remove = useDeleteMassPlace()
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<MassPlace>()
  const [toDelete, setToDelete] = useState<MassPlace | null>(null)
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditing(undefined) }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MassPlace>[]>(() => [
    { id: 'name', header: 'Place Name', accessorKey: 'name' },
    { id: 'inUse', header: 'In Use', accessorFn: (row) => (row.inUse ? 'Yes' : 'No') },
    actionsColumn<MassPlace>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditMassPlace', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
          ...(row.inUse
            ? []
            : [{ key: 'delete', id: 'menuItemDeleteMassPlace', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]),
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={places.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(places.error)}</Alert>
      </Show>
      <SecondaryCard
        title="Places"
        actions={canWrite ? <Button size="sm" id="btnAddMassPlace" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(undefined); setDialogOpen(true) }}>Add Place</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblMassPlaces"
          columns={columns}
          data={places.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={places.isLoading || places.isFetching}
          searchPlaceholder="Search by place name"
          emptyTitle="No Places Found"
          emptyDescription={canWrite ? 'Add the places where mass is celebrated.' : 'No places are recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <MassPlaceDialog open={dialogOpen} place={editing} pageTitle={pageTitle} onClose={close} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteMassPlace"
        open={toDelete !== null}
        title="Delete Place"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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