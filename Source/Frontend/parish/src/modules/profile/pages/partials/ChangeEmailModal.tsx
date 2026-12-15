import { useEffect, useState, type FormEvent } from 'react'
import { RefreshCw, Save, Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormOtpField, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useChangeEmail, useSendEmailChangeCode } from '../../hooks/useProfile'
import type { ChangeEmailFormValues } from '../../types/Profile.types'
import { PROFILE_EMAIL_CODE_RESEND_SECONDS, PROFILE_FIELD_LIMITS, changeEmailSchema } from '../../validators/Profile.validator'

interface ChangeEmailFormProps {
  pageTitle: string
  onClose: () => void
}

/** HTTP 200: the API mailed the code (a 102 "could not be sent" stays on the first step). */
const CODE_SENT_STATUS = 200
const ONE_SECOND_MS = 1000

/**
 * Two steps: (1) the new sign-in email and Send OTP, which mails a six-digit code to that NEW address; (2) the code and Save. The email is locked once the
 * code is sent (the code belongs to that address); Resend OTP is offered after the API's one-minute wait. A refusal stays in the form with the API's text.
 */
function ChangeEmailForm({ pageTitle, onClose }: ChangeEmailFormProps) {
  //#region Hooks
  const sendCode = useSendEmailChangeCode()
  const change = useChangeEmail()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [codeSent, setCodeSent] = useState(false)
  const [secondsLeft, setSecondsLeft] = useState(0)
  //#endregion

  //#region Form
  const { control, handleSubmit, trigger, getValues, getFieldState, setValue, formState: { isSubmitting } } = useForm<ChangeEmailFormValues>({ resolver: zodResolver(changeEmailSchema), defaultValues: { email: '', code: '' } })
  //#endregion

  //#region Effects
  useEffect(() => {
    if (secondsLeft <= 0) return undefined
    const timer = setTimeout(() => { setSecondsLeft((value) => value - 1) }, ONE_SECOND_MS)
    return () => { clearTimeout(timer) }
  }, [secondsLeft])
  //#endregion

  //#region Handlers
  const handleSendCode = async () => {
    setFormError(undefined)
    if (!(await trigger('email'))) {
      notify.error(pageTitle, collectFieldErrorMessages<ChangeEmailFormValues>({ email: getFieldState('email').error }))
      return
    }
    try {
      const result = await sendCode.mutateAsync({ email: getValues('email').trim() })
      notify.result(pageTitle, result)
      if (result.statusCode === CODE_SENT_STATUS) {
        setValue('code', '')
        setCodeSent(true)
        setSecondsLeft(PROFILE_EMAIL_CODE_RESEND_SECONDS)
      } else {
        setFormError(result.statusMessage)
      }
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleValid = async (values: ChangeEmailFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await change.mutateAsync({ email: values.email.trim(), code: values.code.trim() }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ChangeEmailFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleSubmitForm = (e: FormEvent<HTMLFormElement>) => {
    if (codeSent) {
      void handleSubmit(handleValid, handleInvalid)(e)
      return
    }
    e.preventDefault()
    void handleSendCode()
  }
  //#endregion

  //#region Render
  return (
    <Form id="formChangeEmail" onSubmit={handleSubmitForm} error={formError} errorTitle={pageTitle}>
      <Alert tone="info" title="This Is Your Sign-In Email">
        {codeSent ? 'Enter the 6-digit code sent to your new email, then save. After the change, sign in with the new email.' : 'Enter your new email and send the code to it. After the change, sign in with the new email.'}
      </Alert>
      <FormRequiredNote id="txtChangeEmailRequiredNote" placement="inline" />
      <FormGrid cols={1}>
        <FormTextField id="txtNewEmail" control={control} name="email" label="New Email" type="email" required autoFocus={!codeSent} disabled={codeSent} maxLength={PROFILE_FIELD_LIMITS.email} placeholder="Enter new email" />
        {codeSent && <FormOtpField id="txtEmailCode" control={control} name="code" label="Verification Code" required autoFocus length={PROFILE_FIELD_LIMITS.emailCode} />}
      </FormGrid>
      {codeSent && (
        <Row justify="end">
          <Button id="btnResendEmailCode" size="sm" variant="ghost" startIcon={<Icon as={RefreshCw} />} disabled={secondsLeft > 0 || isSubmitting} loading={sendCode.isPending} onClick={() => { void handleSendCode() }}>
            {secondsLeft > 0 ? `Resend OTP In ${String(secondsLeft)}s` : 'Resend OTP'}
          </Button>
        </Row>
      )}
      <Row justify="center" gap={2}>
        {codeSent
          ? <Button startIcon={<Icon as={Save} />} id="btnSaveEmail" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          : <Button startIcon={<Icon as={Send} />} id="btnSendEmailCode" type="submit" variant="primary" loading={sendCode.isPending}>Send OTP</Button>}
        <Button startIcon={<Icon as={X} />} id="btnCancelEmail" variant="outline" onClick={onClose} disabled={isSubmitting || sendCode.isPending}>Cancel</Button>
      </Row>
    </Form>
  )
  //#endregion
}

export interface ChangeEmailModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Change Email": the signed-in user changes their own sign-in email, proving the new address with a code mailed to it. */
export function ChangeEmailModal({ open, pageTitle, onClose }: ChangeEmailModalProps) {
  //#region Render
  return (
    <Modal id="dlgChangeEmail" open={open} onClose={onClose} title="Change Email" size="md">
      {open && <ChangeEmailForm pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
