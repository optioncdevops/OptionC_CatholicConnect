import { useMemo } from 'react'
import { ArrowLeft, ClipboardList } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { CardLink } from '@app/components/workspace'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard, ProgressBar } from '@app/components/ui'
import { useApplyForm } from '../hooks/useApplications'
import { APPLICATION_PATHS, completenessTone, idFromState, jobPagePath, missingItemLabels } from '../utils/applicationUtils'
import { APPLY_HINTS } from '../validators/Application.validator'
import { ApplyFormSection } from './partials/ApplyFormSection'

const PAGE_TITLE = 'Apply'

/**
 * Apply (`/apply-job`, the job id in `location.state`, Job Seekers only): Easy Apply for a job that takes applications in Job Portal. Shows the job, the
 * profile completeness (the employer sees a snapshot of the profile), then the form. A job out of reach (404) or already applied to (409) shows the API's
 * message unchanged with a link to My Applications. After a successful apply the application detail opens.
 */
export default function ApplyPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const jobId = idFromState(state, 'jobId')
  const form = useApplyForm(jobId)
  //#endregion

  //#region Functions
  const missing = useMemo(() => missingItemLabels(form.data?.completeness.missing ?? []), [form.data])
  //#endregion

  //#region Render
  if (jobId === undefined) return <Navigate to={APPLICATION_PATHS.list} replace />
  if (form.isLoading) return <PageSpinner />
  const back = <Button id="btnBackToJob" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(jobPagePath(jobId)) }}>Back To Job</Button>
  if (form.error || !form.data) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="warning" title={PAGE_TITLE}>
          <Stack gap={3}>
            <Text>{errorMessage(form.error)}</Text>
            <Row>
              <Button id="btnViewMyApplications" variant="outline" startIcon={<Icon as={ClipboardList} />} onClick={() => { void navigate(APPLICATION_PATHS.list) }}>My Applications</Button>
            </Row>
          </Stack>
        </Alert>
      </Stack>
    )
  }

  const data = form.data
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
      <PrimaryCard id="cardApplyJob" title={data.jobTitle} description={data.hiringName}>
        <Stack gap={4}>
          <Grid cols={2}>
            <Fact id="txtApplyJobTitle" label="Job" value={data.jobTitle} />
            <Fact id="txtApplyHiringName" label="Hiring For" value={data.hiringName} />
          </Grid>
          <ProgressBar value={data.completeness.percent} label="Profile Complete" tone={completenessTone(data.completeness.percent)} showValue />
          <Alert id="txtApplyCompletenessHint" tone="info">{APPLY_HINTS.completeness}</Alert>
          <Show when={missing.length > 0}>
            <Row gap={2} wrap>
              {missing.map((label) => <Badge key={label} tone="warning">{label}</Badge>)}
            </Row>
          </Show>
          <CardLink id="lnkApplyMyProfile" to={APPLICATION_PATHS.profile} arrow>My Profile</CardLink>
        </Stack>
      </PrimaryCard>
      <ApplyFormSection form={data} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
