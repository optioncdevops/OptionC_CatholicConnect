import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { useSingleGiving } from '../../hooks/useGiving'
import type { MyGivingFilterValues, SingleGiving } from '../../types/Giving.types'
import { eventOrOrganization, orDash, singleRowKey, statusGroupTone, toSingleGivingQuery, yesNo } from '../../utils/givingUtils'
import { PAY_AS_IDS } from '../../validators/Giving.validator'

interface SingleGivingTableProps {
  /** Donor Type and the filters of the tab. */
  filter: MyGivingFilterValues
  pageTitle: string
}

/**
 * My Giving, Single Transaction (legacy single grid): the caller's online one-time donations and in-hand cash, gifts and checks (or those of
 * his groups for Donor Type Group), paged, sorted (`date`, the default newest first, `event`, `organization`, `type`, `status`, `amount`) and
 * searched (event or organisation name) on the server, with the total of the whole filter.
 */
export function SingleGivingTable({ filter, pageTitle }: SingleGivingTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useSingleGiving(toSingleGivingQuery(state, filter))
  const isGroup = filter.donorTypeId === PAY_AS_IDS.group
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SingleGiving>[]>(() => [
    { id: 'event', header: 'Event Name', accessorFn: (row) => eventOrOrganization(row) },
    { id: 'organization', header: 'Organization Name', accessorFn: (row) => orDash(row.organizationName) },
    ...(isGroup ? [{ id: 'groupName', header: 'Group Name', accessorFn: (row: SingleGiving) => orDash(row.groupName), enableSorting: false }] : []),
    { id: 'type', header: 'Donation Type', accessorFn: (row) => orDash(row.donationTypeName) },
    { id: 'date', header: 'Donation Date', accessorFn: (row) => formatDate(row.donatedOn) },
    { id: 'category', header: 'Donation Category', accessorFn: (row) => orDash(row.categoryName), enableSorting: false },
    { id: 'inKind', header: 'In Kind', accessorFn: (row) => yesNo(row.isInKind), enableSorting: false },
    { id: 'giftName', header: 'Gift Type', accessorFn: (row) => orDash(row.giftName), enableSorting: false },
    { id: 'chequeNumber', header: 'Check Number', accessorFn: (row) => orDash(row.chequeNumber), enableSorting: false },
    { id: 'quantity', header: 'No Of Gifts', accessorFn: (row) => orDash(row.quantity), enableSorting: false, meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => row.statusName,
      cell: ({ row }) => <Badge tone={statusGroupTone(row.original.statusGroupId)}>{orDash(row.original.statusName)}</Badge>,
    },
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
  ], [isGroup])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSingleGiving"
        columns={columns}
        data={data?.items ?? []}
        getRowId={singleRowKey}
        loading={isLoading || isFetching}
        searchPlaceholder="Search event or organization"
        exportFileName="my-giving"
        emptyTitle="No Donations Found"
        emptyDescription="Try different filters."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Row justify="end" gap={2}>
        <Text weight="semibold">Total:</Text>
        <Text id="txtSingleGivingTotal" weight="semibold">{formatMoney(data?.totalAmount ?? 0)}</Text>
      </Row>
    </Stack>
  )
  //#endregion
}
