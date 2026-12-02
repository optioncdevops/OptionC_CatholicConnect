import { useMemo, useState, type ReactNode } from 'react'
import { ClipboardCheck, CreditCard } from '@app/components/icons/fontAwesome'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FilterBar, PageHeader, Stack, PagePanel } from '@app/components/layout'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { ReportActions } from '../components/ReportActions'
import { ReportDateRange } from '../components/ReportDateRange'
import { useExportFailedDonationReport, useRerunReport } from '../hooks/useReports'
import type { FailedReportFilter, ReportDateFilter } from '../types/Report.types'
import { FAILED_REPORT_LIST_IDS, REPORT_FILE_NAMES, toDateFilter, toSortQuery } from '../utils/reportUtils'
import { REPORT_MESSAGES, isValidDateRange } from '../validators/Report.validator'
import { FailedReportTable } from './partials/FailedReportTable'

const PAGE_TITLE = 'Failed Donations'

type FailedReportTab = 'online' | 'cheques'

const TABS: { key: FailedReportTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'online', id: 'tabOnlineDonations', label: 'Online Donations', icon: <Icon as={CreditCard} /> },
  { key: 'cheques', id: 'tabCheckDonations', label: 'Check Donations', icon: <Icon as={ClipboardCheck} /> },
]

/**
 * Failed Donations, Admin (`/failed-donation` for an Admin, menu 219; legacy `failed-donation`): tabs Online Donations (the organisation's
 * completed online donations that are not Funded or Pending, legacy rule, owner Q2) and Check Donations (its rejected in-hand cheques); Start
 * / End Date (today); the organisation note; paged on the server with the grand total; Export To Excel (server) and Print.
 */
export default function FailedDonationReportPage() {
  //#region Hooks
  const exportReport = useExportFailedDonationReport()
  const rerun = useRerunReport()
  //#endregion

  //#region States
  const today = todayIsoDate()
  const [tab, setTab] = useState<FailedReportTab>('online')
  const [dates, setDates] = useState({ dateFrom: today, dateTo: today })
  const [applied, setApplied] = useState<ReportDateFilter>(() => toDateFilter(today, today))
  const [table, setTable] = useState<TableState>(INITIAL_TABLE_STATE)
  const [version, setVersion] = useState(0)
  const filter = useMemo<FailedReportFilter>(
    () => ({ listKind: tab === 'online' ? FAILED_REPORT_LIST_IDS.online : FAILED_REPORT_LIST_IDS.cheque, ...applied }),
    [tab, applied],
  )
  /** A new tab or Run Report remounts the table, so it starts on page one. */
  const tableKey = `${tab}${String(version)}`
  //#endregion

  //#region Handlers
  const restart = () => {
    setTable(INITIAL_TABLE_STATE)
    setVersion((current) => current + 1)
  }

  const handleTab = (next: FailedReportTab) => {
    setTab(next)
    restart()
  }

  const handleRun = () => {
    if (!isValidDateRange(dates.dateFrom, dates.dateTo)) {
      notify.error(PAGE_TITLE, REPORT_MESSAGES.endDateBeforeStart)
      return
    }
    setApplied(toDateFilter(dates.dateFrom, dates.dateTo))
    restart()
    rerun()
  }

  const handleExport = () => {
    exportReport.mutate({ ...filter, ...toSortQuery(table) }, {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.failed) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <ButtonNavbar id="navFailedDonationReport" ariaLabel="Choose Donation Type" items={TABS} value={tab} onChange={handleTab} />
      <FilterBar actions={<ReportActions compact onRun={handleRun} onExport={handleExport} exporting={exportReport.isPending} />}>
        <ReportDateRange dateFrom={dates.dateFrom} dateTo={dates.dateTo} onChange={(patch) => { setDates((current) => ({ ...current, ...patch })) }} />
      </FilterBar>
      <FailedReportTable key={tableKey} filter={filter} state={table} onStateChange={setTable} pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
