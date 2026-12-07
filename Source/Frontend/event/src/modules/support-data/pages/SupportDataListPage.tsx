import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteSupportData, useSupportDataList } from '../hooks/useSupportData'
import type { SupportDataNode, SupportDataRow } from '../types/SupportData.types'
import { toSupportDataQuery } from '../utils/supportDataUtils'
import { SupportDataModal } from './partials/SupportDataModal'

interface SupportDataListPageProps {
  /** The list this page shows: Location, Category, Event Type, Status, Offer Type, Payment Type, Task Category or Ticket Type. */
  node: SupportDataNode
}

/** The form the dialog is open for: an add (no id) or an edit of one row. */
interface ModalTarget {
  editId?: number
}

/**
 * One editable support list of the parish, one component for all eight (parameterised by node). Bound on the server (rule F-14): the only sort key
 * is `name`. A role with the Read Only right sees the list without Add, Edit and Delete; the API enforces the right again, and refuses a duplicate
 * name and a row in use.
 */
export default function SupportDataListPage({ node }: SupportDataListPageProps) {
  //#region Hooks
  const access = useFeatureAccess(node.routePath)
  const remove = useDeleteSupportData()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [modal, setModal] = useState<ModalTarget | null>(null)
  const [toDelete, setToDelete] = useState<SupportDataRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useSupportDataList(toSupportDataQuery(node.id, state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ nodeId: node.id, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(node.title, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(node.title, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SupportDataRow>[]>(() => [
    { id: 'name', header: node.label, accessorKey: 'name' },
    ...(access.canWrite
      ? [actionsColumn<SupportDataRow>((row) => [
          { key: 'edit', id: 'menuItemEditSupportData', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setModal({ editId: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteSupportData', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } },
        ], (row) => row.name)]
      : []),
  ], [node.label, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        title={node.heading ?? node.title}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddSupportData" startIcon={<Icon as={Plus} />} onClick={() => { setModal({}) }}>{`Add ${node.label}`}</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={node.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSupportData"
        exportFileName={node.title}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle={`No ${node.title} Found`}
        emptyDescription={access.canWrite ? 'Try a different search, or add the first one.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <SupportDataModal node={node} open={modal !== null} editId={modal?.editId} pageTitle={node.title} onClose={() => { setModal(null) }} />
      <ConfirmDialog
        id="dlgDeleteSupportData"
        open={toDelete !== null}
        title={`Delete ${node.label}`}
        message={`Are you sure to delete this ${node.label}? This cannot be undone.`}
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
