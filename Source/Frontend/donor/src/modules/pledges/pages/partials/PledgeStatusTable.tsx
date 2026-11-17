import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { usePledgeStatus } from '../../hooks/usePledges'
import type { PledgeStatus, PledgeStatusQuery } from '../../types/Pledge.types'
import { orDash, pledgeStatusRowKey, toPageQuery } from '../../utils/pledgeUtils'

interface PledgeStatusTableProps {
  /** The event of the filter (`undefined` = all events). */
  eventId: number | undefined
  pageTitle: string
}

/**
 * The Pledge Status tab (legacy pledge status grid): one row per item of the organisation's events with at least one pledge or receipt, its
 * required, committed (open and received pledges) and received quantities and the quantity still expected (never below 0), paged on the
 * server and sorted by event and item name.
 */
export function PledgeStatusTable({ eventId, pageTitle }: PledgeStatusTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query: PledgeStatusQuery = { ...toPageQuery(state), eventId }
  const { data, isLoading, isFetching, error } = usePledgeStatus(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PledgeStatus>[]>(() => [
    { id: 'eventName', header: 'Event Name', accessorFn: (row) => orDash(row.eventName), enableSorting: false },
    { id: 'itemName', header: 'Gift Type', accessorFn: (row) => orDash(row.itemName), enableSorting: false },
    { id: 'requiredQuantity', header: 'Required Quantity', accessorKey: 'requiredQuantity', enableSorting: false, meta: { align: 'right' } },
    { id: 'committedQuantity', header: 'Total Committed Quantity', accessorKey: 'committedQuantity', enableSorting: false, meta: { align: 'right' } },
    { id: 'receivedQuantity', header: 'Total Received Quantity', accessorKey: 'receivedQuantity', enableSorting: false, meta: { align: 'right' } },
    { id: 'yetToReceive', header: 'Quantity Yet To Receive', accessorKey: 'yetToReceive', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPledgeStatus"
        columns={columns}
        data={data?.items ?? []}
        getRowId={pledgeStatusRowKey}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="pledge-status"
        emptyTitle="No Pledges Found"
        emptyDescription="Try a different event."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
