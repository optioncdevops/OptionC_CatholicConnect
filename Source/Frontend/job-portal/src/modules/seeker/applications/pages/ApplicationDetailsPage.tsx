import { useMemo, useState } from 'react'
import { ArrowLeft, Briefcase, Check, Undo2 } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { RowList, type RowListItem } from '@app/components/workspace'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useAcceptInterview, useMyApplication, useWithdrawApplication } from '../hooks/useApplications'
import type { SeekerInterviewView } from '../types/Application.types'
import {
  APPLICATION_PATHS, applicationStatusName, applicationStatusTone, idFromState, instantText, jobPagePath, toAnswerViews,
} from '../utils/applicationUtils'
import { APPLY_HINTS, HIRING_HINTS } from '../validators/Application.validator'
import { ApplicationInterviews } from './partials/ApplicationInterviews'
import { AskAnotherTimeModal } from './partials/AskAnotherTimeModal'
import { MessageThread } from './partials/MessageThread'

const PAGE_TITLE = 'Application Details'

/**
 * The application detail (`/application-details`, the id in `location.state`, Job Seekers only): the job, the status with "Viewed By Employer", the history
 * of status changes, the résumé sent, the cover letter and the answers, and Withdraw (asks first) while the API allows it (`canWithdraw`: Applied or
 * Shortlisted). Another account's application shows the API's 404 text. JP5 (F7): the messages with the employer (Show Older, Send; read only once
 * withdrawn) and the interviews the employer proposed, each with Accept (asks first) and Ask For Another Time (a note) while it can be answered.
 */
export default function ApplicationDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = idFromState(state, 'id')
  const application = useMyApplication(id)
  const withdraw = useWithdrawApplication()
  const accept = useAcceptInterview()
  //#endregion

  //#region States
  const [confirming, setConfirming] = useState(false)
  const [toAccept, setToAccept] = useState<SeekerInterviewView | null>(null)
  const [toAskAnotherTime, setToAskAnotherTime] = useState<SeekerInterviewView | null>(null)
  //#endregion

  //#region Functions
  const history = useMemo<RowListItem[]>(
    () => (application.data?.history ?? []).map((item, index) => ({
      id: String(index + 1),
      primary: applicationStatusName(item.status),
      secondary: instantText(item.at),
    })),
    [application.data],
  )
  const answers = useMemo(() => toAnswerViews(application.data?.answers ?? []), [application.data])
  //#endregion

  //#region Handlers
  const confirmWithdraw = () => {
    if (!application.data) return
    withdraw.mutate(application.data.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setConfirming(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirming(false) },
    })
  }

  const confirmAccept = () => {
    if (!toAccept) return
    accept.mutate(toAccept.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToAccept(null) },
      // A 409 (the interview can no longer be answered) shows the API's message; the page reads the application again (the mutation refreshes).
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToAccept(null) },
    })
  }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={APPLICATION_PATHS.list} replace />
  if (application.isLoading) return <PageSpinner />
  const back = <Button id="btnBackToApplications" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(APPLICATION_PATHS.list) }}>Back</Button>
  if (application.error || !application.data) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(application.error)}</Alert>
      </Stack>
    )
  }

  const detail = application.data
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2} wrap>
            <Show when={detail.canWithdraw}>
              <Button id="btnWithdrawApplication" variant="danger" startIcon={<Icon as={Undo2} />} onClick={() => { setConfirming(true) }}>Withdraw</Button>
            </Show>
            <Button id="btnViewJob" variant="outline" startIcon={<Icon as={Briefcase} />} onClick={() => { void navigate(jobPagePath(detail.jobId)) }}>View Job</Button>
            {back}
          </Row>
        }
      />
      <PagePanel>
        <SecondaryCard
          id="cardApplicationSummary"
          title={detail.jobTitle}
          description={detail.hiringName}
          actions={
            <Row gap={2} wrap>
              <Badge tone={applicationStatusTone(detail.status)} dot>{applicationStatusName(detail.status)}</Badge>
              {detail.viewedByEmployer ? <Badge tone="info">Viewed By Employer</Badge> : null}
              {detail.unreadMessages > 0 ? <Badge tone="primary">New Messages</Badge> : null}
            </Row>
          }
        >
          <Grid cols={3}>
            <Fact id="txtApplicationAppliedAt" label="Applied On" value={instantText(detail.appliedAt)} />
            <Fact id="txtApplicationResume" label="Résumé" value={detail.resumeName ?? ''} />
            <Fact id="txtApplicationStatus" label="Status" value={applicationStatusName(detail.status)} />
          </Grid>
        </SecondaryCard>
        <SecondaryCard id="cardApplicationHistory" title="History">
          <Show when={history.length > 0} fallback={<Text tone="subtle">-</Text>}>
            <RowList id="rowApplicationHistory" items={history} />
          </Show>
        </SecondaryCard>
        <Show when={detail.coverLetter}>
          <SecondaryCard id="cardApplicationCoverLetter" title="Cover Letter">
            <Fact id="txtApplicationCoverLetter" label="Cover Letter" value={detail.coverLetter ?? ''} multiline />
          </SecondaryCard>
        </Show>
        <Show when={answers.length > 0}>
          <SecondaryCard id="cardApplicationAnswers" title="Answers">
            <Stack gap={4}>
              {answers.map((answer, index) => (
                <Fact key={answer.key} id={`txtApplicationAnswer${String(index + 1)}`} label={answer.question} value={answer.answer} multiline />
              ))}
            </Stack>
          </SecondaryCard>
        </Show>
        <MessageThread applicationId={detail.id} canSend={detail.canMessage} pageTitle={PAGE_TITLE} />
        <ApplicationInterviews interviews={detail.interviews} onAccept={setToAccept} onAskAnotherTime={setToAskAnotherTime} />
      </PagePanel>
      <ConfirmDialog
        id="dlgAcceptInterview"
        open={toAccept !== null}
        title="Accept Interview"
        message={`Are you sure to accept this interview? ${HIRING_HINTS.accept}`}
        confirmLabel="Accept"
        confirmIcon={<Icon as={Check} />}
        loading={accept.isPending}
        onConfirm={confirmAccept}
        onCancel={() => { setToAccept(null) }}
      />
      <AskAnotherTimeModal interview={toAskAnotherTime} pageTitle={PAGE_TITLE} onClose={() => { setToAskAnotherTime(null) }} />
      <ConfirmDialog
        id="dlgWithdrawApplication"
        open={confirming}
        title="Withdraw Application"
        message={`Are you sure to withdraw this application? ${APPLY_HINTS.withdraw}`}
        confirmLabel="Withdraw"
        tone="danger"
        confirmIcon={<Icon as={Undo2} />}
        loading={withdraw.isPending}
        onConfirm={confirmWithdraw}
        onCancel={() => { setConfirming(false) }}
      />
    </Stack>
  )
  //#endregion
}
