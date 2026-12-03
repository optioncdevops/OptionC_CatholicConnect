import { useState } from 'react'
import { CreditCard, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSwitch, FormTextField } from '@app/components/formControls'
import { Fact, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Skeleton } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useOrganizationPayment, useSaveOrganizationPayment } from '../../hooks/useOrganizations'
import type { OrganizationPaymentFormValues } from '../../types/Organization.types'
import { switchStateText, toPaymentForm, toPaymentInput } from '../../utils/organizationUtils'
import { ORGANIZATION_PAYMENT_LIMITS, ORGANIZATION_PAYMENT_MESSAGES, organizationPaymentSchema } from '../../validators/Organization.validator'

export interface OrganizationPaymentTabProps {
  /** The organisation being edited. */
  organizationId: number
  /** False for a role that may only read: the settings are shown, the fields are locked and Save is hidden. */
  canWrite: boolean
  /** The title of the page: the title of every toast and of the alerts (rule F-11). */
  pageTitle: string
  /** Leaves the page (the Cancel button). */
  onCancel: () => void
}

/**
 * The Payment Settings tab of the edit page of an organisation (moved from Donor's Admin Payment Settings page, owner decision 2026-12-01, so Donor and later Event read
 * one set-up): the organisation's MattMoney Organization Id, its Organization Key and Application Key (both write-only: the tab only says whether one is saved, an empty
 * field keeps it) and the accepted methods, Accept Credit Cards and Accept eCheck. The API checks a new Organization Key with MattMoney; its message is the toast and, when
 * refused, the form error. The typed keys are cleared after every save.
 */
export function OrganizationPaymentTab({ organizationId, canWrite, pageTitle, onCancel }: OrganizationPaymentTabProps) {
  //#region Hooks
  const settings = useOrganizationPayment(organizationId)
  const save = useSaveOrganizationPayment()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<OrganizationPaymentFormValues>({
    resolver: zodResolver(organizationPaymentSchema),
    defaultValues: toPaymentForm(undefined),
    values: settings.data ? toPaymentForm(settings.data) : undefined,
  })
  const [isCardEnabled, isAchEnabled] = useWatch({ control, name: ['isCardEnabled', 'isAchEnabled'] })
  //#endregion

  //#region Handlers
  const handleValid = async (values: OrganizationPaymentFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toPaymentInput(organizationId, values)))
    } catch (e) {
      notify.failure(pageTitle, e)
      setFormError(errorMessage(e))
    } finally {
      // The keys were in the request only: clear the fields and drop the mutation.
      setValue('orgKey', '')
      setValue('appKey', '')
      save.reset()
    }
  }

  const handleInvalid = (errors: FieldErrors<OrganizationPaymentFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  if (settings.isLoading) return <Skeleton height="lg" />
  if (settings.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(settings.error)}</Alert>

  return (
    <Stack gap={4}>
      <Form id="formOrganizationPayment" readOnly={!canWrite} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtPaymentRequiredNote" />
        <FormSection id="sectionMattMoney" icon={<Icon as={CreditCard} />} title="MattMoney" description="The keys MattMoney issued to this organization. Donor takes payments with them; they are never shown again.">
          <FormGrid cols={4}>
            <FormTextField id="txtProviderOrganizationId" control={control} name="providerOrganizationId" label="MattMoney Organization Id" inputFormat="digits" required placeholder="Enter mattmoney organization id" />
            <FormTextField id="txtOrgKey" control={control} name="orgKey" label="Organization Key" type="password" autoComplete="new-password" maxLength={ORGANIZATION_PAYMENT_LIMITS.orgKey} hint={settings.data?.hasOrgKey ? ORGANIZATION_PAYMENT_MESSAGES.keySaved : ORGANIZATION_PAYMENT_MESSAGES.keyMissing} placeholder="Enter organization key" />
            <FormTextField id="txtAppKey" control={control} name="appKey" label="Application Key" type="password" autoComplete="new-password" maxLength={ORGANIZATION_PAYMENT_LIMITS.appKey} hint={settings.data?.hasAppKey ? ORGANIZATION_PAYMENT_MESSAGES.keySaved : ORGANIZATION_PAYMENT_MESSAGES.keyMissing} placeholder="Enter application key" />
          </FormGrid>
          <FormGrid cols={4}>
            <FormSwitch id="chkAcceptCreditCards" fieldAligned control={control} name="isCardEnabled" label="Accept Credit Cards" description={switchStateText(isCardEnabled)} />
            <FormSwitch id="chkAcceptECheck" fieldAligned control={control} name="isAchEnabled" label="Accept eCheck" description={switchStateText(isAchEnabled)} />
          </FormGrid>
          <Show when={settings.data?.settingsUpdatedOn}>
            <Fact id="txtPaymentSettingsUpdatedOn" label="Last Updated" value={formatDateTime(settings.data?.settingsUpdatedOn)} />
          </Show>
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSavePaymentSettings" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelPaymentSettings" variant="outline" onClick={onCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
