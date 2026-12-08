import { useEffect, useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import { Button, Icon, Modal, UnsavedChangesDialog } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useInviteJobs, useInviteToApply } from '../../hooks/useTalent'
import type { InviteFormValues } from '../../types/Talent.types'
import { EMPTY_INVITE, inviteJobOptions, toInvitationInput, toInviteJobQuery } from '../../utils/talentUtils'
import { TALENT_HINTS, TALENT_LIMITS, inviteSchema } from '../../validators/Talent.validator'

export interface InviteToApplyModalProps {
  /** The person to invite (the account id); null keeps the dialog closed. */
  seekerId: number | null
  /** The person's name, shown under the title until the invite form names them. */
  seekerName: string
  pageTitle: string
  onClose: () => void
}

interface InviteFormProps extends Omit<InviteToApplyModalProps, 'seekerId' | 'seekerName'> {
  seekerId: number
  /** Cancel with unsaved changes asks first. */
  onDirtyChange: (dirty: boolean) => void
  onCancel: () => void
}

/**
 * The job (one of the unit's Open jobs, searched on the server through `GetInviteJobs`; a job that cannot be chosen is disabled with its reason) and the
 * optional note with its character count. A refused invite (404, 409 (also -14, a job shown only to
 * chosen groups, JP8), 422, 429) stays in the dialog with the API's message.
 */
function InviteForm({ seekerId, pageTitle, onClose, onDirtyChange, onCancel }: InviteFormProps) {
  //#region Hooks
  const invite = useInviteToApply()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [jobSearch, setJobSearch] = useState('')
  const debouncedJobSearch = useDebounce(jobSearch, appConfig.searchDebounceMs)
  const jobs = useInviteJobs(toInviteJobQuery(seekerId, debouncedJobSearch))
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<InviteFormValues>({ resolver: zodResolver(inviteSchema), defaultValues: EMPTY_INVITE })
  //#endregion

  //#region Functions
  const jobOptions = useMemo(() => inviteJobOptions(jobs.data?.page.items), [jobs.data])
  //#endregion

  //#region Effects
  useEffect(() => { onDirtyChange(isDirty) }, [isDirty, onDirtyChange])
  //#endregion

  //#region Handlers
  const onValid = async (values: InviteFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await invite.mutateAsync(toInvitationInput(seekerId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<InviteFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formInviteToApply" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError ?? (jobs.error ? errorMessage(jobs.error) : undefined)} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Text tone="muted">{TALENT_HINTS.inviteJobs}</Text>
      <FormSelect control={control} id="ddlInviteJob" name="jobId" label="Job" placeholder="Select job" options={jobOptions} onSearch={setJobSearch} loading={jobs.isFetching} required />
      <FormTextarea control={control} id="txtaInviteMessage" name="message" label="Message" hint={TALENT_HINTS.inviteMessage} rows={4} maxLength={TALENT_LIMITS.message} showCount placeholder="Enter message" />
      <FormRequiredNote id="txtInviteRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSendInvitation" type="submit" variant="primary" loading={isSubmitting}>Send Invitation</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelInvitation" variant="outline" onClick={onCancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Invite To Apply" (PHASE.md JP7 T3, D7-6): the poster invites one person in reach to apply for one Open job of the unit. Used only by Talent Profile. */
export function InviteToApplyModal({ seekerId, seekerName, pageTitle, onClose }: InviteToApplyModalProps) {
  //#region States
  const [dirty, setDirty] = useState(false)
  const [asking, setAsking] = useState(false)
  //#endregion

  //#region Handlers
  const close = () => {
    setDirty(false)
    setAsking(false)
    onClose()
  }

  const cancel = () => {
    if (dirty) setAsking(true)
    else close()
  }
  //#endregion

  //#region Render
  return (
    <>
      <Modal id="dlgInviteToApply" open={seekerId !== null} onClose={cancel} title="Invite To Apply" description={seekerName}>
        {seekerId !== null ? <InviteForm key={seekerId} seekerId={seekerId} pageTitle={pageTitle} onClose={close} onDirtyChange={setDirty} onCancel={cancel} /> : null}
      </Modal>
      <UnsavedChangesDialog id="dlgDiscardInvitation" open={asking} onConfirm={close} onCancel={() => { setAsking(false) }} />
    </>
  )
  //#endregion
}
