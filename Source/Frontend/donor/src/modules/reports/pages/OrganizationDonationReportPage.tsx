import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PrimaryCard, Tabs } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { DonationReportTable } from '../components/DonationReportTable'
import { ReportActions } from '../components/ReportActions'
import { ReportDateRange } from '../components/ReportDateRange'
import { useExportDonationReport, useReportCategories } from '../hooks/useReports'
import type { DonationReportFilterValues, OrganizationDonationFilter } from '../types/Report.types'
import {
  DONOR_TYPE_OPTIONS, REPORT_DONOR_TYPE_IDS, REPORT_FILE_NAMES, REPORT_KIND_TABS, categoryOptions, defaultDonationValues, toOrganizationDonationFilter,
  toReportKind, toSortQuery, type ReportKindTab,
} from '../utils/reportUtils'
import { REPORT_MESSAGES, isValidDateRange } from '../validators/Report.validator'

const PAGE_TITLE = 'Organization Based Donation'

/**
 * Organization Based Donation (`/organization-donation-summary`, Admin, menu 220; legacy `org-donation-summary`): tabs Cash/Online Transfers
 * and Gifts; filters Category (All, the organisation's and the global one), Donor Type (Individual default), Start / End Date (today); the
 * counted donations to the organisation itself, paged on the server, grouped by category (and group in Group mode) with each group's total
 * under its last row; the grand total; Export To Excel (server) and Print.
 */
export default function OrganizationDonationReportPage() {
  //#region Hooks
  const categories = useReportCategories()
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
  const filter = useMemo<OrganizationDonationFilter>(() => toOrganizationDonationFilter(kind, applied), [kind, applied])
  const options = useMemo(() => categoryOptions(categories.data ?? []), [categories.data])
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
    exportReport.mutate({ report: 'OrganizationBased', filter: { ...filter, ...toSortQuery(table) } }, {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.organizationBased) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={categories.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(categories.error)}</Alert>
      </Show>
      <Tabs id="tabsOrganizationDonation" items={REPORT_KIND_TABS} value={tab} onChange={handleTab} />
      <PrimaryCard id="cardOrganizationDonationFilters" title="Filters">
        <Stack gap={4}>
          <FilterBar>
            <NativeSelect
              id="ddlCategory"
              label="Category"
              placeholder="All"
              options={options}
              disabled={categories.isLoading}
              value={values.categoryId}
              onChange={(e) => { change({ categoryId: e.target.value }) }}
            />
            <NativeSelect
              id="ddlDonorType"
              label="Donor Type"
              options={[...DONOR_TYPE_OPTIONS]}
              value={values.donorTypeId}
              onChange={(e) => { change({ donorTypeId: e.target.value }) }}
            />
            <ReportDateRange dateFrom={values.dateFrom} dateTo={values.dateTo} onChange={change} />
          </FilterBar>
          <ReportActions onRun={handleRun} onExport={handleExport} exporting={exportReport.isPending} />
        </Stack>
      </PrimaryCard>
      <DonationReportTable
        key={tableKey}
        id="tblOrganizationDonations"
        report="OrganizationBased"
        layout="organization"
        filter={filter}
        kind={kind}
        isGroupMode={applied.donorTypeId === REPORT_DONOR_TYPE_IDS.group}
        enabled
        state={table}
        onStateChange={setTable}
        pageTitle={PAGE_TITLE}
      />
    </Stack>
  )
  //#endregion
}
