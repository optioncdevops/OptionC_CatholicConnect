import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useJoinNovena, useUpdateNovenaJoin } from '../../hooks/useNovenas'
import type { Novena, NovenaJoinFormValues } from '../../types/Novena.types'
import { toJoinFormValues, toJoinInput } from '../../utils/novenaUtils'
import { NOVENA_FIELD_LIMITS, novenaJoinSchema } from '../../validators/Novena.validator'

interface NovenaJoinModalProps {
  pageTitle: string
  novena: Novena
  onClose: () => void
}

/** The Join Novena dialog (and Edit for a novena already joined): the daily reminder time and the intention. A refused save stays in the dialog. */
export function NovenaJoinModal({ pageTitle, novena, onClose }: NovenaJoinModalProps) {
  //#region Hooks
  const join = useJoinNovena()
  const update = useUpdateNovenaJoin()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<NovenaJoinFormValues>({ resolver: zodResolver(novenaJoinSchema), defaultValues: toJoinFormValues(novena) })
  //#endregion

  //#region Handlers
  const handleValid = async (v: NovenaJoinFormValues) => {
    setFormError(undefined)
    try {
      const input = toJoinInput(novena.id, v)
      notify.result(pageTitle, novena.isJoined ? await update.mutateAsync(input) : await join.mutateAsync(input))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<NovenaJoinFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgNovenaJoin" open onClose={onClose} title={novena.isJoined ? 'Edit Novena' : 'Join Novena'} description={novena.title} size="md">
      <Form id="formNovenaJoin" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormTextField control={control} id="txtNovenaReminderTime" name="reminderTime" label="Daily Reminder Time" type="time" placeholder="Select reminder time" autoFocus />
        <FormTextarea control={control} id="txtaNovenaIntention" name="intention" label="Your Intention" rows={3} placeholder="Share your intention if you like." maxLength={NOVENA_FIELD_LIMITS.intention} showCount />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveNovenaJoin" type="submit" variant="primary" loading={isSubmitting}>{novena.isJoined ? 'Save' : 'Join'}</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelNovenaJoin" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
