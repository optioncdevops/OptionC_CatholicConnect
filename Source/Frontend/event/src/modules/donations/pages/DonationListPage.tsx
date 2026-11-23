import { useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, PageHeader, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { DonationLockNotice } from '../components/DonationLockNotice'
import { useDeleteDonation, useDonationList } from '../hooks/useDonations'
import type { Donation } from '../types/Donation.types'
import { amountText, eventIdFromQuery, remainingToRaise, toDonationQuery } from '../utils/donationUtils'
import { DonationEventPicker } from './partials/DonationEventPicker'
import { DonationModal } from './partials/DonationModal'
import { PledgesTable } from './partials/PledgesTable'

const PAGE_TITLE = 'Donations'

/** The tabs of the page: the donations received and the pledges visitors made on the public event page. */
type DonationTab = 'donations' | 'pledges'

const TABS: { key: DonationTab; id: string; label: string }[] = [
  { key: 'donations', id: 'tabDonationsReceived', label: 'Donations' },
  { key: 'pledges', id: 'tabDonationPledges', label: 'Pledges' },
]

/** What the donation dialog shows: nothing, a new donation, or the donation of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; donation: Donation }

/**
 * Donations: the donations of one event of the signed-in user's parish with the total. The event comes from the address (`/donations?eventId=12`);
 * without it the page shows the event picker (searched on the server). The list is paged, searched (start of the donor name) and sorted on the
 * server. Add, Edit and Delete show only with Write, for an event that is not Completed and whose Donation module is on; otherwise the row opens
 * the read-only dialog (View).
 */
export default function DonationListPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/donations')
  const remove = useDeleteDonation()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [toDelete, setToDelete] = useState<Donation | null>(null)
  const [tab, setTab] = useState<DonationTab>('donations')
  const { data, isLoading, isFetching, error } = useDonationList(toDonationQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  const currency = data?.currencyCode ?? ''
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setParams({ eventId: String(id) })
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
  const columns = useMemo<ColumnDef<Donation>[]>(() => [
    { id: 'name', header: 'Donor Name', accessorKey: 'name' },
    { id: 'date', header: 'Donation Date', accessorFn: (row) => formatDate(row.donationDate) },
    { id: 'paymentTypeName', header: 'Payment Type', accessorKey: 'paymentTypeName', enableSorting: false },
    { id: 'amount', header: 'Amount', accessorFn: (row) => amountText(row.amount, currency), meta: { align: 'right' } },
    actionsColumn<Donation>((row) => (canChange
      ? [
          { key: 'edit', id: 'menuItemEditDonation', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing({ kind: 'row', donation: row }) } },
          { key: 'delete', id: 'menuItemDeleteDonation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [{ key: 'view', id: 'menuItemViewDonation', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setEditing({ kind: 'row', donation: row }) } }])),
  ], [canChange, currency])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuDonationMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddDonation" startIcon={<Icon as={Plus} />} onClick={() => { setEditing({ kind: 'add' }) }}>Add Donation</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <DonationEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtDonationEventName" eventId={eventId} name={data?.eventName} />
          <DonationLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
        </Show>
        <Tabs id="tabsDonations" items={TABS} value={tab} onChange={setTab} />
        <Show when={tab === 'donations'}>
          <Show when={data}>
            <Grid cols={4}>
              <StatCard label="Total Donations" value={amountText(data?.totalAmount ?? 0, currency)} />
              <StatCard label="Cash Sponsorships" value={amountText(data?.sponsorshipAmount ?? 0, currency)} />
              <StatCard label="Funds Raised" value={amountText(data?.fundsRaised ?? 0, currency)} />
              <Show when={data?.targetAmount !== null && data?.targetAmount !== undefined}>
                <StatCard label="Still To Raise" value={amountText(remainingToRaise(data?.targetAmount ?? 0, data?.fundsRaised ?? 0), currency)} />
              </Show>
            </Grid>
          </Show>
          <DataTable
            id="tblDonations"
            actionsPlacement="end"
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            searchPlaceholder="Search By Donor Name"
            exportFileName="donations"
            emptyTitle="No Donations Found"
            emptyDescription={state.search !== '' ? 'Try a different search.' : (canChange ? 'Add the first donation to get started.' : 'No donations have been recorded for this event.')}
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          />
        </Show>
        <Show when={tab === 'pledges' && eventId !== undefined}>
          <PledgesTable key={eventId ?? 0} eventId={eventId ?? 0} pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
        </Show>
      </Show>
      <Show when={editing.kind !== 'none' && eventId !== undefined}>
        <DonationModal
          key={editing.kind === 'row' ? editing.donation.id : 0}
          eventId={eventId ?? 0}
          donationId={editing.kind === 'row' ? editing.donation.id : null}
          canChange={canChange}
          pageTitle={PAGE_TITLE}
          onClose={() => { setEditing({ kind: 'none' }) }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteDonation"
        open={toDelete !== null}
        title="Delete Donation"
        message={toDelete ? `The Donation Of ${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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
