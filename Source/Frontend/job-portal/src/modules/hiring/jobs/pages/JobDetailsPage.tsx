import { useState } from 'react'
import { ArrowLeft, Ban, Copy, FileDown, Pencil, RotateCcw, Send, Trash2, Users } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard, Skeleton } from '@app/components/ui'
import { CardCell, CardGrid, KpiCard } from '@app/components/workspace'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { idToText, intToText } from '@app/utilities/valueConvert'
import { ApplicationFormView } from '../components/ApplicationFormView'
import { JobAudienceView } from '../components/JobAudienceView'
import { JobPicture } from '../components/JobPicture'
import { JobPublishModal, type JobPublishTarget } from '../components/JobPublishModal'
import { JobReadView } from '../components/JobReadView'
import { JobReopenModal } from '../components/JobReopenModal'
import { useCloseJob, useDeleteJob, useDuplicateJob, useJob, useJobApplicantCounts, useJobApplicationForm, useJobAudience, useJobFileDownload } from '../hooks/useJobs'
import {
  JOB_PATHS, activeApplicantCountText, jobActions, jobDescriptionFileName, jobIdFromState, jobStateName, jobStateTone, jobStepIndex, toAudienceFormValues, toAudienceView, toJobViewFromDetail,
} from '../utils/jobUtils'
import { JOB_APPLY_METHOD, JOB_STATE } from '../validators/Job.validator'

const PAGE_TITLE = 'Job Details'

/** A question the page asks before an action. */
type PendingConfirm = 'close' | 'delete' | null

/**
 * Job Details (`/job-details`, the id in `location.state`, posters only): one job read only, as a seeker will see it (cover photo or employer logo, overview,
 * description, requirements, how to apply, the application form, who can see it), with its state, who posted it, its dates, the count of active applicants
 * and View Applicants (JP5: Applicants with the job id in state), the job-description download and the actions its state allows.
 */
export default function JobDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = jobIdFromState(state)
  const job = useJob(id)
  const applicationForm = useJobApplicationForm(id)
  const audience = useJobAudience(id)
  const applicantCounts = useJobApplicantCounts(id)
  const close = useCloseJob()
  const duplicate = useDuplicateJob()
  const remove = useDeleteJob()
  const { mutate: openFile, isPending: opening } = useJobFileDownload()
  //#endregion

  //#region States
  const [toPublish, setToPublish] = useState<JobPublishTarget | null>(null)
  const [toReopen, setToReopen] = useState<JobPublishTarget | null>(null)
  const [pending, setPending] = useState<PendingConfirm>(null)
  //#endregion

  //#region Handlers
  const confirm = () => {
    if (!job.data || pending === null) return
    if (pending === 'close') {
      close.mutate(job.data.id, {
        onSuccess: (result) => { notify.result(PAGE_TITLE, result); setPending(null) },
        onError: (e) => { notify.failure(PAGE_TITLE, e); setPending(null) },
      })
      return
    }
    remove.mutate(job.data.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setPending(null); void navigate(JOB_PATHS.list) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setPending(null) },
    })
  }

  const duplicateJob = () => {
    if (!job.data) return
    duplicate.mutate(job.data.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        if (typeof result.data === 'number') void navigate(JOB_PATHS.edit, { state: { id: result.data } })
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const download = () => {
    if (!job.data) return
    const title = jobDescriptionFileName(job.data)
    openFile(job.data.id, {
      onSuccess: (content) => { saveFile(content, title) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={JOB_PATHS.list} replace />
  if (job.isLoading) return <PageSpinner />
  if (job.error || !job.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(job.error)}</Alert>

  const detail = job.data
  const allowed = jobActions(detail.state)
  const target = { id: detail.id, title: detail.title }
  const audienceValues = audience.data ? toAudienceFormValues(audience.data) : undefined
  // A Publish refused with 422 (no audience, places no longer allowed) offers the Who Can See It step of Edit Job.
  const openAudienceStep = allowed.edit
    ? () => { setToPublish(null); void navigate(JOB_PATHS.edit, { state: { id: detail.id, step: jobStepIndex('audience') } }) }
    : undefined
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2} wrap>
            <Show when={allowed.edit}>
              <Button id="btnEditJob" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(JOB_PATHS.edit, { state: { id: detail.id } }) }}>Edit</Button>
            </Show>
            <Show when={allowed.publish}>
              <Button id="btnPublishJob" variant="success" startIcon={<Icon as={Send} />} onClick={() => { setToPublish(target) }}>Publish</Button>
            </Show>
            <Show when={allowed.close}>
              <Button id="btnCloseJob" variant="outline" startIcon={<Icon as={Ban} />} onClick={() => { setPending('close') }}>Close</Button>
            </Show>
            <Show when={allowed.reopen}>
              <Button id="btnReopenJob" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={() => { setToReopen(target) }}>Reopen</Button>
            </Show>
            <Button id="btnViewApplicants" variant="outline" startIcon={<Icon as={Users} />} onClick={() => { void navigate(JOB_PATHS.applicants, { state: { jobId: detail.id } }) }}>View Applicants</Button>
            <Button id="btnDuplicateJob" variant="outline" startIcon={<Icon as={Copy} />} loading={duplicate.isPending} onClick={duplicateJob}>Duplicate</Button>
            <Show when={allowed.remove}>
              <Button id="btnDeleteJob" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { setPending('delete') }}>Delete</Button>
            </Show>
            <Button id="btnBackToJobs" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(JOB_PATHS.list) }}>Back</Button>
          </Row>
        }
      />
      <JobPicture jobId={detail.id} title={detail.title} hasCover={detail.hasCover} hasEmployerLogo={detail.hasEmployerLogo} />
      <PagePanel>
        <SecondaryCard
          id="cardJobSummary"
          title={detail.title}
          description={detail.hiringName}
          actions={<Badge tone={jobStateTone(detail.state)} dot>{jobStateName(detail.state)}</Badge>}
          footer={
            <Show when={detail.descriptionFileTitle}>
              <Button id="btnDownloadJobDescription" variant="outline" startIcon={<Icon as={FileDown} />} loading={opening} onClick={download}>Download Job Description</Button>
            </Show>
          }
        >
          <CardGrid>
            <CardCell span="5" stretch>
              <KpiCard id="crdJobApplicants" label="Applicants" value={activeApplicantCountText(applicantCounts.data)} icon={<Icon as={Users} size="lg" />} tone="info" />
            </CardCell>
            <CardCell span="7">
              <Grid cols={3}>
                <Fact id="txtJobPostedBy" label="Posted By" value={detail.postedByName} />
                <Fact id="txtJobCreatedAt" label="Created" value={formatUtcDateTime(detail.createdAt)} />
                <Fact id="txtJobPublishAt" label={detail.state === JOB_STATE.scheduled ? 'Publishes On' : 'Published'} value={detail.publishAt ? formatUtcDateTime(detail.publishAt) : ''} />
                <Fact id="txtJobUpdatedAt" label="Last Changed" value={detail.updatedAt ? formatUtcDateTime(detail.updatedAt) : ''} />
                <Show when={detail.closedAt}>
                  <Fact id="txtJobClosedAt" label="Closed" value={formatUtcDateTime(detail.closedAt)} />
                </Show>
                <Show when={idToText(detail.applyMethod) === JOB_APPLY_METHOD.externalLink}>
                  <Fact id="txtJobExternalClicks" label="Link Opened" value={intToText(detail.externalClickCount)} />
                </Show>
                <Show when={detail.descriptionFileTitle}>
                  <Fact id="txtJobDescriptionFile" label="Job Description File" value={detail.descriptionFileTitle} />
                </Show>
              </Grid>
            </CardCell>
          </CardGrid>
        </SecondaryCard>
        <JobReadView idPrefix="jobDetails" view={toJobViewFromDetail(detail)} level="secondary" />
        <Show when={idToText(detail.applyMethod) === JOB_APPLY_METHOD.jobPortal}>
          {applicationForm.isLoading ? <Skeleton height="lg" /> : null}
          {applicationForm.error ? <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(applicationForm.error)}</Alert> : null}
          {applicationForm.data ? <ApplicationFormView idPrefix="jobDetails" level="secondary" questions={applicationForm.data.questions} locked={applicationForm.data.isLocked} /> : null}
        </Show>
        {audience.isLoading ? <Skeleton height="lg" /> : null}
        {audience.error ? <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(audience.error)}</Alert> : null}
        {audienceValues ? <JobAudienceView idPrefix="jobDetails" level="secondary" view={toAudienceView(audienceValues)} /> : null}
      </PagePanel>
      <JobPublishModal job={toPublish} pageTitle={PAGE_TITLE} onClose={() => { setToPublish(null) }} onAudience={openAudienceStep} />
      <JobReopenModal job={toReopen} pageTitle={PAGE_TITLE} onClose={() => { setToReopen(null) }} />
      <ConfirmDialog
        id="dlgConfirmJobAction"
        open={pending !== null}
        title={pending === 'delete' ? 'Delete Job' : 'Close Job'}
        message={pending === 'delete' ? 'Are you sure to delete this job? This cannot be undone.' : 'Are you sure to close this job? It will no longer take applications. You can reopen it later.'}
        confirmLabel={pending === 'delete' ? 'Delete' : 'Close Job'}
        tone={pending === 'delete' ? 'danger' : 'warning'}
        loading={close.isPending || remove.isPending}
        onConfirm={confirm}
        onCancel={() => { setPending(null) }}
      />
    </Stack>
  )
  //#endregion
}
