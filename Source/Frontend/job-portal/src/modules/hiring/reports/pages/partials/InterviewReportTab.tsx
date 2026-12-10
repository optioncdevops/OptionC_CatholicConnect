import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, Select } from '@app/components/formControls'
import { Row, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { idToText, intToText } from '@app/utilities/valueConvert'
import { useExportInterviewReport, useInterviewReport } from '../../hooks/useReports'
import type { InterviewReportFilters, InterviewReportRow } from '../../types/Report.types'
import {
  REPORT_PATHS, initialInterviewReportFilters, instantText, interviewModeName, interviewStatusName, interviewStatusTone, toInterviewReportQuery, withinPageSize,
} from '../../utils/reportUtils'
import {
  DEFAULT_REPORT_SORT, INTERVIEW_REPORT_SORT_OPTIONS, REPORT_FILE_NAMES, REPORT_INTERVIEW_MODE_OPTIONS, REPORT_INTERVIEW_STATUS_OPTIONS, interviewReportFilterErrors,
} from '../../validators/Report.validator'
import { ReportJobFilter } from './ReportJobFilter'

export interface InterviewReportTabProps {
  /** The page title, the title of the export toast. */
  pageTitle: string
}

/**
 * The Interview Report (PHASE.md JP9 B5, `Report/GetInterviewReport`): one row per interview of the unit between Starts From and Starts To (required, at
 * most 366 days apart; the current month to start), filtered by Job, Status and Mode and sorted on the server; starts in the viewer's local time; the Under
 * 18 tag on names; Export To Excel of the same filter. Row action View Applicant. No place, link or note is shown (D9-9).
 */
export function InterviewReportTab({ pageTitle }: InterviewReportTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const exportReport = useExportInterviewReport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<InterviewReportFilters>(initialInterviewReportFilters)
  const filterErrors = interviewReportFilterErrors(filters)
  const isValid = filterErrors.startsFrom === undefined && filterErrors.startsTo === undefined
  const query = toInterviewReportQuery(filters, state)
  const list = useInterviewReport(query, isValid)
  //#endregion

  //#region Handlers
  /** A filter change returns to the first page. */
  const changeFilter = (name: keyof InterviewReportFilters, value: string) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const open = (row: InterviewReportRow) => { void navigate(REPORT_PATHS.applicantDetails, { state: { id: row.applicationId } }) }

  const exportExcel = () => {
    exportReport.mutate(query, {
      onSuccess: (content) => { saveFile(content, REPORT_FILE_NAMES.interview) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InterviewReportRow>[]>(() => {
    const rowActions = (row: InterviewReportRow): RowActionItem[] => [
      { key: 'view', id: 'menuItemReportViewInterviewApplicant', label: 'View Applicant', icon: <Icon as={Eye} />, onSelect: () => { void navigate(REPORT_PATHS.applicantDetails, { state: { id: row.applicationId } }) } },
    ]
    return [
      { id: 'startsAt', header: 'Starts', accessorFn: (row) => instantText(row.startsAt), enableSorting: false },
      { id: 'durationMinutes', header: 'Length (Minutes)', accessorFn: (row) => intToText(row.durationMinutes), enableSorting: false, meta: { align: 'right' } },
      { id: 'mode', header: 'Mode', accessorFn: (row) => interviewModeName(row.mode), enableSorting: false },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => interviewStatusName(row.status),
        enableSorting: false,
        cell: ({ row }) => <Badge tone={interviewStatusTone(row.original.status)} dot>{interviewStatusName(row.original.status)}</Badge>,
      },
      {
        id: 'applicantName',
        header: 'Applicant',
        accessorKey: 'applicantName',
        enableSorting: false,
        cell: ({ row }) => (
          <Row gap={2} wrap>
            <Text weight="semibold" breakWords>{row.original.applicantName}</Text>
            {row.original.isUnderAge ? <Badge tone="danger">Under 18</Badge> : null}
          </Row>
        ),
      },
      { id: 'jobTitle', header: 'Job', accessorKey: 'jobTitle', enableSorting: false, cell: ({ row }) => <Text breakWords>{row.original.jobTitle}</Text> },
      { id: 'proposedByName', header: 'Proposed By', accessorFn: (row) => row.proposedByName, enableSorting: false },
      { id: 'proposedAt', header: 'Proposed On', accessorFn: (row) => instantText(row.proposedAt), enableSorting: false },
      { id: 'answeredAt', header: 'Answered On', accessorFn: (row) => instantText(row.answeredAt), enableSorting: false },
      actionsColumn<InterviewReportRow>(rowActions, (row) => row.applicantName),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <DataTable
      level="secondary"
      id="tblInterviewReport"
      columns={columns}
      data={list.data?.items ?? []}
      getRowId={(row) => idToText(row.interviewId)}
      onRowClick={open}
      loading={list.isLoading || list.isFetching}
      error={list.error ? errorMessage(list.error) : null}
      onRetry={() => { void list.refetch() }}
      searchable={false}
      hidePrint
      columnMenu={false}
      toolbarActions={(
        <Button id="btnExportInterviewReport" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} loading={exportReport.isPending} disabled={!isValid} onClick={exportExcel}>
          Export To Excel
        </Button>
      )}
      filters={
        <>
          <DatePicker
            id="dtpInterviewReportStartsFrom"
            name="dtpInterviewReportStartsFrom"
            label="Starts From"
            placeholder="Select starts from"
            format="MM/dd/yyyy"
            outputFormat="yyyy-MM-dd"
            required
            maxDate={filters.startsTo || undefined}
            value={filters.startsFrom}
            error={filterErrors.startsFrom}
            onChange={(value) => { changeFilter('startsFrom', value) }}
          />
          <DatePicker
            id="dtpInterviewReportStartsTo"
            name="dtpInterviewReportStartsTo"
            label="Starts To"
            placeholder="Select starts to"
            format="MM/dd/yyyy"
            outputFormat="yyyy-MM-dd"
            required
            minDate={filters.startsFrom || undefined}
            value={filters.startsTo}
            error={filterErrors.startsTo}
            onChange={(value) => { changeFilter('startsTo', value) }}
          />
          <ReportJobFilter id="filterInterviewReportJob" value={filters.jobId} onChange={(value) => { changeFilter('jobId', value) }} />
          <Select id="filterInterviewReportStatus" label="Status" placeholder="All" value={filters.status} onChange={(value) => { changeFilter('status', value ?? '') }} options={REPORT_INTERVIEW_STATUS_OPTIONS} searchable={false} />
          <Select id="filterInterviewReportMode" label="Mode" placeholder="All" value={filters.mode} onChange={(value) => { changeFilter('mode', value ?? '') }} options={REPORT_INTERVIEW_MODE_OPTIONS} searchable={false} />
          <Select
            id="filterInterviewReportSort"
            label="Sort By"
            value={filters.sortBy}
            onChange={(value) => { changeFilter('sortBy', value ?? DEFAULT_REPORT_SORT) }}
            options={INTERVIEW_REPORT_SORT_OPTIONS}
            searchable={false}
            clearable={false}
          />
        </>
      }
      emptyTitle="No Interviews Found"
      emptyDescription="The interviews of your hiring team in the chosen dates show here."
      server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
    />
  )
  //#endregion
}
