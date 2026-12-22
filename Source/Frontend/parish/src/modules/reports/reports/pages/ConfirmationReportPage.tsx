import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Award } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useConfirmationReport } from '../hooks/useReports'
import type { ConfirmationReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultYearFilters, registerReference, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Confirmation Report'

/**
 * Confirmation Report (legacy `confirmation-report`, feature 81; P78): the live confirmation entries of the parish dated in the range, oldest first
 * (the legacy could list an entry twice). Sorted on the server (`code`, `name`, `confirmationDate`, `ministerName`). The last twelve months by default; Print and Export To Excel (the export also holds the parents and the register book reference in
 * their own columns). The certificate icon of a row opens its Confirmation Certificate (DevExpress, Report API) at `/confirmation-report-certificate`.
 */
export default function ConfirmationReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultYearFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useConfirmationReport(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ConfirmationReportRow>[]>(() => [
    { id: 'code', header: 'Confirmation Code', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorKey: 'personName' },
    { id: 'familyName', header: 'Family Name', accessorFn: (row) => row.familyName ?? '', enableSorting: false },
    { id: 'confirmationName', header: 'Confirmation Name', accessorFn: (row) => row.confirmationName ?? '', enableSorting: false },
    { id: 'sponsorName', header: 'Sponsor Name', accessorFn: (row) => row.sponsorName ?? '', enableSorting: false },
    { id: 'confirmationDate', header: 'Confirmation Date', accessorFn: (row) => formatDate(row.confirmationDate) },
    { id: 'place', header: 'Place', accessorKey: 'place', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'register', header: 'Register', accessorFn: (row) => registerReference(row), enableSorting: false },
    actionsColumn<ConfirmationReportRow>((row) => [
      { key: 'certificate', id: 'ibtnConfirmationCertificate', label: 'Generate Certificate', icon: <Icon as={Award} />, onSelect: () => { void navigate(REPORT_PATHS.confirmationCertificate, { state: { id: row.id } }) } },
    ], (row) => row.personName),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formConfirmationReport" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblConfirmationReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        toolbarActions={<ReportActions request={{ kind: 'confirmations', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.confirmations} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Confirmations Found"
        emptyDescription="No entry is dated in this range. Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
