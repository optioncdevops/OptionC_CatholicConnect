import { useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { DiscountLockNotice } from '../components/DiscountLockNotice'
import { useDeleteDiscount, useDiscountList, useDiscountTickets } from '../hooks/useDiscounts'
import type { Discount, DiscountFormState } from '../types/Discount.types'
import { eventIdFromQuery, offerLabel, ticketNumberText, toDiscountQuery, validityText, valueText } from '../utils/discountUtils'
import { DiscountEventPicker } from './partials/DiscountEventPicker'
import { PricePreviewCard } from './partials/PricePreviewCard'

const PAGE_TITLE = 'Discounts'

/**
 * Discounts: the discount codes of one event of the signed-in user's parish. The event comes from the address (`/discounts?eventId=12`); without it
 * the page shows the event picker (searched on the server). The list is paged, searched (start of the code) and sorted by code on the server. Add,
 * Edit and Delete show only with Write, for an event that is not Completed and whose Discounts module is on; otherwise the row opens the read-only
 * form (View). The Price Preview card under the list asks the API what an order costs with the discounts of today.
 */
export default function DiscountListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/discounts')
  const remove = useDeleteDiscount()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Discount | null>(null)
  const { data, isLoading, isFetching, error } = useDiscountList(toDiscountQuery(eventId, state))
  const tickets = useDiscountTickets(eventId ?? 0)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  // A discount belongs to a paid ticket: while the event has none, Add Discount has nothing to offer.
  const hasPaidTicket = (tickets.data ?? []).some((ticket) => ticket.isPaid)
  const noPaidTicket = tickets.data !== undefined && !hasPaidTicket
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setParams({ eventId: String(id) })
  }

  const addDiscount = () => {
    const formState: DiscountFormState = { eventId: eventId ?? 0 }
    void navigate('/add-discount', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Discount>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'offerType', header: 'Offer Type', accessorFn: (row) => offerLabel(row), enableSorting: false },
    { id: 'ticketName', header: 'Ticket', accessorKey: 'ticketName', enableSorting: false },
    { id: 'value', header: 'Discount Value', accessorFn: (row) => valueText(row), enableSorting: false },
    { id: 'ticketNumbers', header: 'Ticket Numbers', accessorFn: (row) => ticketNumberText(row), enableSorting: false },
    { id: 'validity', header: 'Valid', accessorFn: (row) => validityText(row), enableSorting: false },
    actionsColumn<Discount>((row) => {
      const formState: DiscountFormState = { eventId: eventId ?? 0, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditDiscount', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-discount', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteDiscount', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : [{ key: 'view', id: 'menuItemViewDiscount', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-discount', { state: formState }) } }]
    }),
  ], [eventId, canChange, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuDiscountMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddDiscount" startIcon={<Icon as={Plus} />} disabled={noPaidTicket} onClick={addDiscount}>Add Discount</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <DiscountEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtDiscountEventName" eventId={eventId} name={data?.eventName} />
          <Show when={noPaidTicket}>
            <Text id="txtDiscountNoPaidTicket" tone="muted" size="sm">Discounts apply to paid tickets only. Add a paid ticket to this event to create a discount.</Text>
          </Show>
          <DiscountLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
        </Show>
        <DataTable
          id="tblDiscounts"
          actionsPlacement="end"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Code"
          exportFileName="discounts"
          emptyTitle="No Discounts Found"
          emptyDescription={canChange ? 'Try a different search, or add the first discount.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <Show when={eventId !== undefined && data}>
          <PricePreviewCard eventId={eventId ?? 0} pageTitle={PAGE_TITLE} />
        </Show>
      </Show>
      <ConfirmDialog
        id="dlgDeleteDiscount"
        open={toDelete !== null}
        title="Delete Discount"
        message={toDelete ? `The Discount ${toDelete.code} Will Be Deleted. This Cannot Be Undone.` : ''}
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
