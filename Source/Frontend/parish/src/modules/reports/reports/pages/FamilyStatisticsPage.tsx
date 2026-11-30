import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AreaChartCard, BarChartCard } from '@app/components/charts'
import { DataTable } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { monthName } from '@app/utilities/dateFormat'
import { intToText, toNumberOrUndefined } from '@app/utilities/valueConvert'
import { useFamilyStatistics, useFamilyStatisticsOptions } from '../hooks/useReports'
import type { FamilyStatisticsMonth } from '../types/Report.types'
import { REPORT_PATHS, familyStatisticsChart, toFamilyStatisticsFilter } from '../utils/reportUtils'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Family Statistics'

/** The rows of a year: the table shows them on one page. */
const MONTHS_IN_YEAR = 12

/**
 * Family Statistics (legacy `family-statistics`, feature 73; P77): one row per month of a year that has started (new families, active at the month end, made
 * inactive, deleted, transferred to another parish), for every family, the parish's own (no mission parish) or one mission parish; two charts and the table,
 * with Print and Export To Excel. The year defaults to this year (the legacy was fixed on 2023 and never sent the chosen year).
 */
export default function FamilyStatisticsPage() {
  //#region States
  const options = useFamilyStatisticsOptions()
  const [year, setYear] = useState<number>()
  const [churchId, setChurchId] = useState('')
  const appliedYear = year ?? options.data?.years[0]
  const filter = toFamilyStatisticsFilter(appliedYear, churchId)
  const statistics = useFamilyStatistics(filter)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyStatisticsMonth>[]>(() => [
    { id: 'month', header: 'Month', accessorFn: (row) => monthName(row.monthNumber), enableSorting: false },
    { id: 'newFamilies', header: 'New Families', accessorFn: (row) => intToText(row.newFamilies), enableSorting: false },
    { id: 'activeFamilies', header: 'Active Families', accessorFn: (row) => intToText(row.activeFamilies), enableSorting: false },
    { id: 'inactiveFamilies', header: 'Inactive Families', accessorFn: (row) => intToText(row.inactiveFamilies), enableSorting: false },
    { id: 'deletedFamilies', header: 'Deleted Families', accessorFn: (row) => intToText(row.deletedFamilies), enableSorting: false },
    { id: 'transferredFamilies', header: 'Transferred Families', accessorFn: (row) => intToText(row.transferredFamilies), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />

  const months = statistics.data?.months ?? []
  const yearOptions = (options.data?.years ?? []).map((value) => ({ value: intToText(value), label: intToText(value) }))
  const churchOptions = (options.data?.churches ?? []).map((church) => ({ value: intToText(church.id), label: church.name }))
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="ddlYear" label="Year" value={intToText(appliedYear)} options={yearOptions} searchable={false} clearable={false} onChange={(value) => { setYear(toNumberOrUndefined((value ?? ''))) }} />
        <Select id="ddlChurch" label="Parish Or Mission Parish" value={churchId} placeholder="All" options={churchOptions} searchable={false} onChange={(value) => { setChurchId((value ?? '')) }} />
      </FilterBar>
      <Show when={statistics.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(statistics.error)}</Alert>
      </Show>
      <Grid cols={2}>
        <AreaChartCard title="Active Families" description="At the end of each month" data={familyStatisticsChart(months, (month) => month.activeFamilies)} />
        <BarChartCard title="New Families" description="Registered in each month" data={familyStatisticsChart(months, (month) => month.newFamilies)} />
      </Grid>
      <DataTable
        id="tblFamilyStatistics"
        columns={columns}
        data={months}
        getRowId={(row) => intToText(row.monthNumber)}
        loading={statistics.isLoading || statistics.isFetching}
        searchable={false}
        columnMenu={false}
        initialPageSize={MONTHS_IN_YEAR}
        toolbarActions={filter ? <ReportActions request={{ kind: 'familyStatistics', filter }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.familyStatistics} disabled={months.length === 0} /> : undefined}
        emptyTitle="No Months To Show"
        emptyDescription="The chosen year has not started yet."
      />
    </Stack>
  )
  //#endregion
}
