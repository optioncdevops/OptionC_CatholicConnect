import { useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Gift, Pencil, Plus, Power, PowerOff, Trash2 } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, PageHeader, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, type MenuItemDef } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { InKindLockNotice } from '../components/InKindLockNotice'
import { useDeleteInKindItem, useInKindItemList, useSetInKindItemActive } from '../hooks/useInKindGifts'
import type { InKindItem } from '../types/InKindGift.types'
import { eventIdFromQuery, itemStatusLabel, quantityText, requiredQuantityText } from '../utils/inKindGiftUtils'
import { InKindEventPicker } from './partials/InKindEventPicker'
import { InKindGiftsModal } from './partials/InKindGiftsModal'
import { InKindItemModal } from './partials/InKindItemModal'

const PAGE_TITLE = 'In-Kind Gifts'

/** What the item dialog shows: nothing, a new item, or the item of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; item: InKindItem }

/**
 * In-Kind Gifts: the in-kind items of one event of the signed-in user's parish (the whole bounded list) with their required and received
 * quantities. The event comes from the address (`/in-kind-gifts?eventId=12`); without it the page shows the event picker (searched on the server).
 * Add, Edit, Activate, Deactivate and Delete show only with Write, for an event that is not Completed and whose In-Kind Gifts module is on;
 * View Gifts opens the donor gifts of the item for everyone with Read.
 */
export default function InKindGiftListPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/in-kind-gifts')
  const remove = useDeleteInKindItem()
  const toggle = useSetInKindItemActive()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [viewing, setViewing] = useState<InKindItem | null>(null)
  const [toDelete, setToDelete] = useState<InKindItem | null>(null)
  const [toToggle, setToToggle] = useState<InKindItem | null>(null)
  const { data, isLoading, isFetching, error } = useInKindItemList(eventId ?? 0)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }

  const confirmToggle = () => {
    if (!toToggle || eventId === undefined) return
    toggle.mutate({ eventId, id: toToggle.id, isActive: !toToggle.isActive }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToToggle(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToToggle(null) },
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
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{itemStatusLabel(row.original)}</Badge>,
    },
    actionsColumn<InKindItem>((row) => {
      const items: MenuItemDef[] = [
        canChange
          ? { key: 'edit', id: 'menuItemEditInKindItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing({ kind: 'row', item: row }) } }
          : { key: 'view', id: 'menuItemViewInKindItem', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setEditing({ kind: 'row', item: row }) } },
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
        items.push({ key: 'delete', id: 'menuItemDeleteInKindItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } })
      }
      return items
    }),
  ], [canChange])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuInKindGiftMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddInKindItem" startIcon={<Icon as={Plus} />} onClick={() => { setEditing({ kind: 'add' }) }}>Add Item</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <InKindEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtInKindEventName" eventId={eventId} name={data?.eventName} />
          <InKindLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
          <Grid cols={4}>
            <StatCard label="Items" value={quantityText(data?.itemCount ?? 0)} />
            <StatCard label="Total Received" value={quantityText(data?.totalReceived ?? 0)} />
          </Grid>
        </Show>
        <DataTable
          id="tblInKindItems"
          actionsPlacement="end"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Item"
          exportFileName="in-kind-items"
          emptyTitle="No Items Found"
          emptyDescription={(data?.items.length ?? 0) > 0 ? 'Try a different search.' : (canChange ? 'Add the first item to get started.' : 'No items have been added to this event.')}
        />
      </Show>
      <Show when={editing.kind !== 'none' && eventId !== undefined}>
        <InKindItemModal
          key={editing.kind === 'row' ? editing.item.id : 0}
          eventId={eventId ?? 0}
          item={editing.kind === 'row' ? editing.item : null}
          canChange={canChange}
          pageTitle={PAGE_TITLE}
          onClose={() => { setEditing({ kind: 'none' }) }}
        />
      </Show>
      <Show when={viewing !== null && eventId !== undefined}>
        {viewing ? (
          <InKindGiftsModal
            key={viewing.id}
            eventId={eventId ?? 0}
            item={viewing}
            canChange={canChange}
            pageTitle={PAGE_TITLE}
            onClose={() => { setViewing(null) }}
          />
        ) : null}
      </Show>
      <ConfirmDialog
        id="dlgToggleInKindItem"
        open={toToggle !== null}
        title={toToggle?.isActive ? 'Deactivate Item' : 'Activate Item'}
        message={toToggle ? (toToggle.isActive ? `The Item ${toToggle.name} Will Take No New Gifts.` : `The Item ${toToggle.name} Will Take New Gifts Again.`) : ''}
        confirmLabel={toToggle?.isActive ? 'Deactivate' : 'Activate'}
        tone={toToggle?.isActive ? 'danger' : 'primary'}
        loading={toggle.isPending}
        onConfirm={confirmToggle}
        onCancel={() => { setToToggle(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteInKindItem"
        open={toDelete !== null}
        title="Delete Item"
        message={toDelete ? `The Item ${toDelete.name} Will Be Deleted. This Cannot Be Undone. An item that already has gifts cannot be deleted: deactivate it instead.` : ''}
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
