import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, LinkButton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { usePledgeList } from '../../hooks/usePledges'
import type { Pledge, PledgeListFilter, PledgeListQuery } from '../../types/Pledge.types'
import { isItemPledge, orDash, pledgeRowKey, toPageQuery, yesNo } from '../../utils/pledgeUtils'

interface PledgesTableProps {
  /** The filters of the list. */
  filter: PledgeListFilter
  pageTitle: string
  /** Opens Confirm Donation for an item pledge row (its donor, event and donor type). */
  onConfirm: (row: Pledge) => void
}

/**
 * The Pledges tab (legacy pledge grid): the open item pledges and the money pledges of the organisation's events (deleted events included) of
 * one donor type, paged and sorted on the server (`event`, the default, `donor`, `date`). Each item pledge has View/Confirm; a money pledge has none.
 */
export function PledgesTable({ filter, pageTitle, onConfirm }: PledgesTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query: PledgeListQuery = { ...toPageQuery(state), ...filter }
  const { data, isLoading, isFetching, error } = usePledgeList(query)
  const isGroup = filter.donorTypeId === 2
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Pledge>[]>(() => [
    {
      id: 'action',
      header: 'Action',
      enableSorting: false,
      meta: { system: true },
      cell: ({ row }) => (isItemPledge(row.original)
        ? <LinkButton id={`lnkConfirmPledge${row.id}`} onClick={() => { onConfirm(row.original) }}>View/Confirm</LinkButton>
        : '-'),
    },
    { id: 'event', header: 'Event Name', accessorFn: (row) => orDash(row.eventName) },
    ...(isGroup ? [{ id: 'groupName', header: 'Group Name', accessorFn: (row: Pledge) => orDash(row.groupName), enableSorting: false }] : []),
    { id: 'donor', header: 'Donor Name', accessorFn: (row) => orDash(row.donorName) },
    { id: 'inKind', header: 'In Kind', accessorFn: (row) => yesNo(isItemPledge(row)), enableSorting: false },
    { id: 'oneTime', header: 'One-Time', accessorFn: (row) => yesNo(!isItemPledge(row)), enableSorting: false },
    { id: 'giftName', header: 'Gift Type', accessorFn: (row) => orDash(row.giftName), enableSorting: false },
    { id: 'committedQuantity', header: 'Committed Quantity', accessorFn: (row) => orDash(row.committedQuantity), enableSorting: false, meta: { align: 'right' } },
    { id: 'date', header: 'Committed Date', accessorFn: (row) => formatDate(row.committedOn) },
    { id: 'amount', header: 'Committed Amount', accessorFn: (row) => formatMoney(row.amount), enableSorting: false, meta: { align: 'right' } },
  ], [isGroup, onConfirm])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPledges"
        columns={columns}
        data={data?.items ?? []}
        getRowId={pledgeRowKey}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="pledges"
        emptyTitle="No Pledges Found"
        emptyDescription="Try a different event or donor type."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
