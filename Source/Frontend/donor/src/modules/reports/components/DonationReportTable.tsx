import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, type TableState } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { useDonationReport } from '../hooks/useReports'
import type { DonationReportAction } from '../services/donationReportService'
import type { DonationReportRow, ReportKind } from '../types/Report.types'
import { REPORT_KIND_IDS, donationRowKey, donationSubtotals, orDash, toPageQuery, yesNo, type DonationGrouping } from '../utils/reportUtils'
import { EventOrCategoryCell } from './EventOrCategoryCell'
import { ReportTotal } from './ReportTotal'

/** The column set of a donation report. */
export type DonationReportLayout = 'event' | 'organization' | 'family' | 'individual'

/** The columns the API sorts on per report (Event Based and Organization Based keep the server's group order). */
const SORTABLE: Record<DonationReportLayout, readonly string[]> = {
  event: [],
  organization: [],
  family: ['member', 'date', 'amount'],
  individual: ['event', 'date', 'amount'],
}

const GROUPING: Record<DonationReportLayout, DonationGrouping> = { event: 'event', organization: 'category', family: 'none', individual: 'none' }

interface DonationReportTableProps {
  /** Id of the table (`tblEventDonations`). */
  id: string
  report: DonationReportAction
  layout: DonationReportLayout
  /** The applied filters of the report (with `kind`). */
  filter: object
  kind: ReportKind
  /** Group mode (Donor Type Group) of Event Based and Organization Based. */
  isGroupMode: boolean
  /** False keeps the list idle (no family group or donor yet). */
  enabled: boolean
  state: TableState
  onStateChange: (state: TableState) => void
  pageTitle: string
}

/**
 * The table of a donation report, paged on the server, with the grand total of the whole filter ("Grand Total"; gifts "Estimated Grand
 * Total"). Event Based and Organization Based come sorted by event or category (and group in Group mode); under the last row of a group on
 * the page a sub-row shows the group's name and its total over the whole filter (the legacy per-event tables and group accordions).
 */
export function DonationReportTable({ id, report, layout, filter, kind, isGroupMode, enabled, state, onStateChange, pageTitle }: DonationReportTableProps) {
  //#region States
  const { data, isLoading, isFetching, error } = useDonationReport(report, { ...toPageQuery(state), ...filter }, enabled)
  const isGifts = kind === REPORT_KIND_IDS.gifts
  const rows = useMemo(() => data?.items ?? [], [data])
  const subtotals = useMemo(() => donationSubtotals(rows, GROUPING[layout], isGroupMode), [rows, layout, isGroupMode])
  const searchable = layout === 'event' || layout === 'organization'
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DonationReportRow>[]>(() => {
    const eventColumn: ColumnDef<DonationReportRow> = { id: 'event', header: 'Event Name', accessorFn: (row) => orDash(row.eventName), cell: ({ row }) => <EventOrCategoryCell row={row.original} /> }
    const donorColumns: ColumnDef<DonationReportRow>[] = [
      { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email) },
      { id: 'phone', header: 'Phone Number', accessorFn: (row) => orDash(formatPhoneDisplay(row.phoneNumber)) },
    ]
    const groupColumn: ColumnDef<DonationReportRow> = { id: 'group', header: 'Group Name', accessorFn: (row) => orDash(row.groupName) }
    const leading: ColumnDef<DonationReportRow>[] = {
      event: [
        { id: 'event', header: 'Event Name', accessorFn: (row: DonationReportRow) => orDash(row.eventName) },
        ...(isGroupMode ? [groupColumn] : []),
        { id: 'donor', header: 'Donor Name', accessorFn: (row: DonationReportRow) => orDash(row.donorName) },
        ...donorColumns,
      ],
      organization: [
        { id: 'category', header: 'Category Name', accessorFn: (row: DonationReportRow) => orDash(row.categoryName) },
        ...(isGroupMode ? [groupColumn] : []),
        { id: 'donor', header: 'Donor Name', accessorFn: (row: DonationReportRow) => orDash(row.donorName) },
        ...donorColumns,
      ],
      family: [
        { id: 'member', header: 'Family Member Name', accessorFn: (row: DonationReportRow) => orDash(row.donorName) },
        { id: 'relation', header: 'Relation Name', accessorFn: (row: DonationReportRow) => orDash(row.relationName) },
        ...donorColumns,
        eventColumn,
      ],
      individual: [
        { id: 'donor', header: 'Donor Name', accessorFn: (row: DonationReportRow) => orDash(row.donorName) },
        ...donorColumns,
        eventColumn,
        groupColumn,
      ],
    }[layout]
    const trailing: ColumnDef<DonationReportRow>[] = isGifts
      ? [
          ...(layout === 'event' ? [{ id: 'inKind', header: 'Is Inkind', accessorFn: (row: DonationReportRow) => yesNo(row.isInKind) }] : []),
          { id: 'giftType', header: 'Gift Type', accessorFn: (row) => orDash(row.giftType) },
          { id: 'date', header: 'Donated On', accessorFn: (row) => formatDate(row.donatedOn) },
          { id: 'quantity', header: 'Gift Quantity', accessorFn: (row) => orDash(row.quantity), meta: { align: 'right' } },
          { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
        ]
      : [
          { id: 'donatedAs', header: 'Donated As', accessorFn: (row) => orDash(row.donatedAs) },
          { id: 'date', header: 'Donated On', accessorFn: (row) => formatDate(row.donatedOn) },
          { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
        ]
    return [...leading, ...trailing].map((column) => ({ ...column, enableSorting: SORTABLE[layout].includes(column.id ?? '') }))
  }, [layout, isGifts, isGroupMode])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={id}
        columns={columns}
        data={rows}
        getRowId={donationRowKey}
        loading={enabled && (isLoading || isFetching)}
        searchable={searchable}
        searchPlaceholder="Search donor or group name"
        emptyTitle="No Donations Found"
        emptyDescription="Try different filters or dates."
        server={{ total: data?.totalCount ?? 0, state, onStateChange }}
        renderSubRow={(row) => {
          const lines = subtotals.get(row)
          return lines
            ? (
                <Stack gap={1}>
                  {lines.map((line) => (
                    <Row key={line.key} justify="end" gap={2}>
                      <Text weight="semibold">{`${line.label}:`}</Text>
                      <Text weight="semibold">{formatMoney(line.amount)}</Text>
                    </Row>
                  ))}
                </Stack>
              )
            : null
        }}
      />
      <ReportTotal id="txtGrandTotal" label={isGifts ? 'Estimated Grand Total' : 'Grand Total'} amount={data?.totalAmount} />
    </Stack>
  )
  //#endregion
}
