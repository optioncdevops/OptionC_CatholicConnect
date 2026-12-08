import { useState } from 'react'
import { ArrowLeft, Pencil, Search } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Row, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { JobCardTable, type JobCardDateColumn } from '../components/JobCardTable'
import { useJobAlert, useJobAlertJobs } from '../hooks/useJobAlerts'
import type { AlertJobCard } from '../types/JobAlert.types'
import { JOB_ALERT_PATHS, jobAlertIdFromState, toFindJobsStartState, toJobAlertJobsQuery, toJobAlertState } from '../utils/jobAlertUtils'
import { dateText } from '../utils/jobSearchUtils'
import { JOB_ALERT_HINTS } from '../validators/JobAlert.validator'

const PAGE_TITLE = 'Alert Jobs'

/** The Found On column of the list. */
const FOUND_COLUMN: JobCardDateColumn<AlertJobCard> = { id: 'sentAt', header: 'Found On', value: (row) => dateText(row.sentAt) }

/**
 * Alert Jobs (`/job-alert-jobs`, the alert id in `location.state`, Job Seekers only; PHASE.md JP6 A3): the jobs one alert has found that the seeker may see
 * now, newest found first, paged on the server (reading it marks the alert's notices read). Edit Alert opens Edit Job Alert (`/edit-job-alert`, the id in `location.state`); Show In Find Jobs opens Find
 * Jobs with the alert's search and filters (an alert sends at most 100 jobs a run; Find Jobs lists every match). Another account's alert answers 404.
 */
export default function JobAlertJobsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: locationState } = useLocation()
  const id = jobAlertIdFromState(locationState)
  const alert = useJobAlert(id)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error, refetch } = useJobAlertJobs(toJobAlertJobsQuery(id ?? 0, state), id !== undefined)
  //#endregion

  //#region Handlers
  const showInFindJobs = () => {
    if (!alert.data) return
    void navigate(JOB_ALERT_PATHS.find, { state: toFindJobsStartState(alert.data) })
  }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={JOB_ALERT_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2} wrap>
            <Button id="btnBackToJobAlerts" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(JOB_ALERT_PATHS.list) }}>Back To Job Alerts</Button>
            <Button id="btnEditJobAlert" variant="outline" startIcon={<Icon as={Pencil} />} disabled={!alert.data} onClick={() => { void navigate(JOB_ALERT_PATHS.edit, { state: toJobAlertState(id) }) }}>Edit Alert</Button>
            <Button id="btnShowInFindJobs" startIcon={<Icon as={Search} />} disabled={!alert.data} onClick={showInFindJobs}>Show In Find Jobs</Button>
          </Row>
        }
      />
      {alert.error ? <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(alert.error)}</Alert> : null}
      <Stack gap={1}>
        <Text id="txtAlertJobsName" weight="semibold" breakWords>{data?.alert.name ?? alert.data?.name ?? ''}</Text>
        <Text id="txtAlertJobsHint" tone="muted">{JOB_ALERT_HINTS.alertJobs}</Text>
      </Stack>
      <JobCardTable
        id="tblAlertJobs"
        pageTitle={PAGE_TITLE}
        rows={data?.page.items ?? []}
        total={data?.page.totalCount ?? 0}
        state={state}
        onStateChange={setState}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        dateColumn={FOUND_COLUMN}
        emptyTitle="No Jobs Found Yet"
        emptyDescription="New jobs that match this alert show here after its next run."
      />
    </Stack>
  )
  //#endregion
}
