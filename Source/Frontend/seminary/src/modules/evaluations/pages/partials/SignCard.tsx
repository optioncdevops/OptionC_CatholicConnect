import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { PencilLine, Undo2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormSelect, FormSpan, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import { useEvaluationChange } from '../../hooks/useEvaluations'
import { evaluationsService } from '../../services/evaluationsService'
import type { EvaluationDetail, RecommendationValues, SignInput } from '../../types/Evaluations.types'
import { RECOMMENDATION_LABEL, RECOMMENDATION_OPTIONS } from '../../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, RECOMMENDATION_WITH_CONDITIONS, recommendationSchema } from '../../validators/Evaluations.validator'

const TITLE = 'Evaluation'

export interface SignCardProps {
  detail: EvaluationDetail
  onSendBack: () => void
}

const signed = (name: string | null, on: string | null): string => (name ? joinFilled([name, formatDate(on)], ' · ') : 'Not signed')

/**
 * The Admin step and what follows: the recommendation with Sign (never by the Admin who wrote the draft) or Send Back To Formator, the seminarian's
 * response, the three signatures, and the release and the sponsor's acknowledgment (display only).
 */
export function SignCard({ detail, onSendBack }: SignCardProps) {
  //#region Hooks
  const sign = useEvaluationChange((input: SignInput) => evaluationsService.sign(input))
  //#endregion

  //#region Form
  const { evaluation } = detail
  const defaults = { recommendation: idToText(evaluation.recommendation), conditions: evaluation.conditions ?? '' }
  const { control, handleSubmit, reset } = useForm<RecommendationValues>({ resolver: zodResolver(recommendationSchema), mode: 'onBlur', defaultValues: defaults })
  const recommendation = useWatch({ control, name: 'recommendation' })
  const deciding = evaluation.canSign || evaluation.canSendBack || evaluation.signBlocked
  //#endregion

  //#region Effects
  useEffect(() => { reset({ recommendation: idToText(evaluation.recommendation), conditions: evaluation.conditions ?? '' }) }, [evaluation, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    const input: SignInput = { id: evaluation.id, recommendation: toPositiveInt(values.recommendation) ?? 0, conditions: values.recommendation === RECOMMENDATION_WITH_CONDITIONS ? values.conditions.trim() : undefined }
    sign.mutate(input, { onSuccess: (result) => { notify.result(TITLE, result) }, onError: (e) => { notify.failure(TITLE, e) } })
  }, (errors) => { notify.error('Sign', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  const recommendationText = evaluation.recommendation ? RECOMMENDATION_LABEL[evaluation.recommendation] : undefined
  return (
    <SecondaryCard id="cardRecommendationSignatures" title="Recommendation And Signatures">
      <Stack gap={4}>
        <Show when={deciding}>
          <Form id="formSign" onSubmit={(e) => { void submit(e) }}>
            <Stack gap={3}>
              <Show when={evaluation.signBlocked}>
                <Alert tone="danger" title="Signature Blocked">You wrote this draft and cannot sign it as Admin.</Alert>
              </Show>
              <FormGrid cols={2}>
                <FormSelect control={control} id="ddlRecommendation" name="recommendation" label="Recommendation" placeholder="Select recommendation" options={RECOMMENDATION_OPTIONS} searchable={false} disabled={!evaluation.canSign} required />
                <Show when={recommendation === RECOMMENDATION_WITH_CONDITIONS}>
                  <FormSpan>
                    <FormTextarea control={control} id="txtaConditions" name="conditions" label="Conditions" placeholder="Enter conditions" rows={3} maxLength={EVALUATION_FIELD_LIMITS.conditions} disabled={!evaluation.canSign} required />
                  </FormSpan>
                </Show>
              </FormGrid>
              <Row gap={2}>
                <Button id="btnSignEvaluation" type="submit" startIcon={<Icon as={PencilLine} />} disabled={!evaluation.canSign} loading={sign.isPending}>Sign As Admin</Button>
                <Button id="btnSendBack" variant="outline" startIcon={<Icon as={Undo2} />} disabled={!evaluation.canSendBack} onClick={onSendBack}>Send Back To Formator</Button>
              </Row>
            </Stack>
          </Form>
        </Show>
        <Show when={!deciding}>
          <Grid cols={2}>
            <Fact id="txtRecommendation" label="Recommendation" value={recommendationText} />
            <Show when={evaluation.conditions}>
              <Fact id="txtConditions" label="Conditions" value={evaluation.conditions} multiline />
            </Show>
          </Grid>
        </Show>
        <Show when={evaluation.sendBackNote && evaluation.status === 3}>
          <Alert tone="warning" title="Sent Back To The Formator">{evaluation.sendBackNote}</Alert>
        </Show>
        <TertiaryCard id="cardSeminarianResponse" title="Seminarian Response" actions={evaluation.seminarianRefused ? <Badge tone="danger">Refused To Sign</Badge> : undefined}>
          <Fact id="txtSeminarianResponse" label="Response" value={evaluation.seminarianResponse} multiline />
        </TertiaryCard>
        <Grid cols={3}>
          <Fact id="txtSignatureFormator" label="Formator" value={signed(evaluation.draftAuthorName, evaluation.submittedAt)} />
          <Fact id="txtSignatureAdmin" label="Admin" value={signed(evaluation.adminSignedName, evaluation.adminSignedAt)} />
          <Fact id="txtSignatureSeminarian" label="Seminarian" value={evaluation.seminarianReadAt ? signed(evaluation.seminarianName, evaluation.seminarianReadAt) : evaluation.seminarianRefused ? 'Refused to sign' : 'Not signed'} />
        </Grid>
        <Show when={evaluation.releasedAt}>
          <Grid cols={3}>
            <Fact id="txtReleasedTo" label="Released To" value={evaluation.sponsorName} />
            <Fact id="txtReleasedOn" label="Released On" value={formatDate(evaluation.releasedAt)} />
            <Fact id="txtAcknowledged" label="Acknowledged By / On" value={evaluation.acknowledgedByName ? signed(evaluation.acknowledgedByName, evaluation.acknowledgedAt) : 'Waiting for the sponsor'} />
          </Grid>
        </Show>
        <Show when={evaluation.sponsorReply}>
          <Alert tone="info" title="Sponsor Reply">{evaluation.sponsorReply}</Alert>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
