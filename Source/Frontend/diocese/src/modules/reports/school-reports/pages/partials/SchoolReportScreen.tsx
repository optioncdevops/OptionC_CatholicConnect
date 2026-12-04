import { useMemo, useState } from 'react'
import { ArrowLeft, Download, Play } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useDownloadReport, useReportFilterOptions, useReportResult, useSchoolFilterOptions, useStaffOptions } from '../../hooks/useSchoolReports'
import type { ReportFilterErrors, ReportFilterValues, ReportRow, ReportRun, ReportTable, ResolvedReportFilters, SchoolReportDefinition } from '../../types/SchoolReport.types'
import {
  SCHOOL_REPORT_PATHS,
  autoRunFilters,
  effectiveReportFilters,
  emptyReportTables,
  initialReportFilters,
  needsSchoolFilters,
  resolveReportFilters,
  toReportFile,
  toReportOptionLists,
  withSchool,
} from '../../utils/schoolReportUtils'
import { validateReportFilters } from '../../validators/SchoolReport.validator'
import { ReportFilterBar } from './ReportFilterBar'
import { ReportResultView } from './ReportResultView'

export interface SchoolReportScreenProps {
  definition: SchoolReportDefinition
  /** Filters to run the report with at once (from a row of another report). */
  preset?: Partial<ReportFilterValues>
}

/**
 * The screen of one report: the filter row, "Run Report" for a report with filters shown on screen (a report without filters runs on opening
 * and has no Run Report button) and "Download Excel" for a file-only report (a report with tables exports from its table). The
 * filters are checked here before a call (the legacy API answers 500 to a bad date or list). The legacy API cannot page: a run answers
 * the whole list, and the tables page, sort and search in the browser.
 */
export function SchoolReportScreen({ definition, preset }: SchoolReportScreenProps) {
  //#region Hooks
  const navigate = useNavigate()
  const hasFilters = definition.filters.length > 0
  const options = useReportFilterOptions(hasFilters)
  const download = useDownloadReport()
  //#endregion

  //#region States
  const [values, setValues] = useState<ReportFilterValues>(() => initialReportFilters(definition, preset))
  const [errors, setErrors] = useState<ReportFilterErrors>({})
  const [submitted, setSubmitted] = useState<ReportRun | undefined>(() => {
    const filters = autoRunFilters(definition, initialReportFilters(definition, preset), preset)
    return filters ? { filters, run: 1 } : undefined
  })
  //#endregion

  //#region Functions
  const schoolId = toPositiveInt(values.schoolId)
  const schoolFilters = useSchoolFilterOptions(schoolId, needsSchoolFilters(definition))
  const staff = useStaffOptions(schoolId, definition.filters.includes('staff'))
  const result = useReportResult(definition, submitted?.filters, submitted?.run ?? 0)
  const lists = useMemo(() => toReportOptionLists(options.data, schoolFilters.data, staff.data), [options.data, schoolFilters.data, staff.data])
  const effective = effectiveReportFilters(values, lists)
  const emptyTables = useMemo(() => emptyReportTables(definition), [definition])
  const hasTables = definition.sources.length > 0

  /** The filters of a run or a download, or undefined (with the messages shown) when a filter refuses it. */
  const checkedFilters = (): ResolvedReportFilters | undefined => {
    const problems = validateReportFilters(definition.filters, effective)
    setErrors(problems)
    const messages = Object.values(problems)
    if (messages.length > 0) {
      notify.error(definition.title, messages)
      return undefined
    }
    return resolveReportFilters(effective, lists.years)
  }
  //#endregion

  //#region Handlers
  const handleChange = (patch: Partial<ReportFilterValues>) => {
    setValues((current) => ({ ...current, ...patch }))
  }

  const handleSchoolChange = (value: string) => {
    setValues((current) => withSchool(current, value))
  }

  const handleRun = () => {
    const filters = checkedFilters()
    if (filters) setSubmitted((current) => ({ filters, run: (current?.run ?? 0) + 1 }))
  }

  const handleDownload = () => {
    const file = definition.file
    const filters = checkedFilters()
    if (!file || !filters) return
    download.mutate({ file, filters }, {
      onSuccess: (answer) => {
        const saved = toReportFile(answer.data, `${definition.key}.xlsx`)
        if (saved) saveFile(saved.content, saved.fileName)
        notify.result(definition.title, answer)
      },
      onError: (e) => { notify.failure(definition.title, e) },
    })
  }

  const handleOpenLink = (table: ReportTable, row: ReportRow) => {
    if (!table.link || !row.link) return
    void navigate(SCHOOL_REPORT_PATHS.report, { state: { report: table.link.report, filters: row.link } })
  }
  //#endregion

  //#region Render
  const back = <Button id="btnBackToSchoolReports" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(SCHOOL_REPORT_PATHS.list) }}>Back</Button>
  const error = options.error ?? schoolFilters.error ?? staff.error
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={definition.title} actions={back} />
      <PagePanel>
        <Show when={error}>
          <Alert tone="danger" title={definition.title}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={hasFilters || definition.file !== undefined}>
          <ReportFilterBar
            filters={definition.filters}
            values={effective}
            errors={errors}
            lists={lists}
            loadingOptions={options.isLoading}
            loadingSchoolOptions={schoolFilters.isLoading}
            onChange={handleChange}
            onSchoolChange={handleSchoolChange}
            actions={(
              <>
                <Show when={hasTables && hasFilters}>
                  <Button id="btnRunReport" startIcon={<Icon as={Play} />} loading={result.isFetching} onClick={handleRun}>Run Report</Button>
                </Show>
                <Show when={definition.file !== undefined && !hasTables}>
                  <Button id="btnDownloadReport" variant="primary" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={handleDownload}>Download Excel</Button>
                </Show>
              </>
            )}
          />
        </Show>
        <Show when={result.error}>
          <Alert tone="danger" title={definition.title}>{errorMessage(result.error)}</Alert>
        </Show>
        {hasTables ? (
          submitted === undefined
            ? <EmptyState title="Run The Report" description="Choose the filters, then select Run Report." />
            : <ReportResultView result={result.data} loading={result.isLoading || result.isFetching} emptyTables={emptyTables} exportFileName={definition.key} onOpenLink={handleOpenLink} />
        ) : (
          <EmptyState title="Download The Report" description="Choose the filters, then select Download Excel. The school system builds the whole file, which can take a while." />
        )}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
