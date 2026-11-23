import { useCallback, useMemo, useState } from 'react'
import { CreditCard, Eye, Trash2, WalletCards } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatMoney } from '@app/utilities/money'
import { usePayWishlist, useRemoveFromWishlist, useStartAccountSetup, useWishlist } from '../hooks/useWishlist'
import type { WishlistEntry, WishlistItem, WishlistPaymentOutcome } from '../types/Wishlist.types'
import {
  WISHLIST_PATHS, accountSetupOrganization, emptyEntry, entriesToPay, openPaymentPage, entriesTotal, entryAmount, goalRaisedLabel, organizationLabel, payResultFromError, toPageQuery, toPayInput,
} from '../utils/wishlistUtils'
import { WISHLIST_MESSAGES, isPayRowCountValid, wishlistEntryError } from '../validators/Wishlist.validator'
import { PaymentSummaryModal } from './partials/PaymentSummaryModal'
import { WishlistAmountField, WishlistDonateAsField, WishlistGroupField } from './partials/WishlistRowFields'

const PAGE_TITLE = 'My Wishlist'

/**
 * My Wishlist (`/wishlist`, Donor, menu 311; legacy `addtowishlist`): the events the donor marked Interested (on the event
 * cards or the event details), paged, sorted (`added`, the default newest first, `event`, `organization`) and searched on the server. Each row shows the
 * organisation "Name (Id)", the event, its description with "Goal / Raised", and takes an Amount, Donate As (Individual / Group) and the Group
 * (the donor's joined groups); a row whose organisation cannot take payments is disabled and named in the note above the grid. The amounts are
 * kept by event across the pages; the total of the typed amounts is shown, and Pay (enabled above 0) sends every row with an amount: the server
 * saves and charges each as a one-time donation and the Payment Statement Summary shows the result per row. Set Up Payment Account opens the
 * MattMoney page (full-page redirect, back on `/payment-return`) where the donor adds or changes the saved account Pay charges. View opens the event details (without Add
 * To Wishlist); Remove asks Yes / No first.
 */
export default function WishlistPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(WISHLIST_PATHS.list)
  const remove = useRemoveFromWishlist()
  const pay = usePayWishlist()
  const setup = useStartAccountSetup()
  const user = useSession((state) => state.user)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [entries, setEntries] = useState<Record<number, WishlistEntry>>({})
  const [toRemove, setToRemove] = useState<WishlistItem | null>(null)
  const [outcome, setOutcome] = useState<WishlistPaymentOutcome | null>(null)
  const { data, isLoading, isFetching, error } = useWishlist(toPageQuery(state))
  const groups = useMemo(() => data?.groups ?? [], [data])
  const total = entriesTotal(entries)
  const unavailable = (data?.items ?? []).filter((item) => !item.canPay)
  //#endregion

  //#region Handlers
  const change = useCallback((row: WishlistItem, patch: Partial<WishlistEntry>) => {
    setEntries((current) => ({ ...current, [row.eventId]: { ...(current[row.eventId] ?? emptyEntry(row)), ...patch } }))
  }, [])

  const confirmRemove = () => {
    if (!toRemove) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    const eventId = toRemove.eventId
    remove.mutate(toRemove.wishlistId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToRemove(null)
        setEntries((current) => Object.fromEntries(Object.entries(current).filter(([key]) => key !== String(eventId))))
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToRemove(null) },
    })
  }

  const handlePay = async () => {
    const rows = entriesToPay(entries)
    const problems = rows.map((entry) => wishlistEntryError(entry, entryAmount(entry))).filter((problem): problem is string => problem !== undefined)
    if (!isPayRowCountValid(rows.length)) problems.push(WISHLIST_MESSAGES.payRowsRange)
    if (problems.length > 0) {
      notify.error(PAGE_TITLE, problems)
      return
    }
    try {
      const result = await pay.mutateAsync(toPayInput(rows))
      notify.result(PAGE_TITLE, result)
      setOutcome({ message: result.statusMessage, result: result.data })
      setEntries({})
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
      const summary = payResultFromError(e)
      if (summary) {
        setOutcome({ message: errorMessage(e), result: summary })
        setEntries({})
      }
    }
  }

  /** Set Up Payment Account: the server answers the MattMoney page, opened in this tab; the stub answers no page (the message only). */
  const handleAccountSetup = async () => {
    const organizationId = accountSetupOrganization(data?.items ?? [], user?.organizationId)
    if (organizationId === undefined) return
    try {
      const result = await setup.mutateAsync(organizationId)
      notify.result(PAGE_TITLE, result)
      if (result.data.redirectUrl) openPaymentPage(result.data.redirectUrl)
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<WishlistItem>[]>(() => {
    const action: ColumnDef<WishlistItem> = {
      id: 'action',
      header: 'Action',
      enableSorting: false,
      meta: { system: true },
      cell: ({ row }) => (
        <Row gap={2}>
          <Button id={`btnViewWishlist${row.id}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { void navigate(WISHLIST_PATHS.eventDetails, { state: { eventId: row.original.eventId, fromWishlist: true } }) }}>View</Button>
          <Show when={access.canWrite}>
            <Button id={`btnRemoveWishlist${row.id}`} size="sm" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { setToRemove(row.original) }}>Remove</Button>
          </Show>
        </Row>
      ),
    }
    const entryOf = (row: WishlistItem): WishlistEntry => entries[row.eventId] ?? emptyEntry(row)
    return [
      action,
      { id: 'organization', header: 'Organization Name', accessorFn: (row) => organizationLabel(row) },
      { id: 'event', header: 'Event Name', accessorFn: (row) => row.eventName },
      {
        id: 'description',
        header: 'Description',
        enableSorting: false,
        accessorFn: (row) => `${row.description} ${goalRaisedLabel(row)}`,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text>{row.original.description || '-'}</Text>
            <Text id={`txtGoalRaised${row.id}`} tone="muted" size="xs">{goalRaisedLabel(row.original)}</Text>
          </Stack>
        ),
      },
      {
        id: 'amount',
        header: 'Amount',
        enableSorting: false,
        meta: { system: true },
        cell: ({ row }) => <WishlistAmountField rowId={row.id} entry={entryOf(row.original)} enabled={row.original.canPay && access.canWrite} onChange={(patch) => { change(row.original, patch) }} />,
      },
      {
        id: 'donateAs',
        header: 'Donate As',
        enableSorting: false,
        meta: { system: true },
        cell: ({ row }) => <WishlistDonateAsField rowId={row.id} entry={entryOf(row.original)} enabled={row.original.canPay && access.canWrite && groups.length > 0} onChange={(patch) => { change(row.original, patch) }} />,
      },
      {
        id: 'group',
        header: 'Group',
        enableSorting: false,
        meta: { system: true },
        cell: ({ row }) => <WishlistGroupField rowId={row.id} entry={entryOf(row.original)} enabled={row.original.canPay && access.canWrite} groups={groups} onChange={(patch) => { change(row.original, patch) }} />,
      },
    ]
  }, [access.canWrite, change, entries, groups, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={unavailable.length > 0}>
        <Alert tone="warning" title={PAGE_TITLE}>
          <Stack gap={1}>
            <Text>{WISHLIST_MESSAGES.paymentNotAvailable}</Text>
            <Text id="txtUnavailableOrganizations" weight="semibold">{unavailable.map((item) => organizationLabel(item)).filter((label, index, all) => all.indexOf(label) === index).join(', ')}</Text>
          </Stack>
        </Alert>
      </Show>
      <DataTable
        id="tblWishlist"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.wishlistId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search event or organization"
        emptyTitle="No Events In Your Wishlist"
        emptyDescription="Events you mark as Interested appear here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Row justify="end" gap={4}>
        <Row gap={2}>
          <Text weight="semibold">Total:</Text>
          <Text id="txtWishlistTotal" weight="semibold">{formatMoney(total)}</Text>
        </Row>
        <Show when={access.canWrite}>
          <Button id="btnSetUpPaymentAccount" variant="outline" startIcon={<Icon as={WalletCards} />} loading={setup.isPending} onClick={() => { void handleAccountSetup() }}>Set Up Payment Account</Button>
        </Show>
        <Show when={access.canWrite}>
          <Button id="btnPayWishlist" variant="primary" startIcon={<Icon as={CreditCard} />} loading={pay.isPending} disabled={total <= 0} onClick={() => { void handlePay() }}>Pay</Button>
        </Show>
      </Row>
      <ConfirmDialog
        id="dlgRemoveWishlist"
        open={toRemove !== null}
        title="Remove Event"
        message={WISHLIST_MESSAGES.removeQuestion}
        confirmLabel="Yes"
        cancelLabel="No"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
      <PaymentSummaryModal outcome={outcome} onClose={() => { setOutcome(null) }} />
    </Stack>
  )
  //#endregion
}
