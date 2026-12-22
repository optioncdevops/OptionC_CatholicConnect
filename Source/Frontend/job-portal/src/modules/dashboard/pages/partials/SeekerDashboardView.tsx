import { useMemo } from 'react'
import { BellRing, CalendarCheck, ClipboardCheck, Eye, Handshake, IdCard, MapPin } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard } from '@app/components/charts'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Row, Show, Stack, Text, MetricBar } from '@app/components/layout'
import { Alert, Badge, Button, Icon, ProgressBar, Skeleton } from '@app/components/ui'
import { Card, CardCell, CardGrid, CardLink } from '@app/components/workspace'
import { idToText } from '@app/utilities/valueConvert'
import { useDashboardJobsForYou, useSeekerDashboard } from '../../hooks/useDashboard'
import type { DashboardJobCard, SeekerDashboardInterview } from '../../types/Dashboard.types'
import {
  DASHBOARD_PATHS, completenessTone, countText, dateText, idPart, instantText, interviewModeName, interviewStatusName, interviewStatusTone, isZero, jobPagePath, jobsForYouCountText,
  missingProfileItems, seekerApplicationChart,
} from '../../utils/dashboardUtils'
import { DASHBOARD_HINTS } from '../../validators/Dashboard.validator'
import { DashboardTile } from './DashboardTile'

interface SeekerDashboardViewProps {
  pageTitle: string
}

/**
 * The seeker dashboard (portal role 1; PHASE.md JP9 B2): `Dashboard/GetSeekerDashboard` and `JobSearch/GetJobsForYou` (page 1, size 5, D9-6) read in parallel.
 * The profile completeness with the missing items as links, the first Jobs For You with See All, New Alert Jobs, Pending Invitations, Waiting For Your Answer,
 * the applications by status, the interviews of the next 7 days and, for an adult only, Open To Work. Every tile links to its page.
 */
export function SeekerDashboardView({ pageTitle }: SeekerDashboardViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useSeekerDashboard(true)
  const jobs = useDashboardJobsForYou(true)
  //#endregion

  //#region States
  const chart = useMemo(() => seekerApplicationChart(data?.applications), [data])
  const missing = useMemo(() => missingProfileItems(data?.completeness.missing), [data])
  const interviews = useMemo(() => data?.interviews.rows ?? [], [data])
  const jobRows = useMemo(() => jobs.data?.page.items ?? [], [jobs.data])
  const noSignals = jobs.data?.hasSignals === false
  const percent = data?.completeness.percent ?? 0
  //#endregion

  //#region Columns
  const jobColumns = useMemo<ColumnDef<DashboardJobCard>[]>(() => [
    actionsColumn<DashboardJobCard>((row) => [
      { key: 'view', id: 'menuItemViewJobForYou', label: 'View Job', icon: <Icon as={Eye} />, onSelect: () => { void navigate(jobPagePath(row.id)) } },
    ], (row) => row.title),
    {
      id: 'title',
      header: 'Job',
      accessorKey: 'title',
      enableSorting: false,
      cell: ({ row }) => (
        <Stack gap={1}>
          <Row gap={2} wrap>
            <Text weight="semibold" breakWords>{row.original.title}</Text>
            {row.original.hasApplied ? <Badge tone="success" dot>Applied</Badge> : null}
          </Row>
          <Text tone="muted" breakWords>{row.original.hiringName}</Text>
        </Stack>
      ),
    },
    { id: 'location', header: 'Location', accessorKey: 'location', enableSorting: false },
    { id: 'closingDate', header: 'Closing Date', accessorFn: (row) => dateText(row.closingDate), enableSorting: false },
  ], [navigate])

  const interviewColumns = useMemo<ColumnDef<SeekerDashboardInterview>[]>(() => [
    actionsColumn<SeekerDashboardInterview>((row) => [
      { key: 'view', id: 'menuItemViewInterviewApplication', label: 'View Application', icon: <Icon as={Eye} />, onSelect: () => { void navigate(DASHBOARD_PATHS.applicationDetails, { state: { id: row.applicationId } }) } },
    ], (row) => row.jobTitle),
    { id: 'jobTitle', header: 'Job', accessorKey: 'jobTitle', enableSorting: false, cell: ({ row }) => <Text weight="semibold" breakWords>{row.original.jobTitle}</Text> },
    { id: 'hiringName', header: 'Employer', accessorKey: 'hiringName', enableSorting: false, cell: ({ row }) => <Text breakWords>{row.original.hiringName}</Text> },
    { id: 'startsAt', header: 'Starts', accessorFn: (row) => instantText(row.startsAt), enableSorting: false },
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
        <Show when={data} fallback={<><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell></>}>
          <CardCell span="12">
            <MetricBar>
              <DashboardTile id="cardNewAlertJobs" tone="info" label="New Alert Jobs" value={countText(data?.newAlertJobs)} zero={isZero(data?.newAlertJobs)} to={DASHBOARD_PATHS.jobAlerts} icon={<Icon as={BellRing} size="lg" />} />
              <DashboardTile
                id="cardPendingInvitations" tone="primary"
                label="Pending Invitations"
                value={countText(data?.invitationsPending)}
                zero={isZero(data?.invitationsPending)}
                to={DASHBOARD_PATHS.invitations}
                icon={<Icon as={Handshake} size="lg" />}
              />
              <DashboardTile
                id="cardWaitingForYourAnswer" tone="warning"
                label="Waiting For Your Answer"
                value={countText(data?.interviews.awaitingAnswerCount)}
                zero={isZero(data?.interviews.awaitingAnswerCount)}
                hint="Interviews"
                to={DASHBOARD_PATHS.applications}
                icon={<Icon as={CalendarCheck} size="lg" />}
              />
              <DashboardTile
                id="cardMyApplications" tone="success"
                label="My Applications"
                value={countText(data?.applications.total)}
                zero={isZero(data?.applications.total)}
                to={DASHBOARD_PATHS.applications}
                icon={<Icon as={ClipboardCheck} size="lg" />}
              />
            </MetricBar>
          </CardCell>
        </Show>
        <CardCell span="5" stretch>
          <Card id="cardProfileCompleteness" title="Profile Completeness" icon={<Icon as={IdCard} />} actions={<CardLink id="lnkProfileCompleteness" to={DASHBOARD_PATHS.profile} arrow description="Open My Profile">My Profile</CardLink>}>
            <Show when={!isLoading} fallback={<Skeleton height="md" />}>
              <Stack gap={3}>
                <ProgressBar value={percent} label="Complete" tone={completenessTone(percent)} showValue />
                <Show when={missing.length > 0} fallback={<Text id="txtProfileComplete" tone="success">{DASHBOARD_HINTS.profileComplete}</Text>}>
                  <Stack gap={1}>
                    <Text id="txtProfileMissing" tone="muted">{DASHBOARD_HINTS.profileMissing}</Text>
                    <Row gap={4} wrap>
                      {missing.map((item) => <CardLink key={item.code} id={`lnkMissing${idPart(item.code)}`} to={item.to}>{item.label}</CardLink>)}
                    </Row>
                  </Stack>
                </Show>
              </Stack>
            </Show>
          </Card>
        </CardCell>
        <CardCell span="7" stretch>
          <Card
            id="cardJobsForYou"
            title="Jobs For You"
            description={jobs.data ? jobsForYouCountText(jobs.data.page.totalCount) : undefined}
            actions={<CardLink id="lnkSeeAllJobsForYou" to={DASHBOARD_PATHS.jobsForYou} arrow description="See all jobs for you">See All</CardLink>}
          >
            <Show when={!jobs.error} fallback={<Alert tone="danger" title={pageTitle}>{errorMessage(jobs.error)}</Alert>}>
              <Show
                when={!noSignals}
                fallback={(
                  <Alert tone="info" title="Tell Us What You Are Looking For">
                    <Stack gap={3}>
                      <Text>{DASHBOARD_HINTS.noSignals}</Text>
                      <Row gap={2} wrap>
                        <Button id="btnGoToMyProfile" variant="outline" startIcon={<Icon as={IdCard} />} onClick={() => { void navigate(DASHBOARD_PATHS.profile) }}>Go To My Profile</Button>
                        <Button id="btnGoToJobPreferences" variant="outline" startIcon={<Icon as={MapPin} />} onClick={() => { void navigate(DASHBOARD_PATHS.preferences) }}>Go To Job Preferences</Button>
                      </Row>
                    </Stack>
                  </Alert>
                )}
              >
                <DataTable
                  id="tblDashboardJobsForYou"
                  level="secondary"
                  columns={jobColumns}
                  data={jobRows}
                  getRowId={(row) => idToText(row.id)}
                  onRowClick={(row) => { void navigate(jobPagePath(row.id)) }}
                  loading={jobs.isLoading || jobs.isFetching}
                  searchable={false}
                  columnMenu={false}
                  hidePrint
                  emptyTitle="No Jobs For You Yet"
                />
              </Show>
            </Show>
          </Card>
        </CardCell>
        <CardCell span={data?.isAdult ? "7" : "12"} stretch>
          <Show when={!isLoading} fallback={<Skeleton height="lg" />}>
            <BarChartCard title="My Applications" data={chart} emptyTitle="No Applications Yet" />
          </Show>
        </CardCell>
        <Show when={data?.isAdult}>
          <CardCell span="5" stretch>
            <Card
              id="cardOpenToWork"
              title="Open To Work"
              description={data?.openToWork ? DASHBOARD_HINTS.openToWorkOn : DASHBOARD_HINTS.openToWorkOff}
              actions={<CardLink id="lnkOpenToWork" to={DASHBOARD_PATHS.preferences} arrow description="Open Job Preferences">Job Preferences</CardLink>}
            >
              <Badge tone={data?.openToWork ? 'success' : 'neutral'} dot>{data?.openToWork ? 'On' : 'Off'}</Badge>
            </Card>
          </CardCell>
        </Show>
        <CardCell span="12">
          <Card
            id="cardSeekerInterviewsThisWeek"
            title="Interviews This Week"
            description={DASHBOARD_HINTS.interviewsThisWeek}
            actions={<CardLink id="lnkSeekerInterviewsApplications" to={DASHBOARD_PATHS.applications} arrow description="View my applications">My Applications</CardLink>}
          >
            <DataTable
              id="tblSeekerInterviewsThisWeek"
              level="secondary"
              columns={interviewColumns}
              data={interviews}
              getRowId={(row) => idToText(row.interviewId)}
              onRowClick={(row) => { void navigate(DASHBOARD_PATHS.applicationDetails, { state: { id: row.applicationId } }) }}
              loading={isLoading || isFetching}
              searchable={false}
              columnMenu={false}
              hidePrint
              emptyTitle="No Interviews In The Next 7 Days"
            />
          </Card>
        </CardCell>
      </CardGrid>
    </Stack>
  )
  //#endregion
}
