import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { BookOpen, Briefcase, GraduationCap, HeartHandshake, ListTodo, Save, Send, UserRound, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection, FormSelect, FormSpan, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard, TertiaryCard, Tooltip } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useEvaluationChange } from '../../hooks/useEvaluations'
import { evaluationsService } from '../../services/evaluationsService'
import type { DraftInput, DraftValues, EvaluationDetail } from '../../types/Evaluations.types'
import { ratingOptions, toDraftInput, toDraftValues } from '../../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, draftSchema } from '../../validators/Evaluations.validator'

const TITLE = 'Evaluation'

const DIMENSION_ICON = { Human: UserRound, Spiritual: HeartHandshake, Intellectual: GraduationCap, Pastoral: Briefcase } as const

/**
 * The evaluation form of the Settings template: each dimension with a rating per criterion and the two narratives, the academic summary (Intellectual,
 * filled in from Academics, read only), the reviewed internships (Pastoral, read only) and the development goals beside last year's. The Formator edits it
 * while it is a Draft or Sent Back; everyone else reads it.
 */
export function DraftForm({ detail }: { detail: EvaluationDetail }) {
  //#region Hooks
  const save = useEvaluationChange((input: DraftInput) => evaluationsService.saveDraft(detail.id, input))
  const submitDraft = useEvaluationChange((input: DraftInput) => evaluationsService.submit(detail.id, input))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, getValues, formState: { isDirty } } = useForm<DraftValues>({ resolver: zodResolver(draftSchema), mode: 'onBlur', defaultValues: toDraftValues(detail) })
  const editable = detail.permissions.canEditDraft
  const ratings = ratingOptions(detail.template)
  //#endregion

  //#region Effects
  useEffect(() => { reset(toDraftValues(detail)) }, [detail, reset])
  //#endregion

  //#region Handlers
  const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }
  const submit = handleSubmit((values) => { save.mutate(toDraftInput(values), report) }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  const handleSubmitForReview = () => { submitDraft.mutate(toDraftInput(getValues()), report) }
  //#endregion

  //#region Render
  return (
    <Form id="formEvaluationDraft" onSubmit={(e) => { void submit(e) }} dirty={editable && isDirty} submitting={save.isPending || submitDraft.isPending} readOnly={!editable}>
      {detail.template.dimensions.map((dimension, index) => (
        <FormSection key={dimension.name} id={`section${dimension.name}`} title={dimension.name} icon={<Icon as={DIMENSION_ICON[dimension.name as keyof typeof DIMENSION_ICON] ?? BookOpen} />}>
          <Stack gap={4}>
            <Show when={dimension.name === 'Spiritual'}>
              <Alert tone="warning" title="Observable Practice Only">Observable practice only. Never internal-forum content.</Alert>
            </Show>
            <Show when={dimension.name === 'Intellectual'}>
              <SecondaryCard id="cardAcademicSummary" title="Academic Summary" description="Filled in from Academics: completed courses (locked semesters) and credit hours. Read only.">
                <Stack gap={2}>
                  <Grid cols={3}>
                    <Fact id="txtPhilosophyCredits" label="Philosophy Credits" value={intToText(detail.intellectual.credits.philosophy)} />
                    <Fact id="txtTheologyCredits" label="Theology Credits" value={intToText(detail.intellectual.credits.theology)} />
                    <Fact id="txtTotalCredits" label="Total Credits" value={intToText(detail.intellectual.credits.total)} />
                  </Grid>
                  {detail.intellectual.courses.map((course) => (
                    <Text key={course.offeringId} size="xs">{course.code} {course.title} · {course.term} {course.year} · {intToText(course.credits)} Credits · Grade {course.grade}</Text>
                  ))}
                  <Show when={detail.intellectual.courses.length === 0}><Text size="xs" tone="muted">No completed course yet.</Text></Show>
                </Stack>
              </SecondaryCard>
            </Show>
            <Show when={dimension.name === 'Pastoral'}>
              <SecondaryCard id="cardInternshipEvaluations" title="Internship Evaluations" description="Reviewed supervisor evaluations attached to this evaluation. Read only.">
                <Stack gap={2}>
                  {detail.pastoral.map((placement) => (
                    <TertiaryCard key={placement.id} id={`cardPlacement${intToText(placement.id)}`}>
                      <Text weight="semibold">{placement.site} · {placement.term}</Text>
                      <Text size="xs" tone="muted">Reviewed {formatDate(placement.reviewedOn)}: {placement.comment}</Text>
                    </TertiaryCard>
                  ))}
                  <Show when={detail.pastoral.length === 0}><Text size="xs" tone="muted">No reviewed internship is attached yet.</Text></Show>
                </Stack>
              </SecondaryCard>
            </Show>
            <FormGrid cols={2}>
              {dimension.criteria.map((criterion, criterionIndex) => (
                <FormSelect
                  key={criterion}
                  control={control}
                  id={`ddlRating${dimension.name}${intToText(criterionIndex)}`}
                  name={`dimensions.${index}.ratings.${criterionIndex}.rating`}
                  label={criterion}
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
          <Fact id="txtLastYearGoals" label="Last Year's Goals (For Review)" value={detail.lastYearGoals} multiline />
          <FormTextarea control={control} id="txtaGoals" name="goals" label="Goals For The Coming Year" placeholder="Enter goals for the coming year" rows={3} maxLength={EVALUATION_FIELD_LIMITS.goals} />
        </Stack>
      </FormSection>
      <Show when={editable}>
        <FormActions variant="inline">
          <Button id="btnSaveDraft" type="submit" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
          <Tooltip content={detail.permissions.submitBlockedReason ?? ''}>
            <Button id="btnSubmitForReview" variant="success" startIcon={<Icon as={Send} />} disabled={!detail.permissions.canSubmit} loading={submitDraft.isPending} onClick={handleSubmitForReview}>Submit For Review</Button>
          </Tooltip>
          <Button id="btnCancelDraft" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset(toDraftValues(detail)) }}>Cancel</Button>
        </FormActions>
      </Show>
    </Form>
  )
  //#endregion
}
