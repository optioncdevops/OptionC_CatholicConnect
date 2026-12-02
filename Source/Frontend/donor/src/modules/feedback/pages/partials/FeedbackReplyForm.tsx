import { useState } from 'react'
import { Reply, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions } from '@app/components/form'
import { FormTextarea } from '@app/components/formControls'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useReplyFeedback } from '../../hooks/useFeedback'
import type { FeedbackReplyFormValues } from '../../types/Feedback.types'
import { emptyReply, toReplyInput } from '../../utils/feedbackUtils'
import { FEEDBACK_FIELD_LIMITS, feedbackReplySchema } from '../../validators/Feedback.validator'

export interface FeedbackReplyFormProps {
  feedbackId: number
  pageTitle: string
  /** Called after a successful reply and on Cancel: the caller hides the form. */
  onClose: () => void
}

/** The Admin's reply to one feedback (legacy reply box): the text (1 to 500 characters, with its counter), Reply and Cancel. */
export function FeedbackReplyForm({ feedbackId, pageTitle, onClose }: FeedbackReplyFormProps) {
  //#region Hooks
  const reply = useReplyFeedback()
  //#endregion

  //#region States
  const key = idToText(feedbackId)
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FeedbackReplyFormValues>({ resolver: zodResolver(feedbackReplySchema), defaultValues: emptyReply() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: FeedbackReplyFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await reply.mutateAsync(toReplyInput(feedbackId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FeedbackReplyFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id={`formReply${key}`} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextarea
        id={`txtaReply${key}`}
        control={control}
        name="response"
        label="Reply"
        required
        autoFocus
        placeholder="Enter reply"
        maxLength={FEEDBACK_FIELD_LIMITS.reply}
        showCount
      />
      <FormActions variant="inline">
        <Button id={`btnReply${key}`} type="submit" variant="primary" startIcon={<Icon as={Reply} />} loading={isSubmitting}>Reply</Button>
        <Button id={`btnCancelReply${key}`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
