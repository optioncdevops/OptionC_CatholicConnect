import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PrimaryCard } from '@app/components/ui'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { ReportActions } from '../components/ReportActions'
import { ReportDateRange } from '../components/ReportDateRange'
import { ReportTotal } from '../components/ReportTotal'
import { useDonorReport, useDonorReportBounds, useExportDonorReport, useReportStates } from '../hooks/useReports'
import type { DonorReportFilterValues, DonorReportRow } from '../types/Report.types'
import {
  DONOR_STATUS_OPTIONS, REPORT_FILE_NAMES, amountRangeOptions, associationOptions, associationText, defaultDonorReportValues, donorNameText, eventsRangeOptions,
  orDash, stateOptions, toDonorReportFilter, toPageQuery, toSortQuery,
} from '../utils/reportUtils'
import { REPORT_MESSAGES, isValidDateRange } from '../validators/Report.validator'

const PAGE_TITLE = 'Donor List'

/**
 * Donor List (`/donor-report`, Admin, menu 214; legacy `donor-report`): filters Donor State, Donor Status (Active default), Start / End Date
 * on Invited On (today), Donated Events Count, Donor's Association and Funds Donated (ranges built from `DonorReport/GetFilters`, legacy);
 * the 13 legacy columns, paged, sorted (`name` default, `joined`, `events`, `amount`) and searched on the server; the total of Funds Donated;
 * Export To Excel (server) and Print.
 */
export default function DonorListReportPage() {
  //#region Hooks
  const states = useReportStates()
  const bounds = useDonorReportBounds()
  const exportReport = useExportDonorReport()
  //#endregion

  //#region States
  const today = todayIsoDate()
  const [values, setValues] = useState<DonorReportFilterValues>(() => defaultDonorReportValues(today))
  const [applied, setApplied] = useState<DonorReportFilterValues>(() => defaultDonorReportValues(today))
  const [table, setTable] = useState<TableState>(INITIAL_TABLE_STATE)
  const [version, setVersion] = useState(0)
  const filter = useMemo(() => toDonorReportFilter(applied), [applied])
  const { data, isLoading, isFetching, error } = useDonorReport({ ...toPageQuery(table), ...filter })
  const stateList = useMemo(() => stateOptions(states.data ?? []), [states.data])
  const eventsList = useMemo(() => eventsRangeOptions(bounds.data?.eventsCount ?? 0), [bounds.data])
  const amountList = useMemo(() => amountRangeOptions(bounds.data?.maxAmountDonated ?? 0), [bounds.data])
  const associationList = useMemo(() => associationOptions(bounds.data?.yearCount ?? 0), [bounds.data])
  const pickerError = states.error ?? bounds.error
  //#endregion

  //#region Handlers
  const change = (patch: Partial<DonorReportFilterValues>) => { setValues((current) => ({ ...current, ...patch })) }

  const handleRun = () => {
    if (!isValidDateRange(values.dateFrom, values.dateTo)) {
      notify.error(PAGE_TITLE, REPORT_MESSAGES.endDateBeforeStart)
      return
    }
    setApplied(values)
    setTable(INITIAL_TABLE_STATE)
    setVersion((current) => current + 1)
  }

  const handleExport = () => {
    exportReport.mutate({ ...filter, ...toSortQuery(table) }, {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.donorList) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DonorReportRow>[]>(() => [
    { id: 'name', header: 'Donor Name', accessorFn: (row) => donorNameText(row.donorName, row.isOptionCUser) },
    { id: 'gender', header: 'Gender', accessorFn: (row) => orDash(row.genderName), enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email), enableSorting: false },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => orDash(formatPhoneDisplay(row.phoneNumber)), enableSorting: false },
    { id: 'address', header: 'Address', accessorFn: (row) => orDash(row.address), enableSorting: false },
    { id: 'city', header: 'City', accessorFn: (row) => orDash(row.city), enableSorting: false },
    { id: 'state', header: 'State', accessorFn: (row) => orDash(row.stateName), enableSorting: false },
    { id: 'zipCode', header: 'Zip Code', accessorFn: (row) => orDash(row.zipCode), enableSorting: false },
    { id: 'joined', header: 'Invited On', accessorFn: (row) => formatDate(row.invitedOn) },
    { id: 'groups', header: 'Group Associated', accessorFn: (row) => row.groupCount, enableSorting: false, meta: { align: 'right' } },
    { id: 'events', header: 'Donated Events', accessorFn: (row) => row.donatedEventCount, meta: { align: 'right' } },
    { id: 'association', header: 'Associated', accessorFn: (row) => associationText(row.associationYears), enableSorting: false },
    { id: 'amount', header: 'Funds Donated', accessorFn: (row) => formatMoney(row.fundsDonated), meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={pickerError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(pickerError)}</Alert>
      </Show>
      <PrimaryCard id="cardDonorListFilters" title="Filters">
        <Stack gap={4}>
          <FilterBar>
            <NativeSelect
              id="ddlDonorState"
              label="Donor State"
              placeholder="All"
              options={stateList}
              disabled={states.isLoading}
              value={values.stateId}
              onChange={(e) => { change({ stateId: e.target.value }) }}
            />
            <NativeSelect
              id="ddlDonorStatus"
              label="Donor Status"
              placeholder="All"
              options={[...DONOR_STATUS_OPTIONS]}
              value={values.donorStatus}
              onChange={(e) => { change({ donorStatus: e.target.value }) }}
            />
            <ReportDateRange dateFrom={values.dateFrom} dateTo={values.dateTo} onChange={change} />
            <NativeSelect
              id="ddlDonatedEventsCount"
              label="Donated Events Count"
              placeholder="All"
              options={eventsList}
              disabled={bounds.isLoading}
              value={values.eventsRange}
              onChange={(e) => { change({ eventsRange: e.target.value }) }}
            />
            <NativeSelect
              id="ddlDonorAssociation"
              label="Donor's Association"
              aria-description="Donor's Association With The Organization"
              placeholder="All"
              options={associationList}
              disabled={bounds.isLoading}
              value={values.associationYears}
              onChange={(e) => { change({ associationYears: e.target.value }) }}
            />
            <NativeSelect
              id="ddlFundsDonated"
              label="Funds Donated"
              placeholder="All"
              options={amountList}
              disabled={bounds.isLoading}
              value={values.amountRange}
              onChange={(e) => { change({ amountRange: e.target.value }) }}
            />
          </FilterBar>
          <ReportActions onRun={handleRun} onExport={handleExport} exporting={exportReport.isPending} />
        </Stack>
      </PrimaryCard>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        key={version}
        id="tblDonorListReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.donorId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search name or email"
        emptyTitle="No Donors Found"
        emptyDescription="Try different filters or dates."
        server={{ total: data?.totalCount ?? 0, state: table, onStateChange: setTable }}
      />
      <ReportTotal id="txtTotalFundsDonated" label="Total Funds Donated" amount={data?.totalAmount} />
    </Stack>
  )
  //#endregion
}
