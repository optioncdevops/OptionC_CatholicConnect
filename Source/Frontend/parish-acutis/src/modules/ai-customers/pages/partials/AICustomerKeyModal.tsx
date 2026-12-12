import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAddAICustomerKey, useAIPlatformKeys, useAIProviderModels, useAIProviders } from '../../hooks/useAICustomers'
import type { AICustomerKeyDraft, AICustomerKeyFormValues } from '../../types/AICustomer.types'
import { AI_CUSTOMER_KEY_TYPE_OPTIONS, emptyAICustomerKey, platformKeyOptions, providerOptions, toKeyDraft } from '../../utils/aiCustomerUtils'
import { AI_CUSTOMER_FIELD_LIMITS, AI_CUSTOMER_KEY_TYPE, aiCustomerKeySchema } from '../../validators/AICustomer.validator'
import { AICustomerKeyLimitFields } from './AICustomerKeyLimitFields'

interface KeyFormProps {
  /** The saved customer (the key is saved at once); undefined on the Add page, where the key is handed back as a pending row. */
  accountId?: number
  /** The platform keys the customer already has (saved or pending): they are not offered again. */
  linkedKeyIds: readonly number[]
  pageTitle: string
  onAddPending: (key: AICustomerKeyDraft) => void
  onClose: () => void
}

/**
 * The fields of the dialog: the kind of key, then an own key (provider, label, key, and its models and token limit) or a platform key (the choice; its limit and models belong to the key). The key is write-only: it is typed in a password field, sent once (Edit page) or
 * handed to the page as a pending row (Add page), cleared after every attempt and never shown back. A refused save stays in the form with the API's message.
 */
function KeyForm({ accountId, linkedKeyIds, pageTitle, onAddPending, onClose }: KeyFormProps) {
  //#region Hooks
  const providers = useAIProviders()
  const platformKeys = useAIPlatformKeys()
  const add = useAddAICustomerKey()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<AICustomerKeyFormValues>({ resolver: zodResolver(aiCustomerKeySchema), defaultValues: emptyAICustomerKey() })
  const [keyType, providerId] = useWatch({ control, name: ['keyType', 'providerId'] })
  const providerModels = useAIProviderModels(toPositiveInt(providerId) ?? 0)
  //#endregion

  //#region Handlers
  const handleValid = async (values: AICustomerKeyFormValues) => {
    setFormError(undefined)
    const key = toKeyDraft(values, providers.data ?? [], platformKeys.data ?? [], providerModels.data ?? [])
    if (accountId === undefined) {
      onAddPending(key)
      onClose()
      return
    }
    try {
      notify.result(pageTitle, await add.mutateAsync({ accountId, key }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    } finally {
      setValue('apiKey', '')
    }
  }

  const handleInvalid = (errors: FieldErrors<AICustomerKeyFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAICustomerKey" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRadioGroup id="rdoAICustomerKeyType" control={control} name="keyType" legend="Key Type" inline options={[...AI_CUSTOMER_KEY_TYPE_OPTIONS]} />
      <Show
        when={keyType === AI_CUSTOMER_KEY_TYPE.own}
        fallback={
          <FormSelect
            id="ddlAICustomerPlatformKey"
            control={control}
            name="platformCredentialId"
            label="Platform Key"
            required
            placeholder="Select platform key"
            loading={platformKeys.isLoading}
            loadError={platformKeys.error ? errorMessage(platformKeys.error) : undefined}
            options={platformKeyOptions(platformKeys.data ?? [], linkedKeyIds)}
            hint="A platform key is shared: the customer uses it until you unlink it."
          />
        }
      >
        <FormSelect
          id="ddlAICustomerKeyProvider"
          control={control}
          name="providerId"
          label="Provider"
          required
          placeholder="Select provider"
          loading={providers.isLoading}
          loadError={providers.error ? errorMessage(providers.error) : undefined}
          options={providerOptions(providers.data ?? [])}
          hint="A new own key replaces only the active own key of the same provider."
        />
        <FormTextField id="txtAICustomerKeyLabel" control={control} name="label" label="Label" autoFocus placeholder="Enter label" maxLength={AI_CUSTOMER_FIELD_LIMITS.keyLabel} autoComplete="off" hint="Leave empty to use the default label." />
        <FormTextField
          id="txtAICustomerKeyValue"
          control={control}
          name="apiKey"
          label="API Key"
          required
          type="password"
          placeholder="Enter API key"
          autoComplete="off"
          maxLength={AI_CUSTOMER_FIELD_LIMITS.apiKey}
          hint="Write-only: the key is encrypted by the server and never shown again."
        />
        <AICustomerKeyLimitFields control={control} setValue={setValue} providerId={providerId} pageTitle={pageTitle} />
      </Show>
      <FormRequiredNote id="txtAICustomerKeyRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAICustomerKey" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAICustomerKey" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AICustomerKeyModalProps extends Omit<KeyFormProps, 'onClose'> {
  open: boolean
  onClose: () => void
}

/**
 * "Add Key": an own key of the customer or a platform key linked to it. The form is built only while the dialog is open, so a typed key never outlives it. On the Edit page the key is saved at
 * once; on the Add page it is handed back as a pending row that is saved after the customer.
 */
export function AICustomerKeyModal({ open, accountId, linkedKeyIds, pageTitle, onAddPending, onClose }: AICustomerKeyModalProps) {
  //#region Render
  return (
    <Modal id="dlgAICustomerKey" open={open} onClose={onClose} title="Add Key" description={accountId === undefined ? 'The key is saved when you save the customer.' : undefined}>
      {open ? <KeyForm accountId={accountId} linkedKeyIds={linkedKeyIds} pageTitle={pageTitle} onAddPending={onAddPending} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
