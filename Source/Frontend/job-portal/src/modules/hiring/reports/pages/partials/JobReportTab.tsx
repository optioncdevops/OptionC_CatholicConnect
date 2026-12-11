import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, Select } from '@app/components/formControls'
import { FilterBar, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { idToText, intToText } from '@app/utilities/valueConvert'
import { useExportJobReport, useJobReport } from '../../hooks/useReports'
import type { JobReportFilters, JobReportRow } from '../../types/Report.types'
import { INITIAL_JOB_REPORT_FILTERS, REPORT_PATHS, dateText, instantText, jobStateName, jobStateTone, toJobReportQuery, withinPageSize } from '../../utils/reportUtils'
import { DEFAULT_REPORT_SORT, JOB_REPORT_SORT_OPTIONS, REPORT_FILE_NAMES, REPORT_JOB_STATE_OPTIONS, jobReportFilterError } from '../../validators/Report.validator'

export interface JobReportTabProps {
  /** The page title, the title of the export toast. */
  pageTitle: string
}

/** A count column of the Job Report, right-aligned. */
const countColumn = (id: keyof JobReportRow & string, header: string): ColumnDef<JobReportRow> => ({
  id,
  header,
  accessorFn: (row) => intToText(row[id] as number),
  enableSorting: false,
  meta: { align: 'right' },
})

/**
 * The Job Report (PHASE.md JP9 B3, `Report/GetJobReport`): one row per job of the unit with its application counts by status, interviews, invitations and
 * website clicks; title search, State, Posted From / To and the sort on the server; Export To Excel of the same filter. Row actions View Job, View Applicants.
 */
export function JobReportTab({ pageTitle }: JobReportTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const exportReport = useExportJobReport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<JobReportFilters>(INITIAL_JOB_REPORT_FILTERS)
  const filterError = jobReportFilterError(filters)
  const query = toJobReportQuery(filters, state)
  const list = useJobReport(query, filterError === undefined)
  //#endregion

  //#region Handlers
  /** A filter change returns to the first page. */
  const changeFilter = (name: keyof JobReportFilters, value: string) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const exportExcel = () => {
    exportReport.mutate(query, {
      onSuccess: (content) => { saveFile(content, REPORT_FILE_NAMES.job) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<JobReportRow>[]>(() => {
    const rowActions = (row: JobReportRow): RowActionItem[] => [
      { key: 'view', id: 'menuItemReportViewJob', label: 'View Job', icon: <Icon as={Eye} />, onSelect: () => { void navigate(REPORT_PATHS.jobDetails, { state: { id: row.jobId } }) } },
      { key: 'applicants', id: 'menuItemReportViewApplicants', label: 'View Applicants', icon: <Icon as={Users} />, onSelect: () => { void navigate(REPORT_PATHS.applicants, { state: { jobId: row.jobId } }) } },
    ]
    return [
      {
        id: 'title',
        header: 'Job',
        accessorKey: 'title',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text weight="semibold" breakWords>{row.original.title}</Text>
            <Text tone="muted" breakWords>{row.original.hiringName}</Text>
          </Stack>
        ),
      },
      {
        id: 'state',
        header: 'State',
        accessorFn: (row) => jobStateName(row.state),
        enableSorting: false,
        cell: ({ row }) => <Badge tone={jobStateTone(row.original.state)} dot>{jobStateName(row.original.state)}</Badge>,
      },
      { id: 'publishAt', header: 'Published', accessorFn: (row) => instantText(row.publishAt), enableSorting: false },
      { id: 'closingDate', header: 'Closing Date', accessorFn: (row) => dateText(row.closingDate), enableSorting: false },
      countColumn('openings', 'Openings'),
      countColumn('applied', 'Applied'),
      countColumn('shortlisted', 'Shortlisted'),
      countColumn('selected', 'Selected'),
      countColumn('notSelected', 'Not Selected'),
      countColumn('withdrawn', 'Withdrawn'),
      countColumn('total', 'Total'),
      countColumn('notViewed', 'Not Viewed'),
      countColumn('interviewCount', 'Interviews'),
      countColumn('invitationCount', 'Invitations'),
      countColumn('websiteClicks', 'Website Clicks'),
      countColumn('websiteApplied', 'Applied On Website'),
      actionsColumn<JobReportRow>(rowActions, (row) => row.title),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <>
      <FilterBar fill tight>
        <Select id="filterJobReportState" label="State" placeholder="All" value={filters.state} onChange={(value) => { changeFilter('state', value ?? '') }} options={REPORT_JOB_STATE_OPTIONS} searchable={false} />
        <DatePicker
          id="dtpJobReportPostedFrom"
          name="dtpJobReportPostedFrom"
          label="Posted From"
          placeholder="Select posted from"
          format="MM/dd/yyyy"
          outputFormat="yyyy-MM-dd"
          maxDate={filters.postedTo || undefined}
          value={filters.postedFrom}
          onChange={(value) => { changeFilter('postedFrom', value) }}
        />
        <DatePicker
          id="dtpJobReportPostedTo"
          name="dtpJobReportPostedTo"
          label="Posted To"
          placeholder="Select posted to"
          format="MM/dd/yyyy"
          outputFormat="yyyy-MM-dd"
          minDate={filters.postedFrom || undefined}
          value={filters.postedTo}
          error={filterError}
          onChange={(value) => { changeFilter('postedTo', value) }}
        />
        <Select id="filterJobReportSort" label="Sort By" value={filters.sortBy} onChange={(value) => { changeFilter('sortBy', value ?? DEFAULT_REPORT_SORT) }} options={JOB_REPORT_SORT_OPTIONS} searchable={false} clearable={false} />
      </FilterBar>
      <DataTable
        level="secondary"
        id="tblJobReport"
        columns={columns}
        data={list.data?.items ?? []}
        getRowId={(row) => idToText(row.jobId)}
        loading={list.isLoading || list.isFetching}
        error={list.error ? errorMessage(list.error) : null}
        onRetry={() => { void list.refetch() }}
        hidePrint
        columnMenu={false}
        toolbarActions={(
          <Button id="btnExportJobReport" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} loading={exportReport.isPending} disabled={filterError !== undefined} onClick={exportExcel}>
            Export To Excel
          </Button>
        )}
        emptyTitle="No Jobs Found"
        emptyDescription="The jobs of your hiring team that match the filters show here."
        server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
      />
    </>
  )
  //#endregion
}
