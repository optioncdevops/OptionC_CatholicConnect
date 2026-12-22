import { useMemo } from 'react'
import { Activity, Archive, Briefcase, CalendarClock, Eye, EyeOff, FilePen, Send, UserPlus, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard } from '@app/components/charts'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Row, Show, Stack, Text, MetricBar } from '@app/components/layout'
import { Alert, Badge, Icon, Skeleton } from '@app/components/ui'
import { Card, CardCell, CardGrid, CardLink } from '@app/components/workspace'
import { idToText, intToText } from '@app/utilities/valueConvert'
import { usePosterDashboard } from '../../hooks/useDashboard'
import type { ClosingSoonJob, PosterDashboardInterview } from '../../types/Dashboard.types'
import {
  DASHBOARD_PATHS, countText, dateText, instantText, interviewModeName, interviewStatusName, interviewStatusTone, isZero, posterApplicantChart,
} from '../../utils/dashboardUtils'
import { DASHBOARD_HINTS } from '../../validators/Dashboard.validator'
import { DashboardTile } from './DashboardTile'

interface PosterDashboardViewProps {
  pageTitle: string
}

/**
 * The poster dashboard (portal roles 2 to 4; PHASE.md JP9 B1, `Dashboard/GetPosterDashboard`): the unit's jobs by shown state, the applicants on the Open and
 * Scheduled jobs by status with Not Yet Viewed, the jobs closing in the next 7 days, the interviews of the next 7 days with the count that needs a new time,
 * the invitations and a link to Reports. Every figure is the unit's (the API reads it from the token); every tile links to its page.
 */
export function PosterDashboardView({ pageTitle }: PosterDashboardViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = usePosterDashboard(true)
  //#endregion

  //#region States
  const chart = useMemo(() => posterApplicantChart(data?.applicants), [data])
  const closingSoon = useMemo(() => data?.closingSoon ?? [], [data])
  const interviews = useMemo(() => data?.interviews.rows ?? [], [data])
  //#endregion

  //#region Columns
  const closingColumns = useMemo<ColumnDef<ClosingSoonJob>[]>(() => [
    actionsColumn<ClosingSoonJob>((row) => [
      { key: 'view', id: 'menuItemViewClosingJob', label: 'View Job', icon: <Icon as={Eye} />, onSelect: () => { void navigate(DASHBOARD_PATHS.jobDetails, { state: { id: row.jobId } }) } },
      { key: 'applicants', id: 'menuItemViewClosingJobApplicants', label: 'View Applicants', icon: <Icon as={Users} />, onSelect: () => { void navigate(DASHBOARD_PATHS.applicants, { state: { jobId: row.jobId } }) } },
    ], (row) => row.title),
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
    { id: 'closingDate', header: 'Closing Date', accessorFn: (row) => dateText(row.closingDate), enableSorting: false },
    { id: 'applicantCount', header: 'Applicants', accessorFn: (row) => intToText(row.applicantCount), enableSorting: false, meta: { align: 'right' } },
    {
      id: 'newCount',
      header: 'New',
      accessorFn: (row) => intToText(row.newCount),
      enableSorting: false,
      meta: { align: 'right' },
      cell: ({ row }) => (row.original.newCount > 0 ? <Badge tone="primary">{intToText(row.original.newCount)}</Badge> : <Text tone="subtle">0</Text>),
    },
  ], [navigate])

  const interviewColumns = useMemo<ColumnDef<PosterDashboardInterview>[]>(() => [
    actionsColumn<PosterDashboardInterview>((row) => [
      { key: 'view', id: 'menuItemViewInterviewApplicant', label: 'View Applicant', icon: <Icon as={Eye} />, onSelect: () => { void navigate(DASHBOARD_PATHS.applicantDetails, { state: { id: row.applicationId } }) } },
    ], (row) => row.applicantName),
    { id: 'startsAt', header: 'Starts', accessorFn: (row) => instantText(row.startsAt), enableSorting: false},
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
    { id: 'mode', header: 'Mode', accessorFn: (row) => interviewModeName(row.mode), enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => interviewStatusName(row.status),
      enableSorting: false,
      cell: ({ row }) => <Badge tone={interviewStatusTone(row.original.status)} dot>{interviewStatusName(row.original.status)}</Badge>,
    },
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <CardGrid>
        <Show
          when={data}
          fallback={<><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell></>}
        >
          <CardCell span="12">
            <MetricBar>
              <DashboardTile id="cardOpenJobs" tone="success" label="Open Jobs" value={countText(data?.jobs.open)} zero={isZero(data?.jobs.open)} to={DASHBOARD_PATHS.myJobs} icon={<Icon as={Briefcase} size="lg" />} />
              <DashboardTile id="cardScheduledJobs" tone="info" label="Scheduled" value={countText(data?.jobs.scheduled)} zero={isZero(data?.jobs.scheduled)} to={DASHBOARD_PATHS.myJobs} icon={<Icon as={CalendarClock} size="lg" />} />
              <DashboardTile id="cardDraftJobs" tone="warning" label="Drafts" value={countText(data?.jobs.draft)} zero={isZero(data?.jobs.draft)} to={DASHBOARD_PATHS.myJobs} icon={<Icon as={FilePen} size="lg" />} />
              <DashboardTile
                id="cardClosedJobs" tone="primary"
                label="Closed (Last 30 Days)"
                value={countText(data?.jobs.closedLast30Days)}
                zero={isZero(data?.jobs.closedLast30Days)}
                to={DASHBOARD_PATHS.myJobs}
                icon={<Icon as={Archive} size="lg" />}
              />
            </MetricBar>
          </CardCell>
        </Show>
        <CardCell span="7" stretch>
          <Show when={!isLoading} fallback={<Skeleton height="lg" />}>
            <BarChartCard title="Applicants On Open Jobs" description={DASHBOARD_HINTS.applicantsOnOpenJobs} data={chart} emptyTitle="No Applicants Yet" />
          </Show>
        </CardCell>
        <CardCell span="5" stretch>
          <Show when={!isLoading} fallback={<Skeleton height="lg" />}>
            <MetricBar>
              <CardCell span="12">
                <MetricBar>
                  <DashboardTile
                    id="cardApplicantsTotal" tone="primary"
                    label="Applicants On Open Jobs"
                    value={countText(data?.applicants.total)}
                    zero={isZero(data?.applicants.total)}
                    to={DASHBOARD_PATHS.applicants}
                    linkText="View Applicants"
                    icon={<Icon as={Users} size="lg" />}
                  />
                  <DashboardTile
                    id="cardApplicantsNotViewed" tone="warning"
                    label="Not Yet Viewed"
                    value={countText(data?.applicants.notViewed)}
                    zero={isZero(data?.applicants.notViewed)}
                    to={DASHBOARD_PATHS.applicants}
                    linkText="View Applicants"
                    icon={<Icon as={EyeOff} size="lg" />}
                  />
                </MetricBar>
              </CardCell>
            </MetricBar>
          </Show>
        </CardCell>
        <CardCell span="12">
          <Card
            id="cardClosingSoon"
            title="Closing Soon"
            description={DASHBOARD_HINTS.closingSoon}
            actions={<CardLink id="lnkClosingSoonMyJobs" to={DASHBOARD_PATHS.myJobs} arrow description="View all jobs">My Jobs</CardLink>}
          >
            <DataTable
              id="tblClosingSoon"
              level="secondary"
              columns={closingColumns}
              data={closingSoon}
              getRowId={(row) => idToText(row.jobId)}
              onRowClick={(row) => { void navigate(DASHBOARD_PATHS.jobDetails, { state: { id: row.jobId } }) }}
              loading={isLoading || isFetching}
              searchable={false}
              columnMenu={false}
              hidePrint
              emptyTitle="No Jobs Close In The Next 7 Days"
            />
          </Card>
        </CardCell>
        <CardCell span="12">
          <Card
            id="cardInterviewsThisWeek"
            title="Interviews This Week"
            description={DASHBOARD_HINTS.interviewsThisWeek}
            actions={(
              <Row gap={2} wrap>
                <Badge tone="info">{`Interviews: ${countText(data?.interviews.count)}`}</Badge>
                <Badge tone={isZero(data?.interviews.needNewTimeCount) ? 'neutral' : 'warning'}>{`Needs A New Time: ${countText(data?.interviews.needNewTimeCount)}`}</Badge>
                <CardLink id="lnkInterviewsApplicants" to={DASHBOARD_PATHS.applicants} arrow description="View all applicants">Applicants</CardLink>
              </Row>
            )}
          >
            <DataTable
              id="tblInterviewsThisWeek"
              level="secondary"
              columns={interviewColumns}
              data={interviews}
              getRowId={(row) => idToText(row.interviewId)}
              onRowClick={(row) => { void navigate(DASHBOARD_PATHS.applicantDetails, { state: { id: row.applicationId } }) }}
              loading={isLoading || isFetching}
              searchable={false}
              columnMenu={false}
              hidePrint
              emptyTitle="No Interviews In The Next 7 Days"
            />
          </Card>
        </CardCell>
        <Show when={data}>
          <CardCell span="12">
            <MetricBar>
              <DashboardTile
                id="cardInvitationsPending" tone="info"
                label="Pending Invitations"
                value={countText(data?.invitations.pending)}
                zero={isZero(data?.invitations.pending)}
                to={DASHBOARD_PATHS.sentInvitations}
                icon={<Icon as={Send} size="lg" />}
              />
              <DashboardTile
                id="cardInvitationsApplied" tone="success"
                label="Applied (Last 30 Days)"
                value={countText(data?.invitations.appliedLast30Days)}
                zero={isZero(data?.invitations.appliedLast30Days)}
                hint="From Invitations"
                to={DASHBOARD_PATHS.sentInvitations}
                icon={<Icon as={UserPlus} size="lg" />}
              />
            </MetricBar>
          </CardCell>
          <CardCell span="4" stretch>
            <Card id="cardReports" title="Reports" description={DASHBOARD_HINTS.reports} icon={<Icon as={Activity} />}>
              <CardLink id="lnkReports" to={DASHBOARD_PATHS.reports} arrow primary description="Open Reports">Open Reports</CardLink>
            </Card>
          </CardCell>
        </Show>
      </CardGrid>
    </Stack>
  )
  //#endregion
}
