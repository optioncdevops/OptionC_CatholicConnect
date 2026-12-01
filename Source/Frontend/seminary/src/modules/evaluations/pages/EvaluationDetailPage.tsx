import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Ban, CheckCheck, ClipboardCheck, Copy, Lock, Printer, Send, UserCheck, XCircle } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grid, IdentityCard, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, PrimaryCard, Stepper } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { FacultyVote } from '@prototype'
import { useEvaluation, useEvaluationChange } from '../hooks/useEvaluations'
import { evaluationsService } from '../services/evaluationsService'
import type { VoteValues } from '../types/Evaluations.types'
import { EVALUATIONS_PATHS, EVALUATION_STEPS, STATUS_TONE, stepOf } from '../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, EVALUATION_MESSAGES } from '../validators/Evaluations.validator'
import { DraftForm } from './partials/DraftForm'
import { ReleaseModal } from './partials/ReleaseModal'
import { ReviewPanel } from './partials/ReviewPanel'
import { SignCard } from './partials/SignCard'
import { TextModal } from './partials/TextModal'
import { VoteModal } from './partials/VoteModal'

const PAGE_TITLE = 'Evaluation'

type Dialog = 'waive' | 'sendBack' | 'comment' | 'vote' | 'refuse' | 'read' | 'close' | 'release' | 'correct' | null

/**
 * One evaluation on one page: the eight steps across the top, the form of the template on the left (the Formator's draft, the academic and pastoral
 * summaries, the goals, the Admin's recommendation and the signatures) and the self-evaluation, the faculty review and the activity on the right. Only
 * the buttons the person's role and the status allow are shown.
 */
export default function EvaluationDetailPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: detail, isLoading, error } = useEvaluation(id)
  const waive = useEvaluationChange((reason: string) => evaluationsService.waiveSelf(id ?? 0, reason))
  const sendBack = useEvaluationChange((comments: string) => evaluationsService.sendBack(id ?? 0, comments))
  const comment = useEvaluationChange((text: string) => evaluationsService.comment(id ?? 0, text))
  const vote = useEvaluationChange((values: VoteValues) => evaluationsService.vote(id ?? 0, values.vote as FacultyVote, values.comment.trim()))
  const closeReview = useEvaluationChange(() => evaluationsService.closeReview(id ?? 0))
  const simulate = useEvaluationChange(({ refused, response }: { refused: boolean; response: string }) => evaluationsService.simulateRead(id ?? 0, refused, response))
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
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); close(); void navigate(EVALUATIONS_PATHS.details, { state: { id: result.data }, replace: true }) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  if (!id) return <Navigate to={EVALUATIONS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const rights = detail?.permissions
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={detail ? `${PAGE_TITLE} · ${detail.seminarian}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Evaluations', to: EVALUATIONS_PATHS.list }, { label: PAGE_TITLE }]}
        actions={rights ? (
          <Row gap={2} wrap>
            <Show when={rights.canWaive}><Button id="btnWaiveSelf" variant="outline" startIcon={<Icon as={Ban} />} onClick={() => { setDialog('waive') }}>Waive Self-Evaluation</Button></Show>
            <Show when={rights.canCloseReview}><Button id="btnCloseReview" startIcon={<Icon as={CheckCheck} />} onClick={() => { setDialog('close') }}>Close Review</Button></Show>
            <Show when={rights.canSimulateRead}>
              <Button id="btnSimulateRead" variant="secondary" startIcon={<Icon as={UserCheck} />} onClick={() => { setDialog('read') }}>Simulate: Seminarian Signed As Read</Button>
              <Button id="btnSimulateRefused" variant="secondary" startIcon={<Icon as={XCircle} />} onClick={() => { setDialog('refuse') }}>Simulate: Refused With Response</Button>
            </Show>
            <Show when={rights.canRelease}><Button id="btnRelease" variant="success" startIcon={<Icon as={Send} />} onClick={() => { setDialog('release') }}>Release</Button></Show>
            <Show when={rights.canPrint}><Button id="btnPrintEvaluation" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { void navigate(EVALUATIONS_PATHS.report, { state: { id } }) }}>Print PDF</Button></Show>
            <Show when={rights.canCorrect}><Button id="btnCreateCorrection" variant="outline" startIcon={<Icon as={Copy} />} onClick={() => { setDialog('correct') }}>Create Correction</Button></Show>
          </Row>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {detail ? (
        <>
          <IdentityCard
            id="cardEvaluationSeminarian"
            title={detail.seminarian}
            subtitle={`${detail.cycle.type} ${detail.cycle.year} · Version ${intToText(detail.version)} · Due ${formatDate(detail.dueDate)}`}
            icon={<Icon as={ClipboardCheck} size="lg" />}
            facts={[{ label: 'Sponsor', value: detail.sponsor }, { label: 'Stage', value: `${detail.stage} · ${detail.yearLevel}` }, { label: 'Formator', value: detail.formator }, { label: 'Draft By', value: detail.draftAuthor }]}
            aside={<Badge tone={STATUS_TONE[detail.status]} dot>{detail.status}</Badge>}
          />
          <PrimaryCard id="cardEvaluationSteps">
            <Stepper steps={EVALUATION_STEPS} current={stepOf(detail)} />
          </PrimaryCard>
          <Show when={detail.versions.length > 1}>
            <Alert tone="info" title="Sponsor Sees Both Versions">
              <Row gap={2} wrap>
                {detail.versions.map((version) => (
                  <Button key={version.id} id={`btnVersion${intToText(version.version)}`} size="xs" variant={version.id === detail.id ? 'primary' : 'outline'} onClick={() => { void navigate(EVALUATIONS_PATHS.details, { state: { id: version.id }, replace: true }) }}>
                    Version {intToText(version.version)} · {version.status}{version.releasedOn ? ` · ${formatDate(version.releasedOn)}` : ''}
                  </Button>
                ))}
              </Row>
            </Alert>
          </Show>
          <Show when={detail.status === 'Released' || detail.status === 'Acknowledged'}>
            <Alert tone="success" title="Released And Locked">
              <Row gap={2}><Icon as={Lock} /><Text size="sm">Released to {detail.releasedTo} on {formatDate(detail.releasedOn)}. The report can no longer change; Create Correction starts a new version.</Text></Row>
            </Alert>
          </Show>
          <Show when={detail.selfEvaluation.status === 'Waived' && (detail.status === 'Draft' || detail.status === 'Sent Back')}>
            <Alert tone="info" title="Self-Evaluation Waived">Self-evaluation waived by Admin: {detail.selfEvaluation.waiveReason}</Alert>
          </Show>
          <Grid cols="2-1">
            <Stack gap={4}>
              <DraftForm detail={detail} />
              <SignCard detail={detail} onSendBack={() => { setDialog('sendBack') }} />
            </Stack>
            <ReviewPanel detail={detail} onComment={() => { setDialog('comment') }} onVote={() => { setDialog('vote') }} />
          </Grid>
          <TextModal
            id="dlgWaiveSelf" open={dialog === 'waive'} title="Waive Self-Evaluation" description="The Formator can then submit the draft without it." label="Reason" placeholder="Enter reason"
            confirmLabel="Waive" limit={EVALUATION_FIELD_LIMITS.reason} requiredMessage={EVALUATION_MESSAGES.reasonRequired} saving={waive.isPending} onConfirm={(text) => { waive.mutate(text, report) }} onClose={close}
          />
          <TextModal
            id="dlgSendBack" open={dialog === 'sendBack'} title="Send Back To Formator" description="The draft returns to the Formator with your comments." label="Comments" placeholder="Enter comments"
            confirmLabel="Send Back" limit={EVALUATION_FIELD_LIMITS.comment} requiredMessage={EVALUATION_MESSAGES.commentsRequired} saving={sendBack.isPending} tone="danger" onConfirm={(text) => { sendBack.mutate(text, report) }} onClose={close}
          />
          <TextModal
            id="dlgComment" open={dialog === 'comment'} title="Comment" warning="Comment on observable practice only. Never internal-forum content." label="Comment" placeholder="Enter comment"
            confirmLabel="Add Comment" limit={EVALUATION_FIELD_LIMITS.comment} requiredMessage={EVALUATION_MESSAGES.commentRequired} saving={comment.isPending} onConfirm={(text) => { comment.mutate(text, report) }} onClose={close}
          />
          <TextModal
            id="dlgSimulateRefused" open={dialog === 'refuse'} title="Simulate: Refused With Response" description="Prototype only: what the seminarian does on his own page." label="Seminarian Response" placeholder="Enter seminarian response"
            confirmLabel="Record Refusal" limit={EVALUATION_FIELD_LIMITS.comment} requiredMessage={EVALUATION_MESSAGES.responseRequired} saving={simulate.isPending} tone="danger"
            onConfirm={(text) => { simulate.mutate({ refused: true, response: text }, report) }} onClose={close}
          />
          <VoteModal open={dialog === 'vote'} myVote={detail.myVote} saving={vote.isPending} onConfirm={(values) => { vote.mutate(values, report) }} onClose={close} />
          <ReleaseModal open={dialog === 'release'} detail={detail} saving={release.isPending} onConfirm={() => { release.mutate(undefined, report) }} onClose={close} />
          <ConfirmDialog
            id="dlgCloseReview" open={dialog === 'close'} title="Close Review" message={`Close the faculty review with ${intToText(detail.votes.length)} of ${intToText(detail.votersTotal)} votes? No more votes or comments can be added.`}
            confirmLabel="Close Review" loading={closeReview.isPending} onConfirm={() => { closeReview.mutate(undefined, report) }} onCancel={close}
          />
          <ConfirmDialog
            id="dlgSimulateRead" open={dialog === 'read'} title="Simulate: Seminarian Signed As Read" message="Prototype only: record that the seminarian read and signed the report on his own page."
            confirmLabel="Signed As Read" loading={simulate.isPending} onConfirm={() => { simulate.mutate({ refused: false, response: '' }, report) }} onCancel={close}
          />
          <ConfirmDialog
            id="dlgCreateCorrection" open={dialog === 'correct'} title="Create Correction" message={`Start version ${intToText(detail.version + 1)} as a Draft? The sponsor keeps version ${intToText(detail.version)} and will see both.`}
            confirmLabel="Create Correction" confirmIcon={<Icon as={Copy} />} loading={correct.isPending} onConfirm={handleCorrect} onCancel={close}
          />
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
