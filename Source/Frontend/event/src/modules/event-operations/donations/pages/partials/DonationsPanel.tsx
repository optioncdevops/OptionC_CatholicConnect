import { useMemo, useState } from 'react'
import { Eye, HandCoins, HeartHandshake, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, Show, StatCard } from '@app/components/layout'
import { Alert, Button, ButtonNavbar, ConfirmDialog, Icon, SecondaryCard, type ButtonNavbarItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { DonationLockNotice } from '../../components/DonationLockNotice'
import { useDeleteDonation, useDonationList } from '../../hooks/useDonations'
import type { Donation } from '../../types/Donation.types'
import { amountText, remainingToRaise, toDonationQuery } from '../../utils/donationUtils'
import { DonationModal } from './DonationModal'
import { PledgesTable } from './PledgesTable'
import { useEventCurrency } from '@modules/event-context'
import { FormPanelSection } from '@app/components/form'

/** The tabs of the section: the donations received and the pledges visitors made on the public event page. */
type DonationTab = 'donations' | 'pledges'

const TABS: ButtonNavbarItem<DonationTab>[] = [
  { key: 'donations', id: 'tabDonationsReceived', label: 'Donations', icon: <Icon as={HandCoins} /> },
  { key: 'pledges', id: 'tabDonationPledges', label: 'Pledges', icon: <Icon as={HeartHandshake} /> },
]

/** What the donation dialog shows: nothing, a new donation, or the donation of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; donation: Donation }

export interface DonationsPanelProps {
  /** The event whose donations are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Donations section of the Money page: the donations of one event with the totals, paged, searched (start of the donor name) and sorted on the
 * server, and the Pledges tab. Add, Edit and Delete show only with Write, for an event that is not Completed and whose Donation module is on; otherwise the row opens the
 * read-only dialog (View).
 */
export function DonationsPanel({ eventId, pageTitle }: DonationsPanelProps) {
  //#region Hooks
  const currency = useEventCurrency(eventId)
  const access = useFeatureAccess('/donations')
  const remove = useDeleteDonation()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [toDelete, setToDelete] = useState<Donation | null>(null)
  const [tab, setTab] = useState<DonationTab>('donations')
  const { data, isLoading, isFetching, error } = useDonationList(toDonationQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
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
    <FormPanelSection id="sectionDonations" title="Donations">
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <DonationLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
      </Show>
      <ButtonNavbar id="navDonations" ariaLabel="Choose Donation List" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'donations'}>
        <Show when={data}>
          <Grid cols={4} gap={3}>
            <StatCard label="Total Donations" value={amountText(data?.totalAmount ?? 0, currency)} />
            <StatCard label="Cash Sponsorships" value={amountText(data?.sponsorshipAmount ?? 0, currency)} />
            <StatCard label="Funds Raised" value={amountText(data?.fundsRaised ?? 0, currency)} />
            <Show when={data?.targetAmount !== null && data?.targetAmount !== undefined}>
              <StatCard label="Still To Raise" value={amountText(remainingToRaise(data?.targetAmount ?? 0, data?.fundsRaised ?? 0), currency)} />
            </Show>
          </Grid>
        </Show>
        <SecondaryCard
          actions={
            <Show when={canChange}>
              <Button id="btnAddDonation" startIcon={<Icon as={Plus} />} onClick={() => { setEditing({ kind: 'add' }) }}>Add Donation</Button>
            </Show>
          }
          flush
        >
          <DataTable
            id="tblDonations"
            embedded
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            exportFileName="donations"
            emptyTitle="No Donations Found"
            emptyDescription={state.search !== '' ? 'Try a different search.' : (canChange ? 'Add the first donation to get started.' : 'No donations have been recorded for this event.')}
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          />
        </SecondaryCard>
      </Show>
      <Show when={tab === 'pledges'}>
        <PledgesTable key={eventId} eventId={eventId} pageTitle={pageTitle} canWrite={access.canWrite} />
      </Show>
      <Show when={editing.kind !== 'none'}>
        <DonationModal
          key={editing.kind === 'row' ? editing.donation.id : 0}
          eventId={eventId}
          donationId={editing.kind === 'row' ? editing.donation.id : null}
          canChange={canChange}
          pageTitle={pageTitle}
          onClose={() => { setEditing({ kind: 'none' }) }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteDonation"
        open={toDelete !== null}
        title="Delete Donation"
        message="Are you sure to delete this Donation? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </FormPanelSection>
  )
  //#endregion
}
