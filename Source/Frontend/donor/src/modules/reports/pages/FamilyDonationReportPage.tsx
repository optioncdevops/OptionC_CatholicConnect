import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect } from '@app/components/form'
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
  REPORT_FILE_NAMES, REPORT_KIND_TABS, defaultDonationValues, familyGroupOptions, familyGroups, toFamilyDonationFilter, toReportKind, toSortQuery,
  type ReportKindTab,
} from '../utils/reportUtils'
import { REPORT_MESSAGES, isValidDateRange } from '../validators/Report.validator'

const PAGE_TITLE = 'Donation By Family'

/**
 * Donation By Family (`/family-donation-report`, Admin, menu 216; legacy `family-donation-report`): tabs Cash/Online Transfers and Gifts;
 * filters Family Group (the organisation's family groups, the first one preselected as the legacy) and Start / End Date (today); the donations
 * made as that group to the organisation, paged and sorted on the server (`member`, `date`, `amount`), organisation donations marked; the
 * grand total; Export To Excel (server) and Print.
 */
export default function FamilyDonationReportPage() {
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
  const firstGroupId = familyGroups(formData.data?.groups ?? [])[0]?.groupId
  const groupId = toPositiveInt(applied.groupId) ?? firstGroupId
  const filter = useMemo(() => (groupId === undefined ? undefined : toFamilyDonationFilter(kind, groupId, applied)), [kind, groupId, applied])
  const options = useMemo(() => familyGroupOptions(formData.data?.groups ?? []), [formData.data])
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
      notify.error(PAGE_TITLE, REPORT_MESSAGES.selectFamilyGroup)
      return
    }
    exportReport.mutate({ report: 'Family', filter: { ...filter, ...toSortQuery(table) } }, {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.family) },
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
      <Tabs id="tabsFamilyDonation" items={REPORT_KIND_TABS} value={tab} onChange={handleTab} />
      <PrimaryCard id="cardFamilyDonationFilters" title="Filters">
        <Stack gap={4}>
          <FilterBar>
            <NativeSelect
              id="ddlFamilyGroup"
              label="Family Group"
              placeholder="Select family group"
              options={options}
              disabled={formData.isLoading}
              value={values.groupId || idToText(firstGroupId)}
              onChange={(e) => { change({ groupId: e.target.value }) }}
            />
            <ReportDateRange dateFrom={values.dateFrom} dateTo={values.dateTo} onChange={change} />
          </FilterBar>
          <ReportActions onRun={handleRun} onExport={handleExport} exporting={exportReport.isPending} />
        </Stack>
      </PrimaryCard>
      <OrganizationNote />
      <DonationReportTable
        key={tableKey}
        id="tblFamilyDonations"
        report="Family"
        layout="family"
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
