import { useMemo, useState } from 'react'
import { Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useDeletePledge, usePledgeList } from '../../hooks/useDonations'
import type { Pledge } from '../../types/Donation.types'
import { amountText, pledgeName, toDonationQuery } from '../../utils/donationUtils'
import { useEventCurrency } from '@modules/event-context'

interface PledgesTableProps {
  /** The event whose pledges are shown. */
  eventId: number
  /** The title of the page: the title of every toast and alert (rule F-11). */
  pageTitle: string
  /** True with the Write right on Donations: a pledge can then be deleted. */
  canWrite: boolean
}

/** The longest message the table shows in a cell. */
const MESSAGE_PREVIEW_LENGTH = 60

/**
 * The Pledges tab of Donations: what visitors promised on the public event page (Donate Now). A pledge is a promise, not money received: nothing was charged, and the pledged
 * total is shown apart from Total Donations. The list is paged, searched (start of the first name, last name or e-mail address) and sorted on the server (`date`, `name`,
 * `amount`). A pledge can be deleted with Write for an event that is not Completed and whose Donation module is on; there is no edit, because it is the visitor's promise.
 */
export function PledgesTable({ eventId, pageTitle, canWrite }: PledgesTableProps) {
  //#region Hooks
  const currency = useEventCurrency(eventId)
  const remove = useDeletePledge()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Pledge | null>(null)
  const { data, isLoading, isFetching, error } = usePledgeList(toDonationQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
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
  const columns = useMemo<ColumnDef<Pledge>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => pledgeName(row) },
    { id: 'email', header: 'Email', accessorKey: 'email', enableSorting: false },
    { id: 'amount', header: 'Pledged Amount', accessorFn: (row) => amountText(row.amount, currency), meta: { align: 'right' } },
    { id: 'message', header: 'Message', accessorFn: (row) => shortenText(row.message, MESSAGE_PREVIEW_LENGTH) || '-', enableSorting: false },
    { id: 'date', header: 'Pledged On', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    ...(canChange
      ? [actionsColumn<Pledge>((row) => [
          { key: 'delete', id: 'menuItemDeletePledge', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [canChange, currency])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Alert tone="info" title="Pledges">A pledge is a promise a visitor made on the public event page. Nothing has been charged, and pledges are not part of Total Donations.</Alert>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <Grid cols={4} gap={3}>
          <StatCard label="Total Pledged" value={amountText(data?.totalAmount ?? 0, currency)} />
        </Grid>
      </Show>
      <PrimaryCard id="sectionPledges" title="Pledges" flush>
        <DataTable
          id="tblPledges"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="pledges"
          emptyTitle="No Pledges Found"
          emptyDescription={state.search !== '' ? 'Try a different search.' : 'No visitor has made a pledge for this event yet.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <ConfirmDialog
          id="dlgDeletePledge"
          open={toDelete !== null}
          title="Delete Pledge"
          message={toDelete ? `The pledge of ${pledgeName(toDelete)} will be deleted. This cannot be undone.` : ''}
          confirmLabel="Delete"
          tone="danger"
          loading={remove.isPending}
          onConfirm={confirmDelete}
          onCancel={() => { setToDelete(null) }}
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
