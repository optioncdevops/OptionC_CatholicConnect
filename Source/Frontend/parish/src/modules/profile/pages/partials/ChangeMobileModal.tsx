import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { useUpdateMobile } from '../../hooks/useProfile'
import type { MobileFormValues } from '../../types/Profile.types'
import { mobileSchema } from '../../validators/Profile.validator'

interface ChangeMobileFormProps {
  currentMobile: string | null
  pageTitle: string
  onClose: () => void
}

/** Only the mobile number; a refused save stays in the form with the API's text. */
function ChangeMobileForm({ currentMobile, pageTitle, onClose }: ChangeMobileFormProps) {
  //#region Hooks
  const update = useUpdateMobile()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MobileFormValues>({ resolver: zodResolver(mobileSchema), defaultValues: { mobile: formatUsPhone(currentMobile) } })
  //#endregion

  //#region Handlers
  const handleValid = async (values: MobileFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync({ mobile: values.mobile.trim() }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MobileFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formChangeMobile" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtChangeMobileRequiredNote" placement="inline" />
      <FormGrid cols={1}>
        <FormTextField id="txtChangeMobile" control={control} name="mobile" label="Mobile Number" type="tel" required autoFocus inputFormat="phone" placeholder="Enter mobile number" />
      </FormGrid>
      <Row justify="center" gap={2}>
        <Button startIcon={<Icon as={Save} />} id="btnSaveMobile" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelMobile" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </Row>
    </Form>
  )
  //#endregion
}

export interface ChangeMobileModalProps {
  currentMobile: string | null
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Change Number": the signed-in user changes only their mobile number (the addresses of My Profile are left as they are). */
export function ChangeMobileModal({ currentMobile, open, pageTitle, onClose }: ChangeMobileModalProps) {
  //#region Render
  return (
    <Modal id="dlgChangeMobile" open={open} onClose={onClose} title="Change Number" size="sm">
      {open && <ChangeMobileForm currentMobile={currentMobile} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
