import { useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useApproveSacramentApplication, useRejectSacramentApplication } from '../../hooks/useSacramentApplications'
import type { SacramentApplicationRow, SacramentRequestDecisionFormValues } from '../../types/Registration.types'
import { sacramentApplicationKindLabel, toSacramentDecisionInput } from '../../utils/registrationUtils'
import { SACRAMENT_REQUEST_FIELD_LIMITS, sacramentDecisionSchema } from '../../validators/Registration.validator'
import type { SacramentDecision } from './SacramentDecisionDialog'

interface ApplicationDecisionFormProps {
  application: SacramentApplicationRow
  decision: SacramentDecision
  pageTitle: string
  onClose: () => void
}

/** The note of the decision (optional for an approval, the required reason of a rejection; the same rules and texts as a register request). A refused decision stays in the form. */
function ApplicationDecisionForm({ application, decision, pageTitle, onClose }: ApplicationDecisionFormProps) {
  //#region Hooks
  const approve = useApproveSacramentApplication()
  const reject = useRejectSacramentApplication()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isReject = decision === 'reject'
  const schema = useMemo(() => sacramentDecisionSchema(isReject), [isReject])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SacramentRequestDecisionFormValues>({ resolver: zodResolver(schema), defaultValues: { note: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: SacramentRequestDecisionFormValues) => {
    setFormError(undefined)
    try {
      const input = toSacramentDecisionInput(application.id, values)
      notify.result(pageTitle, isReject ? await reject.mutateAsync(input) : await approve.mutateAsync(input))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SacramentRequestDecisionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSacramentApplicationDecision" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Stack gap={1}>
        <Text weight="semibold">{`${sacramentApplicationKindLabel(application.kind)} For ${application.memberName}`}</Text>
        <Text tone="muted">{`${application.familyName}${application.familyCode ? ` (${application.familyCode})` : ''}`}</Text>
        <Text tone="muted">{`Preferred Date: ${formatDate(application.preferredDate) || '-'}`}</Text>
        <Text>{application.notes ?? ''}</Text>
      </Stack>
      <FormTextarea
        control={control}
        id="txtaSacramentApplicationDecisionNote"
        name="note"
        label={isReject ? 'Reason' : 'Note'}
        required={isReject}
        placeholder={isReject ? 'Enter reason' : 'Enter note'}
        hint="The head of the family receives it in a notification."
        rows={4}
        maxLength={SACRAMENT_REQUEST_FIELD_LIMITS.note}
      />
      <FormRequiredNote id="txtSacramentApplicationDecisionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button
          startIcon={<Icon as={Check} />}
          id={isReject ? 'btnRejectSacramentApplication' : 'btnApproveSacramentApplication'}
          type="submit"
          variant={isReject ? 'danger' : 'primary'}
          loading={isSubmitting}
        >
          {isReject ? 'Reject' : 'Approve'}
        </Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSacramentApplicationDecision" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface SacramentApplicationDecisionDialogProps {
  /** The application to decide; null closes the dialog. */
  application: SacramentApplicationRow | null
  decision: SacramentDecision
  pageTitle: string
  onClose: () => void
}

/** "Approve Application" / "Reject Application" of the Sacrament Applications grid: the application, and the note sent to the head of the family. */
export function SacramentApplicationDecisionDialog({ application, decision, pageTitle, onClose }: SacramentApplicationDecisionDialogProps) {
  return (
    <Modal id="dlgSacramentApplicationDecision" open={application !== null} onClose={onClose} title={decision === 'reject' ? 'Reject Application' : 'Approve Application'}>
      {application && <ApplicationDecisionForm key={`${decision}-${String(application.id)}`} application={application} decision={decision} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
