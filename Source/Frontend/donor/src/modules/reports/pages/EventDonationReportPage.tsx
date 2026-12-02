import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { DonationReportTable } from '../components/DonationReportTable'
import { ReportActions } from '../components/ReportActions'
import { ReportDateRange } from '../components/ReportDateRange'
import { useExportDonationReport, useReportEvents, useRerunReport } from '../hooks/useReports'
import type { DonationReportFilterValues, EventDonationFilter } from '../types/Report.types'
import {
  DONOR_TYPE_OPTIONS, EVENT_STATUS_OPTIONS, REPORT_DONOR_TYPE_IDS, REPORT_FILE_NAMES, defaultDonationValues, eventOptions,
  toEventDonationFilter, toReportKind, toSortQuery, type ReportKindTab,
} from '../utils/reportUtils'
import { REPORT_MESSAGES, isValidDateRange } from '../validators/Report.validator'

import { ReportKindNavbar } from './partials/ReportKindNavbar'
const PAGE_TITLE = 'Event Based Donation'

/**
 * Event Based Donation (`/event-donation-summary`, Admin, menu 218; legacy `event-donation-summary`): tabs Cash/Online Transfers and Gifts;
 * filters Event Status, Donor Type (Individual default), Events, Start / End Date (today); the counted donations to the organisation's events,
 * paged on the server, grouped by event (and group in Group mode) with each group's total under its last row; the grand total; Export To
 * Excel (server) and Print.
 */
export default function EventDonationReportPage() {
  //#region Hooks
  const events = useReportEvents()
  const exportReport = useExportDonationReport()
  const rerun = useRerunReport()
  //#endregion

  //#region States
  const today = todayIsoDate()
  const [tab, setTab] = useState<ReportKindTab>('cash')
  const [values, setValues] = useState<DonationReportFilterValues>(() => defaultDonationValues(today))
  const [applied, setApplied] = useState<DonationReportFilterValues>(() => defaultDonationValues(today))
  const [table, setTable] = useState<TableState>(INITIAL_TABLE_STATE)
  const [version, setVersion] = useState(0)
  const kind = toReportKind(tab)
  const filter = useMemo<EventDonationFilter>(() => toEventDonationFilter(kind, applied), [kind, applied])
  const options = useMemo(() => eventOptions(events.data ?? [], values.eventStatusId), [events.data, values.eventStatusId])
  /** A new tab or Run Report remounts the table, so it starts on page one. */
  const tableKey = `${tab}${String(version)}`
  //#endregion

  //#region Handlers
  const change = (patch: Partial<DonationReportFilterValues>) => { setValues((current) => ({ ...current, ...patch })) }

  const restart = () => {
    setTable(INITIAL_TABLE_STATE)
    setVersion((current) => current + 1)
  }

  const handleTab = (next: ReportKindTab) => {
    setTab(next)
    restart()
  }

  const handleRun = () => {
    if (!isValidDateRange(values.dateFrom, values.dateTo)) {
      notify.error(PAGE_TITLE, REPORT_MESSAGES.endDateBeforeStart)
      return
    }
    setApplied(values)
    restart()
    rerun()
  }

  const handleExport = () => {
    exportReport.mutate({ report: 'EventBased', filter: { ...filter, ...toSortQuery(table) } }, {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.eventBased) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <Show when={events.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(events.error)}</Alert>
      </Show>
      <ReportKindNavbar id="navEventDonation" value={tab} onChange={handleTab} />
      <FilterBar actions={<ReportActions compact onRun={handleRun} onExport={handleExport} exporting={exportReport.isPending} />}>
        <Select
          id="ddlEventStatus"
          label="Event Status"
          placeholder="All"
          options={EVENT_STATUS_OPTIONS}
          searchable={false}
          value={values.eventStatusId}
          onChange={(value) => { change({ eventStatusId: value ?? '', eventId: '' }) }}
        />
        <Select
          id="ddlDonorType"
          label="Donor Type"
          options={DONOR_TYPE_OPTIONS}
          clearable={false}
          searchable={false}
          value={values.donorTypeId}
          onChange={(value) => { change({ donorTypeId: value ?? '' }) }}
        />
        <Select
          id="ddlEvents"
          label="Events"
          placeholder="All"
          options={options}
          disabled={events.isLoading}
          value={values.eventId}
          onChange={(value) => { change({ eventId: value ?? '' }) }}
        />
        <ReportDateRange dateFrom={values.dateFrom} dateTo={values.dateTo} onChange={change} />
      </FilterBar>
      <DonationReportTable
        key={tableKey}
        id="tblEventDonations"
        report="EventBased"
        layout="event"
        filter={filter}
        kind={kind}
        isGroupMode={applied.donorTypeId === REPORT_DONOR_TYPE_IDS.group}
        enabled
        state={table}
        onStateChange={setTable}
        pageTitle={PAGE_TITLE}
      />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
