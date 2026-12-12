import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddAIPlatformKey, useAIKeyProviders } from '../../hooks/useAIKeys'
import type { AIPlatformKeyFormValues } from '../../types/AIKey.types'
import { emptyAIPlatformKey, providerOptions, toPlatformKeyInput } from '../../utils/aiKeyUtils'
import { AI_KEY_FIELD_LIMITS, aiPlatformKeySchema } from '../../validators/AIKey.validator'
import { AIKeyLimitFields } from './AIKeyLimitFields'

interface PlatformKeyFormProps {
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the provider, a label, the key, and the models and token limit of the key (the limit is shared by every customer linked to the key). The key is write-only: it is typed in a password field, sent once, cleared after every attempt (so it never stays in the form)
 * and never shown back. A refused save (provider not active, label in use) stays in the form with the API's message.
 */
function PlatformKeyForm({ pageTitle, onClose }: PlatformKeyFormProps) {
  //#region Hooks
  const providers = useAIKeyProviders()
  const add = useAddAIPlatformKey()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<AIPlatformKeyFormValues>({ resolver: zodResolver(aiPlatformKeySchema), defaultValues: emptyAIPlatformKey() })
  const providerId = useWatch({ control, name: 'providerId' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIPlatformKeyFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await add.mutateAsync(toPlatformKeyInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    } finally {
      setValue('apiKey', '')
    }
  }

  const handleInvalid = (errors: FieldErrors<AIPlatformKeyFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAIPlatformKey" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSelect
        id="ddlPlatformKeyProvider"
        control={control}
        name="providerId"
        label="Provider"
        required
        placeholder="Select provider"
        loading={providers.isLoading}
        loadError={providers.error ? errorMessage(providers.error) : undefined}
        options={providerOptions(providers.data ?? [])}
      />
      <FormTextField id="txtPlatformKeyLabel" control={control} name="label" label="Label" required autoFocus placeholder="Enter label" maxLength={AI_KEY_FIELD_LIMITS.label} autoComplete="off" hint="A name staff recognize the key by. It must be new for the provider." />
      <FormTextField
        id="txtPlatformKeyValue"
        control={control}
        name="apiKey"
        label="API Key"
        required
        type="password"
        placeholder="Enter API key"
        autoComplete="off"
        maxLength={AI_KEY_FIELD_LIMITS.apiKey}
        hint="Write-only: the key is encrypted by the server and never shown again."
      />
      <AIKeyLimitFields control={control} setValue={setValue} providerId={providerId} pageTitle={pageTitle} />
      <FormRequiredNote id="txtPlatformKeyRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAIPlatformKey" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAIPlatformKey" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AIPlatformKeyModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Add Platform Key": a key bought by the platform, used by the customers that are pointed at it. The form is built only while the dialog is open, so a typed key never outlives it. */
export function AIPlatformKeyModal({ open, pageTitle, onClose }: AIPlatformKeyModalProps) {
  //#region Render
  return (
    <Modal id="dlgAIPlatformKey" open={open} onClose={onClose} title="Add Platform Key">
      {open ? <PlatformKeyForm pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
