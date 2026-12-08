import { useCallback, useMemo, useState } from 'react'
import { Pencil, Plus, Power, PowerOff, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, Skeleton, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useAssociationProcesses, useChangeAssociationProcess, useSaveAssociationProcess } from '../../hooks/useMinistries'
import type { AssociationProcess, AssociationProcessFormValues } from '../../types/Ministry.types'
import { statusLabel } from '../../utils/ministryUtils'
import { AssociationProcessDialog } from './AssociationProcessDialog'

export interface AssociationProcessTabProps {
  associationId: number
  pageTitle: string
  canWrite: boolean
}

/**
 * The Process tab of an association (legacy "Association Process Tracking"): the processes of the association, at most one of them Active. Unlike the members, every change here is
 * sent at once (add, edit, switch on or off, delete) and answers with its own message; the association form's Save is not involved.
 */
export function AssociationProcessTab({ associationId, pageTitle, canWrite }: AssociationProcessTabProps) {
  //#region Hooks
  const processes = useAssociationProcesses(associationId)
  const save = useSaveAssociationProcess(associationId)
  const { mutate: changeProcess, isPending: isChanging } = useChangeAssociationProcess(associationId)
  //#endregion

  //#region States
  const [editing, setEditing] = useState<number | 'new' | null>(null)
  const [toDelete, setToDelete] = useState<AssociationProcess | null>(null)
  //#endregion

  //#region Handlers
  const handleSave = (values: AssociationProcessFormValues) => {
    save.mutate(
      { id: editing !== null && editing !== 'new' ? editing : undefined, input: values },
      {
        onSuccess: (result) => { notify.result(pageTitle, result); setEditing(null) },
        onError: (e) => { notify.failure(pageTitle, e) },
      },
    )
  }

  const handleSwitch = useCallback((process: AssociationProcess) => {
    changeProcess(
      { id: process.id, action: process.isActive ? 'deactivate' : 'activate' },
      { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } },
    )
  }, [changeProcess, pageTitle])

  const handleConfirmDelete = () => {
    if (!toDelete) return
    changeProcess(
      { id: toDelete.id, action: 'remove' },
      {
        onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
        onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
      },
    )
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AssociationProcess>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'description', header: 'Description', accessorKey: 'description' },
    {
      id: 'isActive',
      header: 'Status',
      accessorFn: (process) => statusLabel(process.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{statusLabel(row.original.isActive)}</Badge>,
    },
    { id: 'createdAt', header: 'Created On', accessorFn: (process) => formatDate(process.createdAt) },
    ...(canWrite
      ? [actionsColumn<AssociationProcess>((process) => [
          { key: 'edit', id: 'menuItemEditProcess', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(process.id) } },
          process.isActive
            ? { key: 'switch', id: 'menuItemDeactivateProcess', label: 'Deactivate', icon: <Icon as={PowerOff} />, onSelect: () => { handleSwitch(process) } }
            : { key: 'switch', id: 'menuItemActivateProcess', label: 'Activate', icon: <Icon as={Power} />, onSelect: () => { handleSwitch(process) } },
          { key: 'delete', id: 'menuItemDeleteProcess', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: process.isActive, onSelect: () => { setToDelete(process) } },
        ])]
      : []),
  ], [canWrite, handleSwitch])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={processes.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(processes.error)}</Alert>
      </Show>
      <Show when={processes.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <SecondaryCard title="Association Process" actions={canWrite ? <Button size="sm" id="btnAddAssociationProcess" startIcon={<Icon as={Plus} />} onClick={() => { setEditing('new') }}>Add Association Process</Button> : undefined}>
        <DataTable level="tertiary" id="tblAssociationProcesses" columns={columns} data={processes.data ?? []} getRowId={(process) => String(process.id)} loading={processes.isFetching} searchable={false} columnMenu={false} emptyTitle="No Processes Added" />
      </SecondaryCard>
      <Show when={editing !== null}>
        <AssociationProcessDialog
          pageTitle={pageTitle}
          process={editing === 'new' ? undefined : processes.data?.find((candidate) => candidate.id === editing)}
          saving={save.isPending}
          onSave={handleSave}
          onClose={() => { setEditing(null) }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteProcess"
        open={toDelete !== null}
        title="Delete Process"
        message="Are you sure to delete this Process? This cannot be undone."
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={isChanging}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
