import { useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { EmployerFacts } from '../components/EmployerFacts'
import { JobCardTable } from '../components/JobCardTable'
import { useEmployer, useEmployerJobs } from '../hooks/useJobSearch'
import { JOB_SEARCH_PATHS, employerKeyFromState, toEmployerJobsQuery } from '../utils/jobSearchUtils'

const PAGE_TITLE = 'Employer'

/**
 * The Employer page (`/employer-details`, the unit in `location.state`, Job Seekers only): the unit's name, logo, website and About, and its jobs the seeker
 * may see (newest first, paged on the server). The API answers 404 "Employer not found." while the unit has no job the seeker may see; the page shows that
 * text unchanged.
 */
export default function EmployerPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const key = employerKeyFromState(routeState)
  const employer = useEmployer(key)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const jobs = useEmployerJobs(toEmployerJobsQuery(key ?? { unitKind: 0, unitId: 0 }, state), key !== undefined && employer.data !== undefined)
  //#endregion

  //#region Render
  if (key === undefined) return <Navigate to={JOB_SEARCH_PATHS.find} replace />
  if (employer.isLoading) return <PageSpinner />
  const back = <Button id="btnBackToJobs" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(-1) }}>Back</Button>
  if (employer.error || !employer.data) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(employer.error)}</Alert>
      </Stack>
    )
  }

  const detail = employer.data
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
      <PrimaryCard id="cardEmployer" title={detail.name}>
        <EmployerFacts idPrefix="EmployerPage" employer={detail} />
      </PrimaryCard>
      <JobCardTable
        id="tblEmployerJobs"
        pageTitle={PAGE_TITLE}
        rows={jobs.data?.items ?? []}
        total={jobs.data?.totalCount ?? 0}
        state={state}
        onStateChange={setState}
        loading={jobs.isLoading || jobs.isFetching}
        error={jobs.error ? errorMessage(jobs.error) : null}
        onRetry={() => { void jobs.refetch() }}
        emptyTitle="No Jobs Found"
        emptyDescription="This employer has no open job for you now."
      />
    </Stack>
  )
  //#endregion
}
