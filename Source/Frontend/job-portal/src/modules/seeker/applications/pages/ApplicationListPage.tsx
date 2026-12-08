import { useMemo, useState } from 'react'
import { Briefcase, Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { PageHeader, Row, Stack, Text } from '@app/components/layout'
import { Badge, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useMyApplications } from '../hooks/useApplications'
import type { MyApplicationFilters, MyApplicationRow } from '../types/Application.types'
import {
  APPLICATION_PATHS, INITIAL_APPLICATION_FILTERS, applicationKindName, applicationRowId, applicationStatusName, applicationStatusTone, instantText, isJobPortalApplication, jobPagePath,
  toMyApplicationsQuery, withinPageSize,
} from '../utils/applicationUtils'
import { APPLICATION_STATUS_OPTIONS } from '../validators/Application.validator'

const PAGE_TITLE = 'My Applications'

/**
 * My Applications (`/applications`, Job Seekers only): one list of both kinds, newest first, paged on the server with a status filter: the applications
 * sent in Job Portal (status, "Viewed By Employer"; a click opens the detail) and the jobs on an employer's website marked "I applied" (a click opens the
 * job page). Applications stay readable after the job closes. JP5 (F7): the count of unread messages from the employer and an Interview Proposed tag.
 */
export default function ApplicationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState<MyApplicationFilters>(INITIAL_APPLICATION_FILTERS)
  const { data, isLoading, isFetching, error, refetch } = useMyApplications(toMyApplicationsQuery(filters, state))
  //#endregion

  //#region Functions
  const open = (row: MyApplicationRow) => {
    if (isJobPortalApplication(row)) void navigate(APPLICATION_PATHS.details, { state: { id: row.applicationId } })
    else void navigate(jobPagePath(row.jobId))
  }
  //#endregion

  //#region Handlers
  const changeStatus = (value: string | null) => {
    setFilters({ status: value ?? '' })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MyApplicationRow>[]>(() => {
    const rowActions = (row: MyApplicationRow): RowActionItem[] => [
      ...(isJobPortalApplication(row)
        ? [{ key: 'view', id: 'menuItemViewApplication', label: 'View Application', icon: <Icon as={Eye} />, onSelect: () => { void navigate(APPLICATION_PATHS.details, { state: { id: row.applicationId } }) } }]
        : []),
      { key: 'job', id: 'menuItemViewJob', label: 'View Job', icon: <Icon as={Briefcase} />, onSelect: () => { void navigate(jobPagePath(row.jobId)) } },
    ]
    return [
      {
        id: 'jobTitle',
        header: 'Job',
        accessorKey: 'jobTitle',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text weight="semibold" breakWords>{row.original.jobTitle}</Text>
            <Text tone="muted" breakWords>{row.original.hiringName}</Text>
          </Stack>
        ),
      },
      { id: 'kind', header: 'Applied', accessorFn: (row) => applicationKindName(row), enableSorting: false },
      {
        id: 'status',
        header: 'Status',
        accessorFn: (row) => applicationStatusName(row.status),
        enableSorting: false,
        cell: ({ row }) => (
          <Row gap={2} wrap>
            {isJobPortalApplication(row.original) ? <Badge tone={applicationStatusTone(row.original.status)} dot>{applicationStatusName(row.original.status)}</Badge> : <Text tone="subtle">-</Text>}
            {row.original.viewedByEmployer ? <Badge tone="info">Viewed By Employer</Badge> : null}
            {row.original.hasProposedInterview ? <Badge tone="warning">Interview Proposed</Badge> : null}
          </Row>
        ),
      },
      {
        id: 'unreadMessages',
        header: 'Unread Messages',
        accessorFn: (row) => intToText(row.unreadMessages),
        enableSorting: false,
        cell: ({ row }) => (row.original.unreadMessages > 0 ? <Badge tone="primary">{intToText(row.original.unreadMessages)}</Badge> : <Text tone="subtle">-</Text>),
      },
      { id: 'appliedAt', header: 'Applied On', accessorFn: (row) => instantText(row.appliedAt), enableSorting: false },
      actionsColumn<MyApplicationRow>(rowActions, (row) => row.jobTitle),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <DataTable
        id="tblMyApplications"
        columns={columns}
        data={data?.items ?? []}
        getRowId={applicationRowId}
        onRowClick={open}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        searchable={false}
        hidePrint
        columnMenu={false}
        filters={<Select id="filterApplicationStatus" label="Status" placeholder="All" value={filters.status} onChange={changeStatus} options={APPLICATION_STATUS_OPTIONS} searchable={false} />}
        emptyTitle="No Applications Yet"
        emptyDescription="The jobs you apply to show here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
      />
    </Stack>
  )
  //#endregion
}
