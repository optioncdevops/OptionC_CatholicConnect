import { useMemo, useState } from 'react'
import { Eye, FileSpreadsheet } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, Select } from '@app/components/formControls'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { idToText, intToText } from '@app/utilities/valueConvert'
import { useApplicantReport, useExportApplicantReport } from '../../hooks/useReports'
import type { ApplicantReportFilters, ApplicantReportRow } from '../../types/Report.types'
import {
  INITIAL_APPLICANT_REPORT_FILTERS, REPORT_PATHS, applicationStatusName, applicationStatusTone, instantText, toApplicantReportQuery, withinPageSize, yesNo,
} from '../../utils/reportUtils'
import {
  APPLICANT_REPORT_SORT_OPTIONS, DEFAULT_REPORT_SORT, REPORT_APPLICATION_STATUS_OPTIONS, REPORT_FILE_NAMES, REPORT_QUALIFIED_OPTIONS, applicantReportFilterError,
} from '../../validators/Report.validator'
import { ReportJobFilter } from './ReportJobFilter'

export interface ApplicantReportTabProps {
  /** The page title, the title of the export toast. */
  pageTitle: string
}

/**
 * The Applicant Report (PHASE.md JP9 B4, `Report/GetApplicantReport`): one row per application to the unit's jobs (no e-mail on screen); Job (searched on
 * the server), Status, Applied From / To, Not Qualified Only, the name search and the sort on the server; the Under 18 tag as on Applicants; Export To Excel
 * of the same filter (a minor is never named in the file, D9-10). Row action View Applicant.
 */
export function ApplicantReportTab({ pageTitle }: ApplicantReportTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const exportReport = useExportApplicantReport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<ApplicantReportFilters>(INITIAL_APPLICANT_REPORT_FILTERS)
  const filterError = applicantReportFilterError(filters)
  const query = toApplicantReportQuery(filters, state)
  const list = useApplicantReport(query, filterError === undefined)
  //#endregion

  //#region Handlers
  /** A filter change returns to the first page. */
  const changeFilter = (name: keyof ApplicantReportFilters, value: string) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const open = (row: ApplicantReportRow) => { void navigate(REPORT_PATHS.applicantDetails, { state: { id: row.applicationId } }) }

  const exportExcel = () => {
    exportReport.mutate(query, {
      onSuccess: (content) => { saveFile(content, REPORT_FILE_NAMES.applicant) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ApplicantReportRow>[]>(() => {
    const rowActions = (row: ApplicantReportRow): RowActionItem[] => [
      { key: 'view', id: 'menuItemReportViewApplicant', label: 'View Applicant', icon: <Icon as={Eye} />, onSelect: () => { void navigate(REPORT_PATHS.applicantDetails, { state: { id: row.applicationId } }) } },
    ]
    return [
      {
        id: 'applicantName',
        header: 'Applicant',
        accessorKey: 'applicantName',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text weight="semibold" breakWords>{row.original.applicantName}</Text>
            <Row gap={2} wrap>
              {row.original.isUnderAge ? <Badge tone="danger">Under 18</Badge> : null}
              {row.original.isNotQualified ? <Badge tone="warning">Not Qualified</Badge> : null}
            </Row>
          </Stack>
        ),
      },
      {
        id: 'jobTitle',
        header: 'Job',
        accessorKey: 'jobTitle',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text breakWords>{row.original.jobTitle}</Text>
            <Text tone="muted" breakWords>{row.original.hiringName}</Text>
          </Stack>
        ),
      },
      { id: 'appliedAt', header: 'Applied', accessorFn: (row) => instantText(row.appliedAt), enableSorting: false },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => applicationStatusName(row.status),
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Badge tone={applicationStatusTone(row.original.status)} dot>{applicationStatusName(row.original.status)}</Badge>
            <Text tone="muted">{instantText(row.original.statusChangedAt)}</Text>
          </Stack>
        ),
      },
      { id: 'firstViewedAt', header: 'Viewed', accessorFn: (row) => instantText(row.firstViewedAt), enableSorting: false },
      { id: 'interviewCount', header: 'Interviews', accessorFn: (row) => intToText(row.interviewCount), enableSorting: false, meta: { align: 'right' } },
      { id: 'nextInterviewAt', header: 'Next Interview', accessorFn: (row) => instantText(row.nextInterviewAt), enableSorting: false },
      { id: 'fromInvitation', header: 'Invited', accessorFn: (row) => yesNo(row.fromInvitation), enableSorting: false },
      actionsColumn<ApplicantReportRow>(rowActions, (row) => row.applicantName),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <DataTable
      level="secondary"
      id="tblApplicantReport"
      columns={columns}
      data={list.data?.items ?? []}
      getRowId={(row) => idToText(row.applicationId)}
      onRowClick={open}
      loading={list.isLoading || list.isFetching}
      error={list.error ? errorMessage(list.error) : null}
      onRetry={() => { void list.refetch() }}
      hidePrint
      columnMenu={false}
      toolbarActions={(
        <Button id="btnExportApplicantReport" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} loading={exportReport.isPending} disabled={filterError !== undefined} onClick={exportExcel}>
          Export To Excel
        </Button>
      )}
      filters={
        <>
          <ReportJobFilter id="filterApplicantReportJob" value={filters.jobId} onChange={(value) => { changeFilter('jobId', value) }} />
          <Select id="filterApplicantReportStatus" label="Status" placeholder="All" value={filters.status} onChange={(value) => { changeFilter('status', value ?? '') }} options={REPORT_APPLICATION_STATUS_OPTIONS} searchable={false} />
          <DatePicker
            id="dtpApplicantReportAppliedFrom"
            name="dtpApplicantReportAppliedFrom"
            label="Applied From"
            placeholder="Select applied from"
            format="MM/dd/yyyy"
            outputFormat="yyyy-MM-dd"
            maxDate={filters.appliedTo || undefined}
            value={filters.appliedFrom}
            onChange={(value) => { changeFilter('appliedFrom', value) }}
          />
          <DatePicker
            id="dtpApplicantReportAppliedTo"
            name="dtpApplicantReportAppliedTo"
            label="Applied To"
            placeholder="Select applied to"
            format="MM/dd/yyyy"
            outputFormat="yyyy-MM-dd"
            minDate={filters.appliedFrom || undefined}
            value={filters.appliedTo}
            error={filterError}
            onChange={(value) => { changeFilter('appliedTo', value) }}
          />
          <Select
            id="filterApplicantReportQualified"
            label="Qualification"
            placeholder="All"
            value={filters.notQualified}
            onChange={(value) => { changeFilter('notQualified', value ?? '') }}
            options={REPORT_QUALIFIED_OPTIONS}
            searchable={false}
          />
          <Select
            id="filterApplicantReportSort"
            label="Sort By"
            value={filters.sortBy}
            onChange={(value) => { changeFilter('sortBy', value ?? DEFAULT_REPORT_SORT) }}
            options={APPLICANT_REPORT_SORT_OPTIONS}
            searchable={false}
            clearable={false}
          />
        </>
      }
      emptyTitle="No Applications Found"
      emptyDescription="The applications to your hiring team's jobs that match the filters show here."
      server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
    />
  )
  //#endregion
}
