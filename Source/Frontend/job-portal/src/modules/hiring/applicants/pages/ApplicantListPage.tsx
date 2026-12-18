import { useMemo, useState, type ReactNode } from 'react'
import { CircleCheck, CircleX, ClipboardCheck, Eye, List, Send, Undo2 } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Tabs, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useApplicantCounts, useApplicantJobs, useApplicantList } from '../hooks/useApplicants'
import type { ApplicantFilters, ApplicantRow } from '../types/Applicant.types'
import {
  APPLICANT_PATHS, INITIAL_APPLICANT_FILTERS, applicantRowId, applicantStatusName, applicantStatusTone, idFromState, instantText, isWithdrawnRow, jobPickerOptions, openingsFilledText,
  statusTabs, toApplicantQuery, toJobPickerQuery, withinPageSize,
} from '../utils/applicantUtils'
import { APPLICANT_SORT_OPTIONS, DEFAULT_APPLICANT_SORT, HIRING_HINTS, QUALIFIED_FILTER_OPTIONS, VIEWED_FILTER_OPTIONS } from '../validators/Applicant.validator'

const PAGE_TITLE = 'Applicants'

/** The icon of each status tab button, by tab key (the Active tab, then the status values 1 to 5). */
const STATUS_ICONS: Record<string, ReactNode> = { active: <Icon as={List} />, '1': <Icon as={Send} />, '2': <Icon as={ClipboardCheck} />, '3': <Icon as={CircleCheck} />, '4': <Icon as={CircleX} />, '5': <Icon as={Undo2} /> }

/**
 * Applicants (`/applicants`, posters only; the job id may come in `location.state`, PHASE.md JP5 F1, D5-3): a job picker searched on the server, the job's
 * openings filled, the status tabs with their counts, and the job's applicants paged, searched by name, filtered (Not Qualified, Not Yet Viewed) and sorted
 * on the server. A row opens the applicant's details. A withdrawn applicant shows the name and the times only (D5-15).
 */
export default function ApplicantListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  //#endregion

  //#region States
  const [jobId, setJobId] = useState<number | undefined>(() => idFromState(routeState, 'jobId'))
  const [jobSearch, setJobSearch] = useState('')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<ApplicantFilters>(INITIAL_APPLICANT_FILTERS)
  const debouncedJobSearch = useDebounce(jobSearch, appConfig.searchDebounceMs)
  const jobs = useApplicantJobs(toJobPickerQuery(debouncedJobSearch))
  const counts = useApplicantCounts(jobId)
  const list = useApplicantList(jobId === undefined ? undefined : toApplicantQuery(jobId, filters, state))
  //#endregion

  //#region Functions
  const open = (row: ApplicantRow) => { void navigate(APPLICANT_PATHS.details, { state: { id: row.applicationId } }) }
  const jobOptions = useMemo(() => jobPickerOptions(jobs.data, counts.data), [jobs.data, counts.data])
  const tabs = useMemo(() => statusTabs(counts.data).map(({ badge, label, ...tab }) => ({ ...tab, icon: STATUS_ICONS[tab.key], label: <Row gap={2}>{label}<Badge tone="neutral">{badge}</Badge></Row> })), [counts.data])
  //#endregion

  //#region Handlers
  const changeJob = (value: string | null) => {
    setJobId(toPositiveInt(value ?? ''))
    setFilters(INITIAL_APPLICANT_FILTERS)
    setState(INITIAL_TABLE_STATE)
  }

  const changeFilter = (name: keyof ApplicantFilters, value: string) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ApplicantRow>[]>(() => {
    const rowActions = (row: ApplicantRow): RowActionItem[] => [
      { key: 'view', id: 'menuItemViewApplicant', label: 'View Applicant', icon: <Icon as={Eye} />, onSelect: () => { void navigate(APPLICANT_PATHS.details, { state: { id: row.applicationId } }) } },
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
            <Show when={row.original.headline}>
              <Text tone="muted" breakWords>{row.original.headline}</Text>
            </Show>
          </Stack>
        ),
      },
      { id: 'appliedAt', header: 'Applied', accessorFn: (row) => instantText(row.appliedAt), enableSorting: false },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => applicantStatusName(row.status),
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Row gap={2} wrap>
              <Badge tone={applicantStatusTone(row.original.status)} dot>{applicantStatusName(row.original.status)}</Badge>
              {row.original.isNotQualified ? <Badge tone="warning">Not Qualified</Badge> : null}
              {row.original.isUnderAge ? <Badge tone="danger">Under 18</Badge> : null}
              {!row.original.isViewed && !isWithdrawnRow(row.original) ? <Badge tone="primary">New</Badge> : null}
            </Row>
            <Show when={isWithdrawnRow(row.original) && row.original.statusChangedAt}>
              <Text tone="muted">{instantText(row.original.statusChangedAt)}</Text>
            </Show>
          </Stack>
        ),
      },
      {
        id: 'unreadMessages',
        header: 'Unread Messages',
        accessorFn: (row) => intToText(row.unreadMessages),
        enableSorting: false,
        cell: ({ row }) => (row.original.unreadMessages > 0 ? <Badge tone="info">{intToText(row.original.unreadMessages)}</Badge> : <Text tone="subtle">-</Text>),
      },
      { id: 'nextInterviewAt', header: 'Next Interview', accessorFn: (row) => instantText(row.nextInterviewAt), enableSorting: false },
      actionsColumn<ApplicantRow>(rowActions, (row) => row.applicantName),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <SecondaryCard id="cardApplicantJob" title="Job">
          <Stack gap={4}>
            <Select id="ddlApplicantJob" label="Job" placeholder="Select job" options={jobOptions} value={idToText(jobId)} onChange={changeJob} onSearch={setJobSearch} loading={jobs.isFetching} />
            {counts.isLoading ? <Skeleton height="md" /> : null}
            {counts.error ? <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(counts.error)}</Alert> : null}
            {counts.data ? (
              <Grid cols={3}>
                <Fact id="txtApplicantJobTitle" label="Job Title" value={counts.data.jobTitle} />
                <Fact id="txtApplicantJobOpenings" label="Openings Filled" value={openingsFilledText(counts.data)} />
              </Grid>
            ) : null}
            <Show when={jobId === undefined}>
              <Text tone="muted">{HIRING_HINTS.noJob}</Text>
            </Show>
          </Stack>
        </SecondaryCard>
        <Show when={jobId !== undefined && !counts.error}>
          <Tabs id="navApplicantStatus" items={tabs} value={filters.statusTab} onChange={(key) => { changeFilter('statusTab', key) }} />
          <DataTable
            level="secondary"
            id="tblApplicants"
            columns={columns}
            data={list.data?.items ?? []}
            getRowId={applicantRowId}
            onRowClick={open}
            loading={list.isLoading || list.isFetching}
            error={list.error ? errorMessage(list.error) : null}
            onRetry={() => { void list.refetch() }}
            hidePrint
            columnMenu={false}
            filters={
              <>
                <Select id="filterApplicantQualified" label="Qualification" placeholder="All" value={filters.notQualified} onChange={(value) => { changeFilter('notQualified', value ?? '') }} options={QUALIFIED_FILTER_OPTIONS} searchable={false} />
                <Select id="filterApplicantViewed" label="Viewed" placeholder="All" value={filters.notViewed} onChange={(value) => { changeFilter('notViewed', value ?? '') }} options={VIEWED_FILTER_OPTIONS} searchable={false} />
                <Select id="filterApplicantSort" label="Sort By" value={filters.sortBy} onChange={(value) => { changeFilter('sortBy', value ?? DEFAULT_APPLICANT_SORT) }} options={APPLICANT_SORT_OPTIONS} searchable={false} clearable={false} />
              </>
            }
            emptyTitle="No Applicants Found"
            emptyDescription="The applications to this job show here."
            server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
          />
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
