import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { FilePen, Save, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, Modal, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPascalCase } from '@app/utilities/valueConvert'
import { usePlacementLookups, useRecordSupervisorEvaluation } from '../../hooks/useInternships'
import type { Placement, SupervisorEvaluation, SupervisorEvaluationValues, SupervisorItem } from '../../types/Internships.types'
import {
  EMPTY_SUPERVISOR_EVALUATION, PASTORAL_SKILLS, PLACEMENT_STATUS, evaluationStatus, evaluationTypeLabel, methodLabel, toOptions, toSupervisorEvaluationInput,
} from '../../utils/internshipsUtils'
import { INTERNSHIP_FIELD_LIMITS, supervisorEvaluationSchema } from '../../validators/Internships.validator'

const TITLE = 'Supervisor Evaluations'

export interface SupervisorEvaluationsTabProps {
  placement: Placement
  evaluations: SupervisorEvaluation[]
  items: SupervisorItem[]
}

/**
 * The supervisor's Mid-Point and Final evaluations (created when the placement starts): their status and a read-only view of the form (ratings of the pastoral
 * skills, overall comment). The Admin records an evaluation received outside the portal; the Final one moves the placement to Final Submitted.
 */
export function SupervisorEvaluationsTab({ placement, evaluations, items }: SupervisorEvaluationsTabProps) {
  //#region Hooks
  const { data: lookups } = usePlacementLookups()
  const record = useRecordSupervisorEvaluation()
  //#endregion

  //#region States
  const [recording, setRecording] = useState<SupervisorEvaluation | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<SupervisorEvaluationValues>({ resolver: zodResolver(supervisorEvaluationSchema), mode: 'onBlur', defaultValues: EMPTY_SUPERVISOR_EVALUATION })
  const ratingOptions = toOptions(lookups?.ratingScale ?? [])
  //#endregion

  //#region Effects
  useEffect(() => { if (recording) reset({ ...EMPTY_SUPERVISOR_EVALUATION, submittedByName: placement.supervisorName ?? '' }) }, [recording, reset, placement.supervisorName])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!recording) return
    record.mutate({ id: placement.id, input: toSupervisorEvaluationInput(recording.evaluationType, values) }, {
      onSuccess: (result) => { notify.result(TITLE, result); setRecording(null) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Record Supervisor Evaluation', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  const live = placement.status === PLACEMENT_STATUS.running || placement.status === PLACEMENT_STATUS.finalSubmitted
  return (
    <Stack gap={4}>
      <Show when={evaluations.length > 0} fallback={<Text tone="muted">The Mid-Point and Final evaluations are created when the placement starts.</Text>}>
        <Grid cols={2}>
          {evaluations.map((evaluation) => {
            const key = toPascalCase(evaluationTypeLabel(evaluation.evaluationType))
            const status = evaluationStatus(evaluation)
            const ratings = items.filter((item) => item.supervisorEvaluationId === evaluation.id)
            return (
              <SecondaryCard
                key={evaluation.id}
                id={`card${key}Evaluation`}
                title={`${evaluationTypeLabel(evaluation.evaluationType)} Evaluation`}
                actions={<Badge tone={status.tone} dot>{status.label}</Badge>}
              >
                <Stack gap={3}>
                  <Grid cols={3}>
                    <Fact id={`txt${key}Channel`} label="Channel" value={methodLabel(evaluation.channel)} />
                    <Fact id={`txt${key}Submitted`} label="Submitted On" value={formatDate(evaluation.submittedAt)} />
                    <Fact id={`txt${key}SubmittedBy`} label="Submitted By" value={evaluation.submittedByName ?? ''} />
                  </Grid>
                  <Show when={placement.canManage && live && !evaluation.submittedAt && !evaluation.reviewedAt}>
                    <Row gap={2} wrap>
                      <Button id={`btnRecordEvaluation${key}`} size="sm" variant="secondary" startIcon={<Icon as={FilePen} />} onClick={() => { setRecording(evaluation) }}>Record Evaluation</Button>
                    </Row>
                  </Show>
                  <Show when={evaluation.submittedAt} fallback={<Text tone="muted">The form shows here once the supervisor's evaluation is in.</Text>}>
                    <Stack gap={2}>
                      <Grid cols={2}>
                        {ratings.map((item) => <Fact key={item.skill} id={`txt${key}${toPascalCase(item.skill)}`} label={item.skill} value={item.ratingName ?? '-'} />)}
                      </Grid>
                      <Fact id={`txt${key}Comment`} label="Overall Comment" value={evaluation.overallComment ?? ''} multiline />
                    </Stack>
                  </Show>
                </Stack>
              </SecondaryCard>
            )
          })}
        </Grid>
      </Show>
      <Modal
        id="dlgRecordEvaluation"
        open={recording !== null}
        onClose={() => { setRecording(null) }}
        title={`Record Supervisor Evaluation · ${recording ? evaluationTypeLabel(recording.evaluationType) : ''}`}
        description="The evaluation the supervisor sent outside the portal."
        size="lg"
        footer={(
          <>
            <Button id="btnSaveEvaluation" type="submit" form="formRecordEvaluation" startIcon={<Icon as={Save} />} loading={record.isPending}>Save</Button>
            <Button id="btnCancelEvaluation" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setRecording(null) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formRecordEvaluation" onSubmit={(e) => { void submit(e) }}>
          <FormGrid cols={2}>
            <FormSpan>
              <FormTextField control={control} id="txtSubmittedBy" name="submittedByName" label="Submitted By" placeholder="Enter submitted by" maxLength={INTERNSHIP_FIELD_LIMITS.name} autoFocus required />
            </FormSpan>
            {PASTORAL_SKILLS.map((skill, index) => (
              <FormSelect key={skill} control={control} id={`ddlRating${toPascalCase(skill)}`} name={`ratings.${String(index)}` as `ratings.${number}`} label={skill} placeholder="Select rating" options={ratingOptions} searchable={false} />
            ))}
            <FormSpan>
              <FormTextarea control={control} id="txtaOverallComment" name="overallComment" label="Overall Comment" placeholder="Enter overall comment" rows={4} maxLength={INTERNSHIP_FIELD_LIMITS.goals} />
            </FormSpan>
          </FormGrid>
        </Form>
      </Modal>
    </Stack>
  )
  //#endregion
}
