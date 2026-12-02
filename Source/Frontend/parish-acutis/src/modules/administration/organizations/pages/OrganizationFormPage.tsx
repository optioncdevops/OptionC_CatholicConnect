import { useMemo, useState, type ReactNode } from 'react'
import { Building2, RefreshCw, Save, Trash2, Undo2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSwitch, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, ButtonNavbar, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateOrganization, useOrganization, useOrganizationLogo, useOrganizationLogoChange, useOrganizationOptions, useUpdateOrganization } from '../hooks/useOrganizations'
import type { OrganizationFormValues, OrganizationTabKey } from '../types/Organization.types'
import { ORGANIZATION_PATHS, ORGANIZATION_TABS, countryOptions, emptyOrganization, organizationIdFromState, stateOptions, toCreateInput, toFormValues, toUpdateInput } from '../utils/organizationUtils'
import { ORGANIZATION_FIELD_LIMITS, ORGANIZATION_FILE_LIMITS, ORGANIZATION_LOGO_HINT, ORGANIZATION_LOGO_PICK_MAX_MB, ORGANIZATION_PASSWORD_HINT, organizationSchema } from '../validators/Organization.validator'
import { OrganizationCfrSyncTab } from './partials/OrganizationCfrSyncTab'
import { OrganizationPaymentTab } from './partials/OrganizationPaymentTab'

/** The icon of each tab button, by key (chosen here, in code). */
const TAB_ICONS: Record<OrganizationTabKey, ReactNode> = {
  details: <Icon as={Building2} />,
  cfrSync: <Icon as={RefreshCw} />,
}

/** The tab buttons: the id and label of each tab with its icon. */
const TAB_ITEMS = ORGANIZATION_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: TAB_ICONS[item.key] }))

/**
 * Add (`/add-organization`) and edit (`/edit-organization`, the id in `location.state`) a Donor and Event organisation, as Donor's SuperAdmin form did. An add also
 * creates the organisation's first Admin ("Admin Admin" with the organisation e-mail and the typed password), who signs in to Donor; the e-mail cannot change on an
 * edit. The logo is uploaded here and kept in this service's file folder; Donor's server shows it on its Subscribe page (owner decision 2026-11-26). An edit has three
 * tabs: Organization Details (this form), Payment Settings (the MattMoney keys, moved from Donor's Admin page, owner decision 2026-12-01) and CFR Sync (moved from
 * Donor's organisation page, owner decision 2026-11-26).
 */
export default function OrganizationFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === ORGANIZATION_PATHS.edit
  const id = isEdit ? organizationIdFromState(location.state) : undefined
  const access = useFeatureAccess(ORGANIZATION_PATHS.list)
  const existing = useOrganization(id)
  const options = useOrganizationOptions()
  const create = useCreateOrganization()
  const update = useUpdateOrganization()
  const savedLogo = useOrganizationLogo(id, existing.data?.hasLogo)
  const savedLogoUrl = useObjectUrl(savedLogo.data)
  const logoChange = useOrganizationLogoChange()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit Organization' : 'Add Organization'
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<OrganizationTabKey>('details')
  const today = todayIsoDate()
  //#endregion

  //#region Form
  const schema = useMemo(() => organizationSchema(!isEdit, today), [isEdit, today])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<OrganizationFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyOrganization(today),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [dmsStartDate, organizationName, logo, removeLogo] = useWatch({ control, name: ['dmsStartDate', 'organizationName', 'logo', 'removeLogo'] })
  //#endregion

  //#region Functions
  const newLogoUrl = useObjectUrl(logo[0])
  const shownLogoUrl = newLogoUrl ?? (removeLogo ? undefined : savedLogoUrl)
  //#endregion

  //#region Handlers
  /** Saves the form, then the logo change (a new file, or the removal of the saved one); the save's message is the toast, a failed logo call adds its own and keeps the page open for a retry. */
  const handleValid = async (values: OrganizationFormValues) => {
    setFormError(undefined)
    try {
      let savedId = id
      if (isEdit) {
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(id ?? 0, values)))
      } else {
        const created = await create.mutateAsync(toCreateInput(values))
        notify.result(pageTitle, created)
        savedId = created.data.organizationId
      }
      const image = values.logo[0] ?? null
      if (savedId !== undefined && (image !== null || (values.removeLogo && existing.data?.hasLogo === true))) {
        try {
          await logoChange.mutateAsync({ organizationId: savedId, image })
        } catch (e) {
          // The organisation is saved but the logo is not: stay on the edit page (a new one moves there) so the logo can be retried.
          notify.failure(pageTitle, e)
          setFormError(errorMessage(e))
          if (!isEdit) void navigate(ORGANIZATION_PATHS.edit, { state: { id: savedId }, replace: true })
          return
        }
      }
      void navigate(ORGANIZATION_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<OrganizationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={ORGANIZATION_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={ORGANIZATION_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Show when={isEdit}>
        <ButtonNavbar id="navOrganization" ariaLabel="Choose Section" value={tab} onChange={setTab} items={TAB_ITEMS} />
      </Show>
      <Show when={tab === 'details'}>
        <Form id="formOrganization" readOnly={!access.canWrite} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
          <FormRequiredNote id="txtRequiredNote" />
          <FormSection id="sectionOrganizationDetails" title="Organization Details">
            <Stack gap={2}>
              <FormFileDropzone id="fileOrganizationLogo" control={control} name="logo" label="Upload Organization Logo" extensions={ORGANIZATION_FILE_LIMITS.extensions} maxSizeMb={ORGANIZATION_LOGO_PICK_MAX_MB} hint={ORGANIZATION_LOGO_HINT} preview={<Avatar name={organizationName.trim() || 'Organization'} src={shownLogoUrl} size="lg" />} />
              <Show when={isEdit && existing.data?.hasLogo && logo.length === 0}>
                <Button startIcon={<Icon as={removeLogo ? Undo2 : Trash2} />} id="btnRemoveLogo" variant="outline" onClick={() => { setValue('removeLogo', !removeLogo, { shouldDirty: true }) }}>{removeLogo ? 'Keep Logo' : 'Remove Logo'}</Button>
              </Show>
            </Stack>
            <FormGrid cols={4}>
              <FormTextField id="txtOrganizationName" control={control} name="organizationName" label="Organization Name" required autoFocus placeholder="Enter organization name" maxLength={ORGANIZATION_FIELD_LIMITS.organizationName} />
              <FormTextField id="txtAddress" control={control} name="address" label="Address" required placeholder="Enter address" maxLength={ORGANIZATION_FIELD_LIMITS.address} />
              <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={ORGANIZATION_FIELD_LIMITS.city} />
              <FormSelect id="ddlState" control={control} name="state" label="State" required placeholder="Select state" options={stateOptions(options.data?.states ?? [])} />
              <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter zip code" inputFormat="zip" />
              <FormSelect id="ddlCountry" control={control} name="country" label="Country" required placeholder="Select country" options={countryOptions(options.data?.countries ?? [])} />
              <FormTextField id="txtPhoneNumber" control={control} name="phoneNumber" label="Phone Number" type="tel" required placeholder="Enter phone number" inputFormat="phone" />
              <FormTextField id="txtFax" control={control} name="fax" label="Fax" required placeholder="Enter fax" inputFormat="digits" maxLength={ORGANIZATION_FIELD_LIMITS.phoneDigits} />
            </FormGrid>
          </FormSection>

          <FormSection id="sectionAccess" title="Access" description="The Donor and Event licences use the same start and end dates.">
            <FormGrid cols={4}>
              <FormSwitch id="chkDmsAccess" control={control} name="isDmsAccess" label="Enable DMS Access" />
              <FormSwitch id="chkEventAccess" control={control} name="isEventAccess" label="Event Access" />
              <FormTextField id="dtpStartDate" control={control} name="dmsStartDate" label="Start Date" type="date" required placeholder="Select start date" min={isEdit ? undefined : today} />
              <FormTextField id="dtpEndDate" control={control} name="dmsEndDate" label="End Date" type="date" required placeholder="Select end date" min={dmsStartDate || undefined} />
            </FormGrid>
          </FormSection>

          <FormSection id="sectionAdminAccount" title="Admin Account" description={isEdit ? 'The organization email is the sign-in of its first Admin and cannot be changed.' : 'An Admin account is created with this email to sign in to the Donor portal.'}>
            <FormGrid>
              <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required={!isEdit} disabled={isEdit} placeholder="Enter email" maxLength={ORGANIZATION_FIELD_LIMITS.email} autoComplete="off" />
              <Show when={!isEdit}>
                <FormTextField id="txtPassword" control={control} name="adminPassword" label="Password" type="password" required placeholder="Enter password" maxLength={ORGANIZATION_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={ORGANIZATION_PASSWORD_HINT} />
                <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter password" maxLength={ORGANIZATION_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
              </Show>
            </FormGrid>
          </FormSection>

          <FormActions>
            <Show when={access.canWrite}>
              <Button startIcon={<Icon as={Save} />} id="btnSaveOrganization" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
            </Show>
            <Button startIcon={<Icon as={X} />} id="btnCancelOrganization" variant="outline" onClick={() => { void navigate(ORGANIZATION_PATHS.list) }}>Cancel</Button>
          </FormActions>
        </Form>
      </Show>
      {tab === 'payment' && id !== undefined && (
        <TabPanel tabsId="tabsOrganization" tabKey="payment" tabId="tabPaymentSettings">
          <OrganizationPaymentTab organizationId={id} canWrite={access.canWrite} pageTitle={pageTitle} onCancel={() => { void navigate(ORGANIZATION_PATHS.list) }} />
        </TabPanel>
      )}
      {tab === 'cfrSync' && id !== undefined && (
        <OrganizationCfrSyncTab organizationId={id} canWrite={access.canWrite} pageTitle={pageTitle} />
      )}
    </Stack>
  )
  //#endregion
}
