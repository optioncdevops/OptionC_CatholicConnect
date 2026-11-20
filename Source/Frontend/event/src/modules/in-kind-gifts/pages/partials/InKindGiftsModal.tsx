import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2, X } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteInKindGift, useInKindGiftList } from '../../hooks/useInKindGifts'
import type { InKindGift, InKindItem } from '../../types/InKindGift.types'
import { INKIND_GIFT_PAGE_SIZE, quantityText, toInKindGiftQuery } from '../../utils/inKindGiftUtils'
import { InKindGiftModal } from './InKindGiftModal'

export interface InKindGiftsModalProps {
  eventId: number
  /** The item whose donor gifts are shown. */
  item: InKindItem
  /** False for a Read Only role, a Completed event or a switched-off module: no Add Gift, no Delete, the gift dialog is read only. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  onClose: () => void
}

/** What the gift dialog shows: nothing, a new gift, or the gift of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; gift: InKindGift }

/**
 * The Gifts dialog of an item: the donor gifts recorded against it (paged, sorted by Gift Date, Donor Name or Quantity and searched by the start of
 * the donor name on the server), with the required and received quantities. Add Gift is offered only for an active item; Edit and Delete show with
 * Write. Delete asks first.
 */
export function InKindGiftsModal({ eventId, item, canChange, pageTitle, onClose }: InKindGiftsModalProps) {
  //#region Hooks
  const remove = useDeleteInKindGift()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: INKIND_GIFT_PAGE_SIZE })
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [toDelete, setToDelete] = useState<InKindGift | null>(null)
  const { data, isLoading, isFetching, error } = useInKindGiftList(toInKindGiftQuery(eventId, item.id, state))
  //#endregion

  //#region Functions
  const canAdd = canChange && (data?.isActive ?? item.isActive)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InKindGift>[]>(() => [
    { id: 'name', header: 'Donor Name', accessorKey: 'donorName' },
    { id: 'donorRole', header: 'Role', accessorFn: (row) => row.donorRole ?? '-', enableSorting: false },
    { id: 'quantity', header: 'Quantity', accessorFn: (row) => quantityText(row.quantity), meta: { align: 'right' } },
    { id: 'date', header: 'Gift Date', accessorFn: (row) => formatDate(row.giftDate) },
    actionsColumn<InKindGift>((row) => (canChange
      ? [
          { key: 'edit', id: 'menuItemEditInKindGift', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing({ kind: 'row', gift: row }) } },
          { key: 'delete', id: 'menuItemDeleteInKindGift', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [{ key: 'view', id: 'menuItemViewInKindGift', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setEditing({ kind: 'row', gift: row }) } }])),
  ], [canChange])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgInKindGifts" open onClose={onClose} title={`Gifts For ${item.name}`} size="xl">
      <Stack gap={4}>
        <Show when={error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data && !data.isActive}>
          <Alert tone="warning" title={pageTitle}>This item is inactive: it takes no new gifts.</Alert>
        </Show>
        <Row gap={4}>
          <StatCard label="Required Quantity" value={item.requiredQuantity === 0 ? '-' : quantityText(data?.requiredQuantity ?? item.requiredQuantity)} />
          <StatCard label="Received Quantity" value={quantityText(data?.receivedQuantity ?? item.receivedQuantity)} />
        </Row>
        <Show when={canAdd}>
          <Row gap={2}>
            <Button id="btnAddInKindGift" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setEditing({ kind: 'add' }) }}>Add Gift</Button>
          </Row>
        </Show>
        <DataTable
          level="secondary"
          id="tblInKindGifts"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Donor Name"
          exportFileName="in-kind-gifts"
          emptyTitle="No Gifts Found"
          emptyDescription={state.search !== '' ? 'Try a different search.' : (canAdd ? 'Add the first gift to get started.' : 'No gifts have been recorded for this item.')}
          initialPageSize={INKIND_GIFT_PAGE_SIZE}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <Row gap={2}>
          <Button id="btnCloseInKindGifts" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </Row>
      </Stack>
      <Show when={editing.kind !== 'none'}>
        <InKindGiftModal
          key={editing.kind === 'row' ? editing.gift.id : 0}
          eventId={eventId}
          itemId={item.id}
          gift={editing.kind === 'row' ? editing.gift : null}
          today={data?.today ?? ''}
          canChange={canChange}
          pageTitle={pageTitle}
          onClose={() => { setEditing({ kind: 'none' }) }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteInKindGift"
        open={toDelete !== null}
        title="Delete Gift"
        message={toDelete ? `The Gift Of ${toDelete.donorName} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Modal>
  )
  //#endregion
}
