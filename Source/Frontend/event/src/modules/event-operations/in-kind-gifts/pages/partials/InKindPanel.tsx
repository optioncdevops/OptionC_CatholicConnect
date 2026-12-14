import { useMemo, useState } from 'react'
import { Eye, Gift, Pencil, Plus, Power, PowerOff, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, Show, StatCard } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard, type MenuItemDef } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { InKindLockNotice } from '../../components/InKindLockNotice'
import { useDeleteInKindItem, useInKindItemList, useSetInKindItemActive } from '../../hooks/useInKindGifts'
import type { InKindItem } from '../../types/InKindGift.types'
import { itemStatusLabel, itemStatusTone, quantityText, requiredQuantityText } from '../../utils/inKindGiftUtils'
import { InKindGiftsModal } from './InKindGiftsModal'
import { InKindItemModal } from './InKindItemModal'
import { FormPanelSection } from '@app/components/form'

/** What the item dialog shows: nothing, a new item, or the item of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; item: InKindItem }

export interface InKindPanelProps {
  /** The event whose in-kind items are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The In-Kind Gifts section of the Money page: the in-kind items of one event (the whole bounded list) with their required and received quantities.
 * Add, Edit, Activate, Deactivate and Delete show only with Write, for an event that is not Completed and whose In-Kind Gifts module is on; View Gifts opens the donor
 * gifts of the item for everyone with Read.
 */
export function InKindPanel({ eventId, pageTitle }: InKindPanelProps) {
  //#region Hooks
  const access = useFeatureAccess('/in-kind-gifts')
  const remove = useDeleteInKindItem()
  const toggle = useSetInKindItemActive()
  //#endregion

  //#region States
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [viewing, setViewing] = useState<InKindItem | null>(null)
  const [toDelete, setToDelete] = useState<InKindItem | null>(null)
  const [toToggle, setToToggle] = useState<InKindItem | null>(null)
  const { data, isLoading, isFetching, error } = useInKindItemList(eventId)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }

  const confirmToggle = () => {
    if (!toToggle) return
    toggle.mutate({ eventId, id: toToggle.id, isActive: !toToggle.isActive }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToToggle(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToToggle(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InKindItem>[]>(() => [
    { id: 'name', header: 'Item', accessorKey: 'name' },
    { id: 'requiredQuantity', header: 'Required Quantity', accessorFn: (row) => requiredQuantityText(row), meta: { align: 'right' } },
    { id: 'receivedQuantity', header: 'Received Quantity', accessorFn: (row) => quantityText(row.receivedQuantity), meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => itemStatusLabel(row),
      cell: ({ row }) => <Badge tone={itemStatusTone(row.original)} dot>{itemStatusLabel(row.original)}</Badge>,
    },
    actionsColumn<InKindItem>((row) => {
      const items: MenuItemDef[] = [
        canChange
          ? { key: 'edit', id: 'menuItemEditInKindItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing({ kind: 'row', item: row }) } }
          : { key: 'view', id: 'menuItemViewInKindItem', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setEditing({ kind: 'row', item: row }) } },
        // Edit, Delete, then the other actions (owner order 2026-12-07).
        ...(canChange ? [{ key: 'delete', id: 'menuItemDeleteInKindItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
        { key: 'gifts', id: 'menuItemViewInKindGifts', label: 'View Gifts', icon: <Icon as={Gift} />, onSelect: () => { setViewing(row) } },
      ]
      if (canChange) {
        items.push({
          key: 'toggle',
          id: 'menuItemToggleInKindItem',
          label: row.isActive ? 'Deactivate' : 'Activate',
          icon: <Icon as={row.isActive ? PowerOff : Power} />,
          onSelect: () => { setToToggle(row) },
        })
      }
      return items
    }),
  ], [canChange])
  //#endregion

  //#region Render
  return (
    <FormPanelSection id="sectionInKindGifts" title="In-Kind Gifts">
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <InKindLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
        <Grid cols={4} gap={3}>
          <StatCard label="Items" value={quantityText(data?.itemCount ?? 0)} />
          <StatCard label="Total Received" value={quantityText(data?.totalReceived ?? 0)} />
        </Grid>
      </Show>
      <SecondaryCard
        actions={
          <Show when={canChange}>
            <Button id="btnAddInKindItem" startIcon={<Icon as={Plus} />} onClick={() => { setEditing({ kind: 'add' }) }}>Add Item</Button>
          </Show>
        }
        flush
      >
        <DataTable
          id="tblInKindItems"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="in-kind-items"
          emptyTitle="No Items Found"
          emptyDescription={(data?.items.length ?? 0) > 0 ? 'Try a different search.' : (canChange ? 'Add the first item to get started.' : 'No items have been added to this event.')}
        />
        <Show when={editing.kind !== 'none'}>
          <InKindItemModal
            key={editing.kind === 'row' ? editing.item.id : 0}
            eventId={eventId}
            item={editing.kind === 'row' ? editing.item : null}
            canChange={canChange}
            pageTitle={pageTitle}
            onClose={() => { setEditing({ kind: 'none' }) }}
          />
        </Show>
        <Show when={viewing !== null}>
          {viewing ? (
            <InKindGiftsModal
              key={viewing.id}
              eventId={eventId}
              item={viewing}
              canChange={canChange}
              pageTitle={pageTitle}
              onClose={() => { setViewing(null) }}
            />
          ) : null}
        </Show>
        <ConfirmDialog
          id="dlgToggleInKindItem"
          open={toToggle !== null}
          title={toToggle?.isActive ? 'Deactivate Item' : 'Activate Item'}
          message={toToggle?.isActive ? 'Are you sure to deactivate this Item? It takes no new gifts.' : 'Are you sure to activate this Item? It takes new gifts again.'}
          recordName={toToggle?.name}
          confirmLabel={toToggle?.isActive ? 'Deactivate' : 'Activate'}
          tone={toToggle?.isActive ? 'warning' : 'success'}
          loading={toggle.isPending}
          onConfirm={confirmToggle}
          onCancel={() => { setToToggle(null) }}
        />
        <ConfirmDialog
          id="dlgDeleteInKindItem"
          open={toDelete !== null}
          title="Delete Item"
          message="Are you sure to delete this Item? This cannot be undone. An item that already has gifts cannot be deleted: deactivate it instead."
          recordName={toDelete?.name}
          confirmLabel="Delete"
          tone="danger"
          loading={remove.isPending}
          onConfirm={confirmDelete}
          onCancel={() => { setToDelete(null) }}
        />
      </SecondaryCard>
    </FormPanelSection>
  )
  //#endregion
}
