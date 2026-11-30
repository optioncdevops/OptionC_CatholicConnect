import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { PencilLine, Undo2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormSelect } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEvaluationChange } from '../../hooks/useEvaluations'
import { evaluationsService } from '../../services/evaluationsService'
import type { EvaluationDetail, RecommendationValues } from '../../types/Evaluations.types'
import { recommendationOptions } from '../../utils/evaluationsUtils'
import { recommendationSchema } from '../../validators/Evaluations.validator'

const TITLE = 'Evaluation'

export interface SignCardProps {
  detail: EvaluationDetail
  onSendBack: () => void
}

/**
 * The Admin step and what follows: the recommendation with Sign (never by the Admin who wrote the draft) or Send Back To Formator, the seminarian's
 * response, the three signatures, and the release and the sponsor's acknowledgment (display only).
 */
export function SignCard({ detail, onSendBack }: SignCardProps) {
  //#region Hooks
  const sign = useEvaluationChange((recommendation: string) => evaluationsService.sign(detail.id, recommendation))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<RecommendationValues>({ resolver: zodResolver(recommendationSchema), mode: 'onBlur', defaultValues: { recommendation: detail.recommendation ?? '' } })
  const deciding = detail.permissions.canSign || detail.permissions.canSendBack
  //#endregion

  //#region Effects
  useEffect(() => { reset({ recommendation: detail.recommendation ?? '' }) }, [detail, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    sign.mutate(values.recommendation, { onSuccess: (result) => { notify.result(TITLE, result) }, onError: (e) => { notify.failure(TITLE, e) } })
  }, (errors) => { notify.error('Sign', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  const { signatures } = detail
  return (
    <PrimaryCard id="cardRecommendationSignatures" title="Recommendation And Signatures">
      <Stack gap={4}>
        <Show when={deciding}>
          <Form id="formSign" onSubmit={(e) => { void submit(e) }}>
            <Stack gap={3}>
              <Show when={detail.permissions.signBlockedReason}>
                <Alert tone="danger" title="Signature Blocked">{detail.permissions.signBlockedReason}</Alert>
              </Show>
              <FormGrid cols={2}>
                <FormSelect control={control} id="ddlRecommendation" name="recommendation" label="Recommendation" placeholder="Select recommendation" options={recommendationOptions(detail.template)} searchable={false} disabled={!detail.permissions.canSign} required />
              </FormGrid>
              <Row gap={2}>
                <Button id="btnSignEvaluation" type="submit" startIcon={<Icon as={PencilLine} />} disabled={!detail.permissions.canSign} loading={sign.isPending}>Sign As Admin</Button>
                <Button id="btnSendBack" variant="outline" startIcon={<Icon as={Undo2} />} disabled={!detail.permissions.canSendBack} onClick={onSendBack}>Send Back To Formator</Button>
              </Row>
            </Stack>
          </Form>
        </Show>
        <Show when={!deciding}>
          <Fact id="txtRecommendation" label="Recommendation" value={detail.recommendation} />
        </Show>
        <Show when={detail.sentBackComments && detail.status === 'Sent Back'}>
          <Alert tone="warning" title="Sent Back To The Formator">{detail.sentBackComments}</Alert>
        </Show>
        <SecondaryCard id="cardSeminarianResponse" title="Seminarian Response" actions={detail.refusedToSign ? <Badge tone="danger">Refused To Sign</Badge> : undefined}>
          <Fact id="txtSeminarianResponse" label="Response" value={detail.seminarianResponse} multiline />
        </SecondaryCard>
        <Grid cols={3}>
          <Fact id="txtSignatureFormator" label="Formator" value={signatures.formator ? `${signatures.formator.name} · ${formatDate(signatures.formator.on)}` : 'Not signed'} />
          <Fact id="txtSignatureAdmin" label="Admin" value={signatures.admin ? `${signatures.admin.name} · ${formatDate(signatures.admin.on)}` : 'Not signed'} />
          <Fact id="txtSignatureSeminarian" label="Seminarian" value={signatures.seminarian ? `${signatures.seminarian.name} · ${formatDate(signatures.seminarian.on)}` : detail.refusedToSign ? 'Refused to sign' : 'Not signed'} />
        </Grid>
        <Show when={detail.releasedOn}>
          <Grid cols={3}>
            <Fact id="txtReleasedTo" label="Released To" value={detail.releasedTo} />
            <Fact id="txtReleasedOn" label="Released On" value={formatDate(detail.releasedOn)} />
            <Fact id="txtAcknowledged" label="Acknowledged By / On" value={detail.acknowledgedBy ? `${detail.acknowledgedBy} · ${formatDate(detail.acknowledgedOn)}` : 'Waiting for the sponsor'} />
          </Grid>
        </Show>
        <Show when={detail.sponsorReply}>
          <Alert tone="info" title="Sponsor Reply">{detail.sponsorReply}</Alert>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
