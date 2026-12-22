import { FigureBand } from '@app/components/portal'
import { useMemo, useState } from 'react'
import { ChartColumn, TrendingUp } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard } from '@app/components/charts'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormSelect, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Skeleton } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useAuditReport } from '../hooks/useAuditReport'
import type { AuditReportFormValues, AuditReportQuery, AuditReportYear } from '../types/AuditReport.types'
import { AUDIT_REPORT_CATEGORY_OPTIONS, defaultAuditReportFilters, reportSeries, seriesBars, seriesTotal, toAuditReportQuery } from '../utils/auditReportUtils'
import { AUDIT_REPORT_LIMITS, auditReportSchema } from '../validators/AuditReport.validator'

const PAGE_TITLE = 'Audit Report'

/**
 * Audit Report (legacy `audit-report`): for the years chosen (at most 50) and a category (All, Families, Baptisms, Confirmations, Matrimonies), the families
 * registered and the sacraments of the parish per year, counted by the registration and sacrament dates (P72): a total per category, a bar chart per
 * category and the table of the years.
 */
export default function AuditReportPage() {
  //#region States
  const [query, setQuery] = useState<AuditReportQuery>(() => toAuditReportQuery(defaultAuditReportFilters()))
  const report = useAuditReport(query)
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<AuditReportFormValues>({ resolver: zodResolver(auditReportSchema), defaultValues: defaultAuditReportFilters() })
  //#endregion

  //#region Handlers
  const onValid = (values: AuditReportFormValues) => { setQuery(toAuditReportQuery(values)) }
  const onInvalid = (errors: FieldErrors<AuditReportFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Columns
  const rows = useMemo<AuditReportYear[]>(() => report.data ?? [], [report.data])
  const series = useMemo(() => reportSeries(rows), [rows])
  const columns = useMemo<ColumnDef<AuditReportYear>[]>(() => [
    { id: 'year', header: 'Year', accessorFn: (row) => intToText(row.year), enableSorting: false },
    ...series.map((item): ColumnDef<AuditReportYear> => ({ id: item.key, header: item.label, accessorFn: (row) => intToText(row[item.key] ?? 0), enableSorting: false })),
  ], [series])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formAuditReport" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }}>
        <FormRequiredNote id="txtRequiredNote" />
        <FilterBar wide>
          <FormTextField control={control} id="txtFromYear" name="fromYear" label="From Year" required autoFocus inputMode="numeric" placeholder="Enter from year" maxLength={AUDIT_REPORT_LIMITS.yearDigits} />
          <FormTextField control={control} id="txtToYear" name="toYear" label="To Year" required inputMode="numeric" placeholder="Enter to year" maxLength={AUDIT_REPORT_LIMITS.yearDigits} hint="At most 50 years in one report." />
          <FormSelect control={control} id="ddlAuditCategory" name="category" label="Category" required placeholder="Select category" options={[...AUDIT_REPORT_CATEGORY_OPTIONS]} />
          <FilterAction>
            <Button startIcon={<Icon as={ChartColumn} />} id="btnShowAuditReport" type="submit" variant="primary" loading={report.isFetching}>Show Report</Button>
          </FilterAction>
        </FilterBar>
      </Form>
      <Show when={report.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(report.error)}</Alert>
      </Show>
      <Show when={report.isLoading}>
        <Skeleton />
      </Show>
      <Show when={!report.isLoading && !report.error}>
        <FigureBand
          id="secAuditReportPageFigures"
          items={series.map((item) => ({ id: `crdAuditReport${item.key}`, label: item.label, value: intToText(seriesTotal(rows, item.key)), icon: <Icon as={TrendingUp} />, hint: `${intToText(query.fromYear)} To ${intToText(query.toYear)}` }))}
        />
        <Grid cols={2}>
          {series.map((item) => (
            <BarChartCard key={item.key} title={item.label} description="Per year" data={seriesBars(rows, item.key)} />
          ))}
        </Grid>
        <DataTable
          id="tblAuditReport"
          columns={columns}
          data={rows}
          getRowId={(row) => intToText(row.year)}
          loading={report.isFetching}
          searchable={false}
          columnMenu={false}
          exportFileName="audit-report"
          emptyTitle="No Years To Show"
          emptyDescription="Choose the years and show the report."
        />
      </Show>
    </Stack>
  )
  //#endregion
}
