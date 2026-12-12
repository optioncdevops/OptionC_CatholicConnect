import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddAICustomerKey, useAIAccountKeys, useAICustomer, useAIProviders, useCreateAICustomer, useUpdateAICustomer } from '../hooks/useAICustomers'
import type { AICustomerFormValues, AICustomerKeyDraft, AICustomerKeyRow, AICustomerPendingKey } from '../types/AICustomer.types'
import {
  AI_CUSTOMER_LANGUAGE_OPTIONS, AI_CUSTOMER_PATHS, aiCustomerHasBlockingStatus, aiCustomerIdFromState, aiCustomerTenantTypeLabel, emptyAICustomer, linkedPlatformKeyIds, providerOptions, toCreateInput,
  toFormValues, toKeyRows, toUpdateInput, withPendingKey, withoutPendingKey,
} from '../utils/aiCustomerUtils'
import { AI_CUSTOMER_FIELD_LIMITS, aiCustomerSchema } from '../validators/AICustomer.validator'
import { AICustomerKeyEditModal } from './partials/AICustomerKeyEditModal'
import { AICustomerKeyModal } from './partials/AICustomerKeyModal'
import { AICustomerKeysSection } from './partials/AICustomerKeysSection'
import { AICustomerKeyTestModal } from './partials/AICustomerKeyTestModal'
import { AICustomerModelFields } from './partials/AICustomerModelFields'
import { AICustomerTenantFields } from './partials/AICustomerTenantFields'

/**
 * Add (`/add-ai-customer`) and edit (`/edit-ai-customer`, the id in `location.state`) an AI customer. The kind, diocese and parish are chosen on an add and shown read-only on an edit. The keys are a table
 * of their own (own keys and platform keys, one after another, for a diocese or a parish): on an edit a key is saved at once by its own call; on an add the keys are kept as pending rows and saved
 * one by one, in the order added, after the customer. A key that fails to save shows the API's message, the next ones are still tried, and the person then stays on the edit form of that customer.
 * The models come from the providers of all the keys. The dialogs are drawn outside the customer form (a dialog is a portal and its submit would bubble into this form).
 */
export default function AICustomerFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isEdit = pathname === AI_CUSTOMER_PATHS.edit
  const id = isEdit ? aiCustomerIdFromState(routeState) : undefined
  const access = useFeatureAccess(AI_CUSTOMER_PATHS.list)
  const existing = useAICustomer(id)
  const savedKeys = useAIAccountKeys(id)
  const providers = useAIProviders()
  const create = useCreateAICustomer()
  const update = useUpdateAICustomer()
  const { mutateAsync: addKey } = useAddAICustomerKey()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit AI Customer' : 'Add AI Customer'
  const [formError, setFormError] = useState<string>()
  const [addingKey, setAddingKey] = useState(false)
  const [testing, setTesting] = useState<AICustomerKeyRow | null>(null)
  const [editingKey, setEditingKey] = useState<AICustomerKeyRow | null>(null)
  //#endregion

  //#region Form
  const schema = useMemo(() => aiCustomerSchema(isEdit), [isEdit])
  const values = useMemo(() => (existing.data ? toFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, setValue, getValues, formState: { isDirty, isSubmitting } } = useForm<AICustomerFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyAICustomer(),
    values,
  })
  const [pendingKeys] = useWatch({ control, name: ['pendingKeys'] })
  //#endregion

  //#region Functions
  const consent = existing.data?.consent
  const account = existing.data?.account
  const keyRows = useMemo(() => toKeyRows(savedKeys.data ?? [], pendingKeys), [savedKeys.data, pendingKeys])
  const linkedKeyIds = useMemo(() => linkedPlatformKeyIds(savedKeys.data ?? [], pendingKeys), [savedKeys.data, pendingKeys])
  const hasStaleModels = existing.data?.models.some((model) => model.isStale) ?? false
  const hasInactiveModels = existing.data?.models.some((model) => !model.isStale && !model.isActive) ?? false
  const showStatusReason = isEdit && account !== undefined && aiCustomerHasBlockingStatus(account.status) && account.statusReasonText !== ''
  //#endregion

  //#region Handlers
  /** Keeps a key added on the Add page as a pending row (the typed key stays only in the form state until the customer is saved). */
  const handleAddPending = useCallback((key: AICustomerKeyDraft) => {
    setValue('pendingKeys', withPendingKey(getValues('pendingKeys'), key), { shouldDirty: true })
  }, [getValues, setValue])

  const handleRemovePending = useCallback((seq: number) => {
    setValue('pendingKeys', withoutPendingKey(getValues('pendingKeys'), seq), { shouldDirty: true })
  }, [getValues, setValue])

  const handleTest = useCallback((row: AICustomerKeyRow) => { setTesting(row) }, [])

  const handleEditKey = useCallback((row: AICustomerKeyRow) => { setEditingKey(row) }, [])

  /** Saves the pending keys of the new customer one after another, in the order added; each key's message goes to a toast. A refused key does not stop the next ones. Returns true when every key was saved. */
  const savePendingKeys = async (accountId: number, keys: readonly AICustomerPendingKey[]): Promise<boolean> => {
    let allSaved = true
    for (const key of keys) {
      try {
        notify.result(pageTitle, await addKey({ accountId, key }))
      } catch (e) {
        allSaved = false
        notify.failure(pageTitle, e)
      }
    }
    return allSaved
  }

  const handleValid = async (formValues: AICustomerFormValues) => {
    setFormError(undefined)
    try {
      if (isEdit) {
        if (id === undefined) return
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(id, formValues)))
      } else {
        const created = await create.mutateAsync(toCreateInput(formValues))
        notify.result(pageTitle, created)
        const allSaved = await savePendingKeys(created.data, formValues.pendingKeys)
        setValue('pendingKeys', [])
        if (!allSaved) {
          void navigate(AI_CUSTOMER_PATHS.edit, { state: { id: created.data }, replace: true })
          return
        }
      }
      void navigate(AI_CUSTOMER_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AICustomerFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(AI_CUSTOMER_PATHS.list) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={AI_CUSTOMER_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={AI_CUSTOMER_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Show when={showStatusReason}>
        <Alert tone="warning" title={pageTitle}>{account?.statusReasonText}</Alert>
      </Show>
      <Form id="formAICustomer" readOnly={!access.canWrite} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCustomer" title="Customer">
          <FormGrid cols={3}>
            <Show
              when={isEdit}
              fallback={<AICustomerTenantFields control={control} />}
            >
              <Fact id="txtCustomerType" label="Customer Type" value={account ? aiCustomerTenantTypeLabel(account.tenantType) : undefined} />
              <Fact id="txtCustomerDiocese" label="Diocese" value={account?.dioceseName} />
              <Show when={account?.parishName}>
                <Fact id="txtCustomerParish" label="Parish" value={account?.parishName} />
              </Show>
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionSwitches" title="Switches">
          <FormGrid cols={3}>
            <FormSwitch id="chkEnabled" control={control} name="isEnabled" label="Enabled" fieldAligned description="Turns the assistant on or off for this customer." />
            <FormSwitch id="chkAllowAllUsers" control={control} name="allowAllUsers" label="Allow All Users" fieldAligned description="When off, choose the allowed users on the Users page after saving." />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAssistant" title="Assistant">
          <FormGrid cols={3}>
            <FormTextField id="txtAssistantName" control={control} name="assistantName" label="Assistant Name" autoFocus={isEdit} placeholder="Enter assistant name" maxLength={AI_CUSTOMER_FIELD_LIMITS.assistantName} />
            <FormTextField id="txtTone" control={control} name="tone" label="Tone" placeholder="Enter tone" maxLength={AI_CUSTOMER_FIELD_LIMITS.tone} />
            <FormSelect id="ddlDefaultLanguage" control={control} name="defaultLanguage" label="Default Language" clearable={false} searchable={false} placeholder="Select default language" options={[...AI_CUSTOMER_LANGUAGE_OPTIONS]} />
            <FormSpan>
              <FormTextarea id="txtaGreeting" control={control} name="greeting" label="Greeting" rows={3} placeholder="Enter greeting" maxLength={AI_CUSTOMER_FIELD_LIMITS.greeting} showCount />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea id="txtaSupportTextEn" control={control} name="supportContactTextEn" label="Support Text (English)" rows={3} placeholder="Enter support text in English" maxLength={AI_CUSTOMER_FIELD_LIMITS.supportText} showCount />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea id="txtaSupportTextEs" control={control} name="supportContactTextEs" label="Support Text (Spanish)" rows={3} placeholder="Enter support text in Spanish" maxLength={AI_CUSTOMER_FIELD_LIMITS.supportText} showCount />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionKey" title="Keys And Models" description="Keys are stored encrypted and are never shown again. The models come from the providers of the keys.">
          <Show when={hasStaleModels}>
            <Alert tone="warning" title={pageTitle}>Some saved models belong to another provider and are ignored.</Alert>
          </Show>
          <Show when={hasInactiveModels}>
            <Alert tone="warning" title={pageTitle}>Some saved models are no longer active and are removed when you save.</Alert>
          </Show>
          <AICustomerKeysSection
            rows={keyRows}
            accountId={id}
            loading={savedKeys.isLoading || savedKeys.isFetching}
            error={savedKeys.error ? errorMessage(savedKeys.error) : null}
            onRetry={() => { void savedKeys.refetch() }}
            canWrite={access.canWrite}
            pageTitle={pageTitle}
            onAdd={() => { setAddingKey(true) }}
            onTest={handleTest}
            onEdit={handleEditKey}
            onRemovePending={handleRemovePending}
          />
          <FormSection id="sectionModels" level="secondary" title="Models">
            <FormGrid cols={3}>
              <AICustomerModelFields control={control} setValue={setValue} rows={keyRows} accountId={id} keysReady={!isEdit || savedKeys.isSuccess} pageTitle={pageTitle} />
            </FormGrid>
          </FormSection>
        </FormSection>

        <FormSection id="sectionConsent" title="Consent" description="The data policy the customer accepted. Enter the version, who accepted it and the date together, or leave all three empty.">
          <Show when={consent}>
            <FormGrid cols={3}>
              <Fact id="txtLatestPolicyVersion" label="Latest Policy Version" value={consent?.dataPolicyVersion} />
              <Fact id="txtLatestAcceptedBy" label="Latest Accepted By" value={consent?.acceptedByName} />
              <Fact id="txtLatestAcceptedOn" label="Latest Accepted On" value={formatDate(consent?.acceptedOn)} />
            </FormGrid>
          </Show>
          <FormGrid cols={3}>
            <FormTextField id="txtDataPolicyVersion" control={control} name="dataPolicyVersion" label="Data Policy Version" placeholder="Enter data policy version" maxLength={AI_CUSTOMER_FIELD_LIMITS.dataPolicyVersion} />
            <FormTextField id="txtAcceptedByName" control={control} name="acceptedByName" label="Accepted By" placeholder="Enter name of who accepted" maxLength={AI_CUSTOMER_FIELD_LIMITS.acceptedByName} />
            <FormTextField id="dtpAcceptedOn" control={control} name="acceptedOn" label="Accepted On" type="date" placeholder="Select accepted date" />
            <FormSelect
              id="ddlConsentProvider"
              control={control}
              name="consentProviderId"
              label="Consent Provider"
              placeholder="Select consent provider"
              loading={providers.isLoading}
              loadError={providers.error ? errorMessage(providers.error) : undefined}
              options={providerOptions(providers.data ?? [])}
            />
            <FormTextField id="txtConsentReference" control={control} name="consentReference" label="Consent Reference" placeholder="Enter consent reference" maxLength={AI_CUSTOMER_FIELD_LIMITS.consentReference} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveAICustomer" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelAICustomer" variant="outline" onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
      <AICustomerKeyModal open={addingKey} accountId={id} linkedKeyIds={linkedKeyIds} pageTitle={pageTitle} onAddPending={handleAddPending} onClose={() => { setAddingKey(false) }} />
      <AICustomerKeyEditModal row={editingKey} pageTitle={pageTitle} onClose={() => { setEditingKey(null) }} />
      {testing?.keyId ? <AICustomerKeyTestModal keyId={testing.keyId} keyLabel={testing.label ?? testing.providerName} pageTitle={pageTitle} onClose={() => { setTesting(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
