import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PrimaryCard, Tabs } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { DonationReportTable } from '../components/DonationReportTable'
import { OrganizationNote } from '../components/OrganizationNote'
import { ReportActions } from '../components/ReportActions'
import { ReportDateRange } from '../components/ReportDateRange'
import { useExportDonationReport, useReportFormData } from '../hooks/useReports'
import type { DonationReportFilterValues } from '../types/Report.types'
import {
  REPORT_FILE_NAMES, REPORT_KIND_TABS, defaultDonationValues, donorOptions, toIndividualDonationFilter, toReportKind, toSortQuery, type ReportKindTab,
} from '../utils/reportUtils'
import { REPORT_MESSAGES, isValidDateRange } from '../validators/Report.validator'

const PAGE_TITLE = 'Donation By Individuals'

/**
 * Donation By Individuals (`/individual-donation-report`, Admin, menu 215; legacy `individual-donation-report`): tabs Cash/Online Transfers and
 * Gifts; filters Donor (searchable, the organisation's members, the first one preselected as the legacy) and Start / End Date (today); the
 * donor's donations to the organisation, individual or as a group, paged and sorted on the server (`event`, `date`, `amount`), organisation
 * donations marked; the grand total; Export To Excel (server) and Print.
 */
export default function IndividualDonationReportPage() {
  //#region Hooks
  const formData = useReportFormData()
  const exportReport = useExportDonationReport()
  //#endregion

  //#region States
  const today = todayIsoDate()
  const [tab, setTab] = useState<ReportKindTab>('cash')
  const [values, setValues] = useState<DonationReportFilterValues>(() => defaultDonationValues(today))
  const [applied, setApplied] = useState<DonationReportFilterValues>(() => defaultDonationValues(today))
  const [table, setTable] = useState<TableState>(INITIAL_TABLE_STATE)
  const [version, setVersion] = useState(0)
  const kind = toReportKind(tab)
  const firstDonorId = formData.data?.donors[0]?.userId
  const donorId = toPositiveInt(applied.donorId) ?? firstDonorId
  const filter = useMemo(() => (donorId === undefined ? undefined : toIndividualDonationFilter(kind, donorId, applied)), [kind, donorId, applied])
  const options = useMemo(() => donorOptions(formData.data?.donors ?? []), [formData.data])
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
  }

  const handleExport = () => {
    if (filter === undefined) {
      notify.error(PAGE_TITLE, REPORT_MESSAGES.selectDonor)
      return
    }
    exportReport.mutate({ report: 'Individual', filter: { ...filter, ...toSortQuery(table) } }, {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.individual) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={formData.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(formData.error)}</Alert>
      </Show>
      <Tabs id="tabsIndividualDonation" items={REPORT_KIND_TABS} value={tab} onChange={handleTab} />
      <PrimaryCard id="cardIndividualDonationFilters" title="Filters">
        <Stack gap={4}>
          <FilterBar>
            <Select
              id="ddlDonor"
              label="Donor"
              placeholder="Select donor"
              options={options}
              loading={formData.isLoading}
              value={values.donorId || idToText(firstDonorId)}
              onChange={(value) => { change({ donorId: value ?? '' }) }}
            />
            <ReportDateRange dateFrom={values.dateFrom} dateTo={values.dateTo} onChange={change} />
          </FilterBar>
          <ReportActions onRun={handleRun} onExport={handleExport} exporting={exportReport.isPending} />
        </Stack>
      </PrimaryCard>
      <OrganizationNote />
      <DonationReportTable
        key={tableKey}
        id="tblIndividualDonations"
        report="Individual"
        layout="individual"
        filter={filter ?? {}}
        kind={kind}
        isGroupMode={false}
        enabled={filter !== undefined}
        state={table}
        onStateChange={setTable}
        pageTitle={PAGE_TITLE}
      />
    </Stack>
  )
  //#endregion
}
