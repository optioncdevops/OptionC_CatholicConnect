import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { FilePen, Save, Send, Upload, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormTextField } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText, toPascalCase } from '@app/utilities/valueConvert'
import { PASTORAL_SKILLS } from '@prototype/seedPhases'
import { useAttachExternal, useResendLink, useSimulateSupervisorSubmitted } from '../../hooks/useInternships'
import type { AttachValues, PlacementDetail, SupervisorEvaluation } from '../../types/Internships.types'
import { EVALUATION_TONE } from '../../utils/internshipsUtils'
import { INTERNSHIP_FIELD_LIMITS, attachSchema } from '../../validators/Internships.validator'

const TITLE = 'Supervisor Evaluations'

/**
 * The supervisor's Mid-Point and Final evaluations: how they reach the supervisor (Parish Portal, e-mailed link) or arrive from outside (attached by the
 * Admin), their status, and a read-only view of the form (ratings of the pastoral skills, narrative, recommendation). The supervisor's side is simulated.
 */
export function SupervisorEvaluationsTab({ placement }: { placement: PlacementDetail }) {
  //#region Hooks
  const resend = useResendLink()
  const submitted = useSimulateSupervisorSubmitted()
  const attach = useAttachExternal()
  //#endregion

  //#region States
  const [attaching, setAttaching] = useState<SupervisorEvaluation['kind'] | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<AttachValues>({ resolver: zodResolver(attachSchema), mode: 'onBlur', defaultValues: { attachment: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (attaching) reset({ attachment: '' }) }, [attaching, reset])
  //#endregion

  //#region Handlers
  const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }
  const submitAttach = handleSubmit((values) => {
    if (!attaching) return
    attach.mutate({ id: placement.id, kind: attaching, attachment: values.attachment.trim() }, { ...report, onSuccess: (result) => { report.onSuccess(result); setAttaching(null) } })
  }, (errors) => { notify.error('Attach External Evaluation', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  const external = placement.channel === 'External Upload'
  const live = placement.status === 'Running' || placement.status === 'Final Submitted'
  return (
    <Stack gap={4}>
      <Alert tone="info" title={`Channel: ${placement.channel}`}>
        {external ? 'The supervisor evaluates outside Catholic Connect; the Admin attaches the evaluation.' : placement.channel === 'Parish Portal' ? 'The supervisor evaluates in the Parish Portal (simulated here).' : 'The supervisor evaluates through a secure link sent by e-mail (simulated here).'}
      </Alert>
      <Grid cols={2}>
        {placement.evaluations.map((evaluation) => {
          const key = evaluation.kind === 'Final' ? 'Final' : 'MidPoint'
          const done = evaluation.status === 'Submitted' || evaluation.status === 'Attached'
          return (
            <SecondaryCard
              key={evaluation.kind}
              id={`card${key}Evaluation`}
              title={`${evaluation.kind} Evaluation`}
              actions={<Badge tone={EVALUATION_TONE[evaluation.status]} dot>{evaluation.status}</Badge>}
            >
              <Stack gap={3}>
                <Grid cols={3}>
                  <Fact id={`txt${key}Sent`} label="Sent On" value={formatDate(evaluation.sentOn)} />
                  <Fact id={`txt${key}Submitted`} label="Submitted On" value={formatDate(evaluation.submittedOn)} />
                  <Fact id={`txt${key}Supervisor`} label="Supervisor" value={evaluation.supervisor} />
                </Grid>
                <Show when={placement.canManage && live && !done}>
                  <Row gap={2} wrap>
                    <Show when={!external}>
                      <Button id={`btnResendLink${key}`} size="sm" variant="outline" startIcon={<Icon as={Send} />} loading={resend.isPending && resend.variables.kind === evaluation.kind} onClick={() => { resend.mutate({ id: placement.id, kind: evaluation.kind }, report) }}>{evaluation.status === 'Not Sent' ? 'Send Link' : 'Resend Link'}</Button>
                      <Show when={placement.status === 'Running'}>
                        <Button id={`btnSimulateSubmitted${key}`} size="sm" variant="secondary" startIcon={<Icon as={FilePen} />} loading={submitted.isPending && submitted.variables.kind === evaluation.kind} onClick={() => { submitted.mutate({ id: placement.id, kind: evaluation.kind }, report) }}>{`Simulate: Supervisor Submitted ${evaluation.kind}`}</Button>
                      </Show>
                    </Show>
                    <Show when={external}>
                      <Button id={`btnAttachExternal${key}`} size="sm" variant="secondary" startIcon={<Icon as={Upload} />} onClick={() => { setAttaching(evaluation.kind) }}>Attach External Evaluation</Button>
                    </Show>
                  </Row>
                </Show>
                <Show when={done} fallback={<Text tone="muted">The form shows here once the supervisor sends it.</Text>}>
                  <Stack gap={2}>
                    <Show when={evaluation.attachment}>
                      <Text size="sm">{`Attached: ${evaluation.attachment ?? ''}`}</Text>
                    </Show>
                    <Grid cols={2}>
                      {PASTORAL_SKILLS.map((skill) => <Fact key={skill} id={`txt${key}${toPascalCase(skill)}`} label={skill} value={evaluation.ratings[skill] === undefined ? '-' : `${intToText(evaluation.ratings[skill])} / 5`} />)}
                    </Grid>
                    <Fact id={`txt${key}Narrative`} label="Narrative" value={evaluation.narrative} multiline />
                    <Fact id={`txt${key}Recommendation`} label="Recommendation" value={evaluation.recommendation} />
                  </Stack>
                </Show>
              </Stack>
            </SecondaryCard>
          )
        })}
      </Grid>
      <Modal
        id="dlgAttachExternal"
        open={attaching !== null}
        onClose={() => { setAttaching(null) }}
        title={`Attach External Evaluation · ${attaching ?? ''}`}
        description="Prototype: only the file name or link is kept."
        footer={(
          <>
            <Button id="btnSaveAttachment" type="submit" form="formAttachExternal" startIcon={<Icon as={Save} />} loading={attach.isPending}>Save</Button>
            <Button id="btnCancelAttachment" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setAttaching(null) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formAttachExternal" onSubmit={(e) => { void submitAttach(e) }}>
          <FormTextField control={control} id="txtAttachment" name="attachment" label="File Name Or Link" placeholder="Enter file name or link" maxLength={INTERNSHIP_FIELD_LIMITS.attachment} autoFocus required />
        </Form>
      </Modal>
    </Stack>
  )
  //#endregion
}
