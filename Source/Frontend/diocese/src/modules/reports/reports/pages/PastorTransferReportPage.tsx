import { useMemo, useState } from 'react'
import { Filter, Printer, RotateCcw } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import type { TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import type { ReportPrinter } from '../hooks/usePrintRows'
import { formatDate } from '@app/utilities/dateFormat'
import { ReportTable } from '../components/ReportTable'
import { usePastorTransferReport, useReportParishOptions } from '../hooks/useReports'
import type { PastorTransferReportFilter, PastorTransferReportRow } from '../types/Report.types'
import {
  ALL_REPORT_PARISHES_LABEL,
  INITIAL_TRANSFER_STATE,
  PRESENT_LABEL,
  REPORT_TITLES,
  defaultTransferFilter,
  toPastorTransferReportQuery,
  toReportParishOptions,
  toTransferRange,
  transferPrintLines,
} from '../utils/reportUtils'
import { validateReportRange } from '../validators/Report.validator'

/**
 * The Pastor Transfer report (legacy "Pastor Transfer" PDF report): the postings of the diocese's pastors whose period overlaps the chosen date range, newest first, paged and sorted
 * on the server. The filter on top is the parish and the date range (the last 12 months by default; both dates are needed) and applies when Filter is pressed. A posting still in
 * force shows "Present" as its end. Export CSV writes the whole filtered list and Print reads every posting that matches the APPLIED parish and date range and prints them as a report sheet.
 */
export default function PastorTransferReportPage() {
  //#region States
  const [printer, setPrinter] = useState<ReportPrinter | undefined>(undefined)
  const [state, setState] = useState<TableState>(INITIAL_TRANSFER_STATE)
  const [filter, setFilter] = useState<PastorTransferReportFilter>(defaultTransferFilter)
  const [draft, setDraft] = useState<PastorTransferReportFilter>(filter)
  //#endregion

  //#region Functions
  const query = toPastorTransferReportQuery(state, filter)
  const { list, loadAll } = usePastorTransferReport(query)
  const parishes = useReportParishOptions()
  const parishOptions = useMemo(() => toReportParishOptions(parishes.data ?? []), [parishes.data])
  //#endregion

  //#region Handlers
  const handleFilter = () => {
    const message = validateReportRange(toTransferRange(draft))
    if (message) {
      notify.warning(REPORT_TITLES.pastorTransfer, message)
      return
    }
    setFilter(draft)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleReset = () => {
    const defaults = defaultTransferFilter()
    setDraft(defaults)
    setFilter(defaults)
    setState(INITIAL_TRANSFER_STATE)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PastorTransferReportRow>[]>(() => [
    { id: 'pastor', header: 'Pastor', accessorKey: 'pastorName' },
    { id: 'role', header: 'Role', accessorFn: (posting) => posting.roleName ?? '-' },
    { id: 'parish', header: 'Parish', accessorFn: (posting) => posting.parishName ?? '-' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (posting) => formatDate(posting.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (posting) => (posting.dateTo === null ? PRESENT_LABEL : formatDate(posting.dateTo)) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={REPORT_TITLES.pastorTransfer}
        actions={<Button id="btnPrintPastorTransferReport" variant="outline" startIcon={<Icon as={Printer} />} loading={printer?.printing} disabled={printer === undefined} onClick={() => { void printer?.print() }}>Print</Button>}
      />
      <PagePanel>
        <FilterBar>
          <Select
            id="ddlReportParish"
            label="Parish"
            placeholder={ALL_REPORT_PARISHES_LABEL}
            options={parishOptions}
            value={draft.parishId}
            loading={parishes.isLoading}
            onChange={(value) => { setDraft({ ...draft, parishId: value ?? '' }) }}
          />
          <DateRangeField id="dtpReportPeriod" value={toTransferRange(draft)} onChange={(range) => { setDraft({ ...draft, from: range.from, to: range.to }) }} />
          <FilterAction flush>
            <Button id="btnFilterPastorTransferReport" variant="outline" startIcon={<Icon as={Filter} />} onClick={handleFilter}>Filter</Button>
            <Button id="btnResetPastorTransferReport" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={handleReset}>Reset</Button>
          </FilterAction>
        </FilterBar>
        <ReportTable
          id="tblPastorTransferReport"
          pageTitle={REPORT_TITLES.pastorTransfer}
          columns={columns}
          page={list.data}
          loading={list.isLoading || list.isFetching}
          error={list.error}
          state={state}
          onStateChange={setState}
          loadAll={loadAll}
          exportFileName="pastor-transfer-report"
          getRowId={(row) => String(row.id)}
          searchable={false}
          printSubtitle={transferPrintLines(filter, parishOptions)}
          onPrintChange={setPrinter}
          emptyTitle="No Postings Found"
          emptyDescription="Try a different parish or date range."
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
