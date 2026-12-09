import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { CheckCheck, ClipboardCheck, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormSection, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Show } from '@app/components/layout'
import { Badge, Button, EmptyState, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMarkReviewed } from '../../hooks/useInternships'
import type { Placement, ReviewValues, SupervisorEvaluation } from '../../types/Internships.types'
import { EVALUATION_FINAL, PLACEMENT_STATUS } from '../../utils/internshipsUtils'
import { INTERNSHIP_FIELD_LIMITS, reviewSchema } from '../../validators/Internships.validator'

const TITLE = 'Admin Review'
const EMPTY: ReviewValues = { comment: '', attachToEvaluation: true }

/** Admin Review of the final supervisor evaluation: a comment and, when ticked, the evaluation is attached to the annual evaluation (Pastoral dimension). */
export function ReviewTab({ placement, evaluations }: { placement: Placement; evaluations: SupervisorEvaluation[] }) {
  //#region Hooks
  const review = useMarkReviewed()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<ReviewValues>({ resolver: zodResolver(reviewSchema), mode: 'onBlur', defaultValues: EMPTY })
  //#endregion

  //#region Effects
  useEffect(() => { reset(EMPTY) }, [placement.id, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    review.mutate({ id: placement.id, comment: values.comment.trim(), attach: values.attachToEvaluation }, {
      onSuccess: (result) => { notify.result(TITLE, result) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  if (placement.status === PLACEMENT_STATUS.reviewed) {
    const final = evaluations.find((evaluation) => evaluation.evaluationType === EVALUATION_FINAL)
    return (
      <SecondaryCard id="cardPlacementReview" title={TITLE} actions={final?.attachedEvaluationId ? <Badge tone="success">Attached To The Annual Evaluation</Badge> : <Badge>Not Attached</Badge>}>
        <Grid cols={2}>
          <Fact id="txtReviewedOn" label="Reviewed On" value={formatDate(final?.reviewedAt)} />
          <Fact id="txtReviewComment" label="Comment" value={placement.reviewComment ?? ''} multiline />
        </Grid>
      </SecondaryCard>
    )
  }
  return (
    <Show
      when={placement.status === PLACEMENT_STATUS.finalSubmitted && placement.canManage}
      fallback={(
        <SecondaryCard id="cardPlacementReview" title={TITLE}>
          <EmptyState icon={<Icon as={ClipboardCheck} size="lg" />} title="Not Ready For Review" description={placement.canManage ? 'The review opens when the final supervisor evaluation is in.' : 'The Admin reviews the final supervisor evaluation.'} />
        </SecondaryCard>
      )}
    >
      <Form id="formPlacementReview" onSubmit={(e) => { void submit(e) }} submitting={review.isPending}>
        <FormSection id="sectionPlacementReview" title={TITLE} icon={<Icon as={ClipboardCheck} />} description="Read the final supervisor evaluation, then mark it reviewed.">
          <FormTextarea control={control} id="txtaReviewComment" name="comment" label="Comment" placeholder="Enter comment" rows={4} maxLength={INTERNSHIP_FIELD_LIMITS.comment} showCount required />
          <FormCheckbox control={control} id="chkAttachToEvaluation" name="attachToEvaluation" label="Attach To Annual Evaluation (Pastoral Dimension)" hint="It is then shown in the Pastoral section of the evaluation and on the seminarian's profile." />
        </FormSection>
        <FormActions variant="inline">
          <Button id="btnMarkReviewed" type="submit" startIcon={<Icon as={CheckCheck} />} loading={review.isPending}>Mark Reviewed</Button>
          <Button id="btnCancelReview" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset(EMPTY) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Show>
  )
  //#endregion
}
