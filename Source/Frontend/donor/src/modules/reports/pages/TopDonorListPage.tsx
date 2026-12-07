import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { ReportActions } from '../components/ReportActions'
import { ReportTotal } from '../components/ReportTotal'
import { useExportTopDonors, useTopDonors } from '../hooks/useReports'
import type { ReportDonorRouteState, TopDonorRow } from '../types/Report.types'
import { REPORT_FILE_NAMES, REPORT_PATHS, orDash, toPageQuery, toSortQuery } from '../utils/reportUtils'

const PAGE_TITLE = 'Top Donor Details'

/**
 * Top Donor Details (`/top-donor-list`, Admin, no menu row as the legacy; the phase-7 Admin dashboard "View More" links it): every donor of the
 * organisation with a counted donation and an e-mail, paged, sorted (`name` default, `funds`, `gifts`) and searched on the server, with the
 * totals of Funds Raised and Estimated Gifts Value; View opens the single donor view; Export To Excel (server) and Print.
 */
export default function TopDonorListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const exportReport = useExportTopDonors()
  //#endregion

  //#region States
  const [table, setTable] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useTopDonors(toPageQuery(table))
  //#endregion

  //#region Handlers
  const handleExport = () => {
    exportReport.mutate(toSortQuery(table), {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.topDonors) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<TopDonorRow>[]>(() => [
    actionsColumn<TopDonorRow>((row) => [
      {
        key: 'view',
        id: 'menuItemViewDonations',
        label: 'View',
        icon: <Icon as={Eye} />,
        onSelect: () => { void navigate(REPORT_PATHS.donorDonations, { state: { donorId: row.donorId } satisfies ReportDonorRouteState }) },
      },
    ]),
    { id: 'name', header: 'Donor Name', accessorFn: (row) => row.donorName },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => orDash(formatPhoneDisplay(row.phoneNumber)), enableSorting: false, meta: { nowrap: true } },
    { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email), enableSorting: false },
    { id: 'gifts', header: 'Estimated Gifts Value', accessorFn: (row) => formatMoney(row.estimatedGiftsValue), meta: { align: 'right' } },
    { id: 'funds', header: 'Funds Raised', accessorFn: (row) => formatMoney(row.fundsRaised), meta: { align: 'right' } },
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <ReportActions onExport={handleExport} exporting={exportReport.isPending} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblTopDonors"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.donorId)}
        loading={isLoading || isFetching}
        emptyTitle="No Donors Found"
        server={{ total: data?.totalCount ?? 0, state: table, onStateChange: setTable }}
      />
      <ReportTotal id="txtTotalGifts" label="Total Estimated Gifts Value" amount={data?.totalGifts} />
      <ReportTotal id="txtTotalFunds" label="Total Funds Raised" amount={data?.totalFunds} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
