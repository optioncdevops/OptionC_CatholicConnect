import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Ban, CheckCheck, ClipboardCheck, Copy, FileText, Lock, Send } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grid, IdentityCard, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard, Stepper } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import { useEvaluation, useEvaluationChange } from '../hooks/useEvaluations'
import { evaluationsService } from '../services/evaluationsService'
import type { VoteValues } from '../types/Evaluations.types'
import { CYCLE_TYPE_LABEL, EVALUATIONS_PATHS, EVALUATION_STEPS, STATUS_LABEL, STATUS_TONE, isReleased, stepOf, versionText } from '../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, EVALUATION_MESSAGES } from '../validators/Evaluations.validator'
import { DraftForm } from './partials/DraftForm'
import { ReleaseModal } from './partials/ReleaseModal'
import { ReviewPanel } from './partials/ReviewPanel'
import { SignCard } from './partials/SignCard'
import { TextModal } from './partials/TextModal'
import { VoteModal } from './partials/VoteModal'

const PAGE_TITLE = 'Evaluation'

type Dialog = 'waive' | 'sendBack' | 'vote' | 'close' | 'release' | 'correct' | null

/**
 * One evaluation on one page: the eight steps across the top, the form of the template on the left (the Formator's draft, the academic and pastoral
 * summaries, the goals, the Admin's recommendation and the signatures) and the self-evaluation, the faculty review and the activity on the right. Only
 * the buttons the API's permissions allow are shown.
 */
export default function EvaluationDetailPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: detail, isLoading, error } = useEvaluation(id)
  const waive = useEvaluationChange((reason: string) => evaluationsService.waiveSelf(id ?? 0, reason))
  const sendBack = useEvaluationChange((note: string) => evaluationsService.sendBack(id ?? 0, note))
  const vote = useEvaluationChange((values: VoteValues) => evaluationsService.vote({ id: id ?? 0, vote: toPositiveInt(values.vote) ?? 0, comment: values.comment.trim() || undefined }))
  const closeReview = useEvaluationChange(() => evaluationsService.closeReview(id ?? 0))
  const release = useEvaluationChange(() => evaluationsService.release(id ?? 0))
  const correct = useEvaluationChange(() => evaluationsService.createCorrection(id ?? 0))
  //#endregion

  //#region States
  const [dialog, setDialog] = useState<Dialog>(null)
  //#endregion

  //#region Handlers
  const close = () => { setDialog(null) }
  const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(PAGE_TITLE, result); close() }, onError: (e: unknown) => { notify.failure(PAGE_TITLE, e) } }
  const handleCorrect = () => {
    correct.mutate(undefined, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); close(); if (result.data) void navigate(EVALUATIONS_PATHS.details, { state: { id: result.data }, replace: true }) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  if (!id) return <Navigate to={EVALUATIONS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const evaluation = detail?.evaluation
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={evaluation ? `${PAGE_TITLE} · ${evaluation.seminarianName}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Evaluations', to: EVALUATIONS_PATHS.list }, { label: PAGE_TITLE }]}
        actions={evaluation ? (
          <Row gap={2} wrap>
            <Show when={evaluation.canWaive}><Button id="btnWaiveSelf" variant="outline" startIcon={<Icon as={Ban} />} onClick={() => { setDialog('waive') }}>Waive Self-Evaluation</Button></Show>
            <Show when={evaluation.canCloseReview}><Button id="btnCloseReview" startIcon={<Icon as={CheckCheck} />} onClick={() => { setDialog('close') }}>Close Review</Button></Show>
            <Show when={evaluation.canRelease}><Button id="btnRelease" variant="success" startIcon={<Icon as={Send} />} onClick={() => { setDialog('release') }}>Release</Button></Show>
            <Show when={isReleased(evaluation.status)}><Button id="btnViewReport" variant="outline" startIcon={<Icon as={FileText} />} onClick={() => { void navigate(EVALUATIONS_PATHS.report, { state: { id } }) }}>View Report</Button></Show>
            <Show when={evaluation.canCorrect}><Button id="btnCreateCorrection" variant="outline" startIcon={<Icon as={Copy} />} onClick={() => { setDialog('correct') }}>Create Correction</Button></Show>
          </Row>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {detail && evaluation ? (
        <>
          <PagePanel>
            <IdentityCard
              id="cardEvaluationSeminarian"
              title={evaluation.seminarianName}
              subtitle={joinFilled([CYCLE_TYPE_LABEL[evaluation.cycleType], evaluation.cycleName, versionText(evaluation.versionNumber), evaluation.draftDue ? `Due ${formatDate(evaluation.draftDue)}` : null], ' · ')}
              icon={<Icon as={ClipboardCheck} size="lg" />}
              facts={[
                { label: 'Sponsor', value: evaluation.sponsorName ?? '' },
                { label: 'Stage', value: joinFilled([evaluation.stageName, evaluation.yearLevel], ' · ') },
                { label: 'Formator', value: evaluation.formatorName ?? '' },
                { label: 'Draft By', value: evaluation.draftAuthorName ?? '' },
              ]}
              aside={<Badge tone={STATUS_TONE[evaluation.status]} dot>{STATUS_LABEL[evaluation.status]}</Badge>}
            />
            <SecondaryCard id="cardEvaluationSteps">
              <Stepper steps={EVALUATION_STEPS} current={stepOf(evaluation)} />
            </SecondaryCard>
            <Show when={detail.versions.length > 1}>
              <Alert tone="info" title="Sponsor Sees Both Versions">
                <Row gap={2} wrap>
                  {detail.versions.map((version) => (
                    <Button key={version.id} id={`btnVersion${intToText(version.versionNumber)}`} size="xs" variant={version.id === evaluation.id ? 'primary' : 'outline'} onClick={() => { void navigate(EVALUATIONS_PATHS.details, { state: { id: version.id }, replace: true }) }}>
                      {joinFilled([versionText(version.versionNumber), STATUS_LABEL[version.status], version.releasedAt ? formatDate(version.releasedAt) : null], ' · ')}
                    </Button>
                  ))}
                </Row>
              </Alert>
            </Show>
            <Show when={isReleased(evaluation.status)}>
              <Alert tone="success" title="Released And Locked">
                <Row gap={2}><Icon as={Lock} /><Text size="sm">Released to {evaluation.sponsorName} on {formatDate(evaluation.releasedAt)}. The report can no longer change; Create Correction starts a new version.</Text></Row>
              </Alert>
            </Show>
            <Show when={evaluation.selfEvaluationStatus === 3 && (evaluation.status === 1 || evaluation.status === 3)}>
              <Alert tone="info" title="Self-Evaluation Waived">Self-evaluation waived by Admin: {evaluation.selfWaiveReason}</Alert>
            </Show>
            <Grid cols="2-1">
              <Stack gap={4}>
                <DraftForm detail={detail} />
                <SignCard detail={detail} onSendBack={() => { setDialog('sendBack') }} />
              </Stack>
              <ReviewPanel detail={detail} onVote={() => { setDialog('vote') }} />
            </Grid>
          </PagePanel>
          <TextModal
            id="dlgWaiveSelf" open={dialog === 'waive'} title="Waive Self-Evaluation" description="The Formator can then submit the draft without it." label="Reason" placeholder="Enter reason"
            confirmLabel="Waive" limit={EVALUATION_FIELD_LIMITS.reason} requiredMessage={EVALUATION_MESSAGES.reasonRequired} saving={waive.isPending} onConfirm={(text) => { waive.mutate(text, report) }} onClose={close}
          />
          <TextModal
            id="dlgSendBack" open={dialog === 'sendBack'} title="Send Back To Formator" description="The draft returns to the Formator with your note." label="Note" placeholder="Enter note"
            confirmLabel="Send Back" limit={EVALUATION_FIELD_LIMITS.note} requiredMessage={EVALUATION_MESSAGES.noteRequired} saving={sendBack.isPending} tone="danger" onConfirm={(text) => { sendBack.mutate(text, report) }} onClose={close}
          />
          <VoteModal open={dialog === 'vote'} myVote={evaluation.myVote} myComment={evaluation.myVoteComment} saving={vote.isPending} onConfirm={(values) => { vote.mutate(values, report) }} onClose={close} />
          <ReleaseModal open={dialog === 'release'} detail={detail} saving={release.isPending} onConfirm={() => { release.mutate(undefined, report) }} onClose={close} />
          <ConfirmDialog
            id="dlgCloseReview" open={dialog === 'close'} title="Close Review" message="Are you sure to close this faculty review? No more votes can be added."
            recordName={`${intToText(detail.votes.length)} of ${intToText(evaluation.votersTotal)} votes`} tone="warning" confirmLabel="Close Review" loading={closeReview.isPending} onConfirm={() => { closeReview.mutate(undefined, report) }} onCancel={close}
          />
          <ConfirmDialog
            id="dlgCreateCorrection" open={dialog === 'correct'} title="Create Correction" message={`Are you sure to create a correction of this evaluation? Version ${intToText(evaluation.versionNumber + 1)} starts as a draft; the sponsor keeps version ${intToText(evaluation.versionNumber)} and will see both.`}
            confirmLabel="Create Correction" confirmIcon={<Icon as={Copy} />} loading={correct.isPending} onConfirm={handleCorrect} onCancel={close}
          />
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
