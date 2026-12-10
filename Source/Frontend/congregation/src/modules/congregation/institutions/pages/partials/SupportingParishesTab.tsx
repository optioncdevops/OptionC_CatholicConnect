import { useMemo, useState } from 'react'
import { CalendarCheck, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteSupportingParish, useSupportingParishes } from '../../hooks/useInstitutions'
import type { InstitutionParishLink } from '../../types/Institution.types'
import { AddSupportingParishModal } from './AddSupportingParishModal'
import { EndSupportingParishModal } from './EndSupportingParishModal'

export interface SupportingParishesTabProps {
  institutionId: number
  /** The institution's diocese (of the owning presence): the parishes the Add dialog offers. */
  dioceseId: number | undefined
  pageTitle: string
  canWrite: boolean
}

/**
 * The Supporting Parishes tab (decision IN12): the parishes that support the institution (a regional school shared by several parishes), current ones first; Add, End (the link stays
 * as past) and Delete (a link entered by mistake) with Read/Write on the menu.
 */
export function SupportingParishesTab({ institutionId, dioceseId, pageTitle, canWrite }: SupportingParishesTabProps) {
  //#region Hooks
  const { data, isLoading, isFetching, error } = useSupportingParishes(institutionId)
  const remove = useDeleteSupportingParish()
  //#endregion

  //#region States
  const [adding, setAdding] = useState(false)
  const [toEnd, setToEnd] = useState<InstitutionParishLink | null>(null)
  const [toDelete, setToDelete] = useState<InstitutionParishLink | null>(null)
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionParishLink>[]>(() => [
    actionsColumn<InstitutionParishLink>((row) => (canWrite
      ? [
          ...(row.isCurrent ? [{ key: 'end', id: 'menuItemEndSupportingParish', label: 'End Support', icon: <Icon as={CalendarCheck} />, onSelect: () => { setToEnd(row) } }] : []),
          { key: 'delete', id: 'menuItemDeleteSupportingParish', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
    { id: 'parish', header: 'Parish', accessorKey: 'parishName' },
    { id: 'startedOn', header: 'Started On', accessorFn: (row) => formatDate(row.startedOn) },
    { id: 'endedOn', header: 'Ended On', accessorFn: (row) => formatDate(row.endedOn) },
    { id: 'notes', header: 'Notes', accessorFn: (row) => row.notes ?? '-' },
    {
      id: 'current',
      header: 'Status',
      accessorFn: (row) => (row.isCurrent ? 'Current' : 'Ended'),
      cell: ({ row }) => <Badge tone={row.original.isCurrent ? 'success' : 'neutral'} dot>{row.original.isCurrent ? 'Current' : 'Ended'}</Badge>,
    },
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={canWrite}>
        <FilterBar>
          <FilterAction>
            <Button id="btnAddSupportingParish" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Supporting Parish</Button>
          </FilterAction>
        </FilterBar>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSupportingParishes"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchable={false}
        emptyTitle="No Supporting Parishes"
        emptyDescription={canWrite ? 'Add the parishes that support this institution, if any.' : 'No parish supports this institution.'}
      />
      <Show when={adding}>
        <AddSupportingParishModal institutionId={institutionId} dioceseId={dioceseId} pageTitle={pageTitle} onClose={() => { setAdding(false) }} />
      </Show>
      {toEnd ? <EndSupportingParishModal link={toEnd} pageTitle={pageTitle} onClose={() => { setToEnd(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteSupportingParish"
        open={toDelete !== null}
        title="Delete Supporting Parish"
        message={`Delete ${toDelete?.parishName ?? 'This Parish'} From The Supporting Parishes? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
