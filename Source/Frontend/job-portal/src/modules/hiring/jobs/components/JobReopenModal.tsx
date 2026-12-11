import { useState } from 'react'
import { RotateCcw, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useReopenJob } from '../hooks/useJobs'
import type { JobReopenFormValues } from '../types/Job.types'
import { toJobReopenInput } from '../utils/jobUtils'
import { jobReopenSchema } from '../validators/Job.validator'
import type { JobPublishTarget } from './JobPublishModal'

export interface JobReopenModalProps {
  /** The closed job to reopen; null keeps the dialog closed. */
  job: JobPublishTarget | null
  pageTitle: string
  onClose: () => void
}

interface JobReopenFormProps extends Omit<JobReopenModalProps, 'job'> {
  jobId: number
}

/** The new closing date of a closed job (today or later). A refused reopen stays in the dialog with the API's message. */
function JobReopenForm({ jobId, pageTitle, onClose }: JobReopenFormProps) {
  //#region Hooks
  const reopen = useReopenJob()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<JobReopenFormValues>({ resolver: zodResolver(jobReopenSchema), defaultValues: { closingDate: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: JobReopenFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await reopen.mutateAsync(toJobReopenInput(jobId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<JobReopenFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formJobReopen" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormTextField control={control} id="dtpJobReopenClosingDate" name="closingDate" label="New Closing Date" type="date" required autoFocus placeholder="Select new closing date" min={todayIsoDate()} />
      <FormRequiredNote id="txtJobReopenRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={RotateCcw} />} id="btnConfirmJobReopen" type="submit" variant="primary" loading={isSubmitting}>Reopen</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelJobReopen" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Reopen Job": opens a closed job again until a new closing date. Used by My Jobs and Job Details. */
export function JobReopenModal({ job, pageTitle, onClose }: JobReopenModalProps) {
  //#region Render
  return (
    <Modal id="dlgJobReopen" open={job !== null} onClose={onClose} title="Reopen Job" description={job?.title}>
      {job ? <JobReopenForm key={job.id} jobId={job.id} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
