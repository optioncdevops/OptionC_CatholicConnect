import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Briefcase, GraduationCap, HeartHandshake, ListTodo, Save, Send, UserRound, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection, FormSelect, FormSpan, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard, TertiaryCard, Tooltip } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useEvaluationChange, useEvaluationLookups } from '../../hooks/useEvaluations'
import { evaluationsService } from '../../services/evaluationsService'
import type { DraftInput, DraftValues, EvaluationDetail } from '../../types/Evaluations.types'
import { DIMENSIONS, PASTORAL_TYPE_LABEL, creditsOf, criteriaOf, ratingOptions, toDraftInput, toDraftValues } from '../../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, draftSchema } from '../../validators/Evaluations.validator'

const TITLE = 'Evaluation'

const DIMENSION_ICON = { 1: UserRound, 2: HeartHandshake, 3: GraduationCap, 4: Briefcase } as const

/** Why Submit For Review is closed while the self-evaluation is pending. */
const SUBMIT_BLOCKED = 'Submit opens when the self-evaluation is submitted or waived.'

/**
 * The evaluation form of the cycle's template: each dimension with a rating per criterion and the two narratives, the academic summary (Intellectual,
 * completed courses, read only), the attached internship evaluations (Pastoral, read only) and the development goals beside last year's. The Formator edits it
 * while it is a Draft or Sent Back; everyone else reads it.
 */
export function DraftForm({ detail }: { detail: EvaluationDetail }) {
  //#region Hooks
  const { data: lookups } = useEvaluationLookups()
  const save = useEvaluationChange((input: DraftInput) => evaluationsService.saveDraft(input))
  const submitDraft = useEvaluationChange((input: DraftInput) => evaluationsService.submit(input))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, getValues, formState: { isDirty } } = useForm<DraftValues>({ resolver: zodResolver(draftSchema), mode: 'onBlur', defaultValues: toDraftValues(detail) })
  const { evaluation } = detail
  const editable = evaluation.canEditDraft
  const ratings = ratingOptions(lookups)
  const credits = creditsOf(detail.courses)
  //#endregion

  //#region Effects
  useEffect(() => { reset(toDraftValues(detail)) }, [detail, reset])
  //#endregion

  //#region Handlers
  const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }
  const submit = handleSubmit((values) => { save.mutate(toDraftInput(evaluation.id, values), report) }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  const handleSubmitForReview = () => { submitDraft.mutate(toDraftInput(evaluation.id, getValues()), report) }
  //#endregion

  //#region Render
  return (
    <Form id="formEvaluationDraft" onSubmit={(e) => { void submit(e) }} dirty={editable && isDirty} submitting={save.isPending || submitDraft.isPending} readOnly={!editable}>
      {DIMENSIONS.map((dimension, index) => (
        <FormSection key={dimension.id} id={`section${dimension.name}`} title={dimension.name} icon={<Icon as={DIMENSION_ICON[dimension.id]} />}>
          <Stack gap={4}>
            <Show when={dimension.id === 2}>
              <Alert tone="warning" title="Observable Practice Only">Observable practice only. Never internal-forum content.</Alert>
            </Show>
            <Show when={dimension.id === 3}>
              <SecondaryCard id="cardAcademicSummary" title="Academic Summary" description="Filled in from Academics: completed courses and credit hours. Read only.">
                <Stack gap={2}>
                  <Grid cols={3}>
                    <Fact id="txtPhilosophyCredits" label="Philosophy Credits" value={String(credits.philosophy)} />
                    <Fact id="txtTheologyCredits" label="Theology Credits" value={String(credits.theology)} />
                    <Fact id="txtTotalCredits" label="Total Credits" value={String(credits.total)} />
                  </Grid>
                  {detail.courses.map((course) => (
                    <Text key={course.courseCode} size="xs">{joinFilled([`${course.courseCode} ${course.title}`, course.areaName, `${String(course.creditsEarned)} Credits`, course.grade ?? course.passFail], ' · ')}</Text>
                  ))}
                  <Show when={detail.courses.length === 0}><Text size="xs" tone="muted">No completed course yet.</Text></Show>
                </Stack>
              </SecondaryCard>
            </Show>
            <Show when={dimension.id === 4}>
              <SecondaryCard id="cardInternshipEvaluations" title="Internship Evaluations" description="Reviewed supervisor evaluations attached to this evaluation. Read only.">
                <Stack gap={2}>
                  {detail.pastoral.map((placement) => (
                    <TertiaryCard key={placement.id} id={`cardPlacement${intToText(placement.id)}`}>
                      <Text weight="semibold">{joinFilled([placement.siteName, PASTORAL_TYPE_LABEL[placement.evaluationType]], ' · ')}</Text>
                      <Text size="xs" tone="muted">Reviewed {formatDate(placement.reviewedAt)}: {placement.overallComment}</Text>
                    </TertiaryCard>
                  ))}
                  <Show when={detail.pastoral.length === 0}><Text size="xs" tone="muted">No reviewed internship is attached yet.</Text></Show>
                </Stack>
              </SecondaryCard>
            </Show>
            <FormGrid cols={2}>
              {criteriaOf(detail, dimension.id).map((criterion, criterionIndex) => (
                <FormSelect
                  key={criterion.id}
                  control={control}
                  id={`ddlRating${dimension.name}${intToText(criterionIndex)}`}
                  name={`dimensions.${index}.ratings.${criterionIndex}.rating`}
                  label={criterion.prompt}
                  placeholder="Select rating"
                  options={ratings}
                  searchable={false}
                />
              ))}
              <FormSpan>
                <FormTextarea control={control} id={`txta${dimension.name}Strengths`} name={`dimensions.${index}.strengths`} label="Strengths" placeholder="Enter strengths" rows={3} maxLength={EVALUATION_FIELD_LIMITS.narrative} />
              </FormSpan>
              <FormSpan>
                <FormTextarea control={control} id={`txta${dimension.name}Growth`} name={`dimensions.${index}.growth`} label="Areas For Growth" placeholder="Enter areas for growth" rows={3} maxLength={EVALUATION_FIELD_LIMITS.narrative} />
              </FormSpan>
            </FormGrid>
          </Stack>
        </FormSection>
      ))}
      <FormSection id="sectionGoals" title="Development Goals" icon={<Icon as={ListTodo} />}>
        <Stack gap={3}>
          <Fact id="txtLastYearGoals" label="Last Year's Goals (For Review)" value={evaluation.lastGoals} multiline />
          <FormTextarea control={control} id="txtaGoals" name="goals" label="Goals For The Coming Year" placeholder="Enter goals for the coming year" rows={3} maxLength={EVALUATION_FIELD_LIMITS.goals} />
        </Stack>
      </FormSection>
      <Show when={editable}>
        <FormActions variant="inline">
          <Button id="btnSaveDraft" type="submit" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
          <Tooltip content={evaluation.canSubmit ? '' : SUBMIT_BLOCKED}>
            <Button id="btnSubmitForReview" variant="success" startIcon={<Icon as={Send} />} disabled={!evaluation.canSubmit} loading={submitDraft.isPending} onClick={handleSubmitForReview}>Submit For Review</Button>
          </Tooltip>
          <Button id="btnCancelDraft" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset(toDraftValues(detail)) }}>Cancel</Button>
        </FormActions>
      </Show>
    </Form>
  )
  //#endregion
}
