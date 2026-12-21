import { useState } from 'react'
import { Eye, Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { joinDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePublishJob } from '../hooks/useJobs'
import type { JobPublishFormValues } from '../types/Job.types'
import { INITIAL_JOB_PUBLISH, isUnprocessable, toJobPublishInput } from '../utils/jobUtils'
import { JOB_PUBLISH_WHEN, JOB_PUBLISH_WHEN_OPTIONS, jobPublishSchema } from '../validators/Job.validator'

/** The job the Publish dialog is for. */
export interface JobPublishTarget {
  id: number
  title: string
}

export interface JobPublishModalProps {
  /** The job to publish; null keeps the dialog closed. */
  job: JobPublishTarget | null
  pageTitle: string
  onClose: () => void
  /** Called after the API published or scheduled the job (the dialog has already shown the API's message). */
  onPublished?: (id: number) => void
  /**
   * Given when the job can be edited: after a refusal with 422 (no audience, places that can no longer be chosen, or another fixable field; the API's message is
   * shown unchanged) the dialog offers Go To Who Can See It, which calls this (the caller closes the dialog and opens the step).
   */
  onAudience?: () => void
}

interface JobPublishFormProps extends Omit<JobPublishModalProps, 'job'> {
  jobId: number
}

/**
 * Now, or a date and time in the future (a scheduled job opens to seekers then). A refused publish stays in the dialog with the API's message; a job without an
 * a 422 refusal is offered the Who Can See It step when the caller gives `onAudience`.
 */
function JobPublishForm({ jobId, pageTitle, onClose, onPublished, onAudience }: JobPublishFormProps) {
  //#region Hooks
  const publish = usePublishJob()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [unprocessable, setUnprocessable] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<JobPublishFormValues>({ resolver: zodResolver(jobPublishSchema), defaultValues: INITIAL_JOB_PUBLISH })
  const when = useWatch({ control, name: 'when' })
  //#endregion

  //#region Handlers
  const onValid = async (values: JobPublishFormValues) => {
    setFormError(undefined)
    setUnprocessable(false)
    try {
      notify.result(pageTitle, await publish.mutateAsync(toJobPublishInput(jobId, values)))
      onClose()
      onPublished?.(jobId)
    } catch (e) {
      setFormError(errorMessage(e))
      setUnprocessable(isUnprocessable(e))
    }
  }

  const onInvalid = (errors: FieldErrors<JobPublishFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formJobPublish" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormRadioGroup control={control} id="rdoJobPublishWhen" name="when" legend="Publish" options={JOB_PUBLISH_WHEN_OPTIONS} />
      <Show when={when === JOB_PUBLISH_WHEN.later}>
        <FormTextField control={control} id="dtpJobPublishAt" name="publishAt" label="Publish At" type="datetime-local" autoFocus placeholder="Select publish at" min={joinDateTime(todayIsoDate(), '00:00')} />
      </Show>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnConfirmJobPublish" type="submit" variant="primary" loading={isSubmitting}>Publish</Button>
        <Show when={unprocessable && onAudience}>
          <Button startIcon={<Icon as={Eye} />} id="btnGoToJobAudience" variant="outline" disabled={isSubmitting} onClick={onAudience}>Go To Who Can See It</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelJobPublish" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Publish Job": opens the job to seekers now or schedules it (Draft or Scheduled jobs). Used by My Jobs, Job Details and the job form. */
export function JobPublishModal({ job, pageTitle, onClose, onPublished, onAudience }: JobPublishModalProps) {
  //#region Render
  return (
    <Modal id="dlgJobPublish" open={job !== null} onClose={onClose} title="Publish Job" description={job?.title}>
      {job ? <JobPublishForm key={job.id} jobId={job.id} pageTitle={pageTitle} onClose={onClose} onPublished={onPublished} onAudience={onAudience} /> : null}
    </Modal>
  )
  //#endregion
}
