import { useMemo, useState, type ReactNode } from 'react'
import { Building2, RefreshCw, Save, ShieldCheck, UserCog, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileUpload, FormGrid, FormPhoneField, FormRequiredNote, FormSection, FormSelect, FormSwitch, FormTextField } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, ButtonNavbar, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { PASSWORD_HINT } from '@app/utilities/passwordRule'
import {
  useCreateOrganization, useOrganization, useOrganizationCountries, useOrganizationLogo, useOrganizationStates, useUpdateOrganization, useUploadOrganizationLogo,
} from '../hooks/useOrganizations'
import type { OrganizationFormValues, OrganizationTabKey } from '../types/Organization.types'
import {
  DEFAULT_COUNTRY_NAME, ORGANIZATION_PATHS, ORGANIZATION_TABS, countryOptions, emptyOrganization, organizationIdFromState, stateOptions, toCreateInput, toFormValues, toUpdateInput,
} from '../utils/organizationUtils'
import { ORGANIZATION_FIELD_LIMITS, ORGANIZATION_FILE_LIMITS, organizationSchema } from '../validators/Organization.validator'
import { OrganizationCfrSyncTab } from './partials/OrganizationCfrSyncTab'

/** The icon of each tab button, by key (chosen here, in code). */
const TAB_ICONS: Record<OrganizationTabKey, ReactNode> = {
  details: <Icon as={Building2} />,
  cfrSync: <Icon as={RefreshCw} />,
}

/** The tab buttons: the id and label of each tab with its icon. */
const TAB_ITEMS = ORGANIZATION_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: TAB_ICONS[item.key] }))

/**
 * Add (`/add-organization`) and edit (`/edit-organization`, the id in `location.state`) an organisation (legacy `add-organization`, the
 * Non-OptionC form). An add also creates the first Admin ("Admin Admin" with the organisation e-mail and the typed password); the e-mail
 * cannot change on an edit. The logo is uploaded after the save, with the id of the saved organisation. An edit has two tabs, Organization Details (this form) and
 * CFR Sync (send the organisation and its Admin account to CFR); an add shows the form only.
 */
export default function OrganizationFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isEdit = pathname === ORGANIZATION_PATHS.edit
  const id = isEdit ? organizationIdFromState(routeState) : undefined
  const access = useFeatureAccess(ORGANIZATION_PATHS.list)
  const existing = useOrganization(id)
  const states = useOrganizationStates()
  const countries = useOrganizationCountries()
  const savedLogo = useOrganizationLogo(id, existing.data?.hasLogo)
  const savedLogoUrl = useObjectUrl(savedLogo.data)
  const create = useCreateOrganization()
  const update = useUpdateOrganization()
  const uploadLogo = useUploadOrganizationLogo()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit Organization' : 'Add Organization'
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<OrganizationTabKey>('details')
  const today = todayIsoDate()
  //#endregion

  //#region Form
  const schema = useMemo(() => organizationSchema(!isEdit, today), [isEdit, today])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<OrganizationFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyOrganization(today, DEFAULT_COUNTRY_NAME),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [organizationName, logo, dmsStartDate] = useWatch({ control, name: ['organizationName', 'logo', 'dmsStartDate'] })
  //#endregion

  //#region Functions
  const newLogoUrl = useObjectUrl(logo[0])
  const shownLogoUrl = newLogoUrl ?? savedLogoUrl
  //#endregion

  //#region Handlers
  const handleValid = async (values: OrganizationFormValues) => {
    setFormError(undefined)
    let organizationId = id ?? 0
    try {
      if (isEdit) {
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(organizationId, values)))
      } else {
        const created = await create.mutateAsync(toCreateInput(values))
        organizationId = created.data.organizationId
        notify.result(pageTitle, created)
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    const file = values.logo[0]
    if (file && organizationId > 0) {
      try {
        await uploadLogo.mutateAsync({ organizationId, file })
      } catch (e) {
        notify.failure(pageTitle, e)
      }
    }
    void navigate(ORGANIZATION_PATHS.list)
  }

  const handleInvalid = (errors: FieldErrors<OrganizationFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(ORGANIZATION_PATHS.list) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={ORGANIZATION_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || states.isLoading || countries.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (states.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(states.error)}</Alert>
  if (countries.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(countries.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Show when={isEdit}>
        <ButtonNavbar id="navOrganization" ariaLabel="Choose Section" value={tab} onChange={setTab} items={TAB_ITEMS} />
      </Show>
      <Show when={tab === 'details'}>
        <Form id="formOrganization" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
          <FormRequiredNote id="txtRequiredNote" />
          <FormSection id="sectionOrganizationDetails" title="Organization Details" icon={<Icon as={Building2} />}>
            <Stack gap={2}>
              <FormFileUpload id="fileOrganizationLogo" control={control} name="logo" label="Organization Logo" extensions={ORGANIZATION_FILE_LIMITS.extensions} maxSizeMb={ORGANIZATION_FILE_LIMITS.maxSizeMb} preview={<Avatar name={organizationName.trim() || 'Organization'} src={shownLogoUrl} size="lg" />} />
            </Stack>
            <FormGrid cols={4}>
              <FormTextField id="txtOrganizationName" control={control} name="organizationName" label="Organization Name" required autoFocus placeholder="Enter organization name" maxLength={ORGANIZATION_FIELD_LIMITS.organizationName} />
              <FormTextField id="txtAddress" control={control} name="address" label="Address" required placeholder="Enter address" maxLength={ORGANIZATION_FIELD_LIMITS.address} />
              <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={ORGANIZATION_FIELD_LIMITS.city} />
              <FormSelect id="ddlState" control={control} name="state" label="State" required placeholder="Select state" options={stateOptions(states.data ?? [])} />
              <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter zip code" inputFormat="zip" />
              <FormSelect id="ddlCountry" control={control} name="country" label="Country" required placeholder="Select country" options={countryOptions(countries.data ?? [])} />
              <FormPhoneField id="txtPhoneNumber" control={control} name="phoneNumber" label="Phone Number" required placeholder="(###) ###-####" />
              <FormTextField id="txtFax" control={control} name="fax" label="Fax" required placeholder="Enter fax" inputFormat="digits" maxLength={ORGANIZATION_FIELD_LIMITS.phoneDigits} />
            </FormGrid>
          </FormSection>

          <FormSection id="sectionDmsAccess" title="Access" icon={<Icon as={ShieldCheck} />} description="The Donor and Event licences use the same start and end dates.">
            <FormGrid cols={4}>
              <FormSwitch id="chkDmsAccess" field control={control} name="isDmsAccess" label="Enable DMS Access" />
              <FormSwitch id="chkEventAccess" field control={control} name="isEventAccess" label="Event Access" />
              <FormTextField id="dtpStartDate" control={control} name="dmsStartDate" label="Start Date" type="date" required placeholder="Select start date" min={isEdit ? undefined : today} />
              <FormTextField id="dtpEndDate" control={control} name="dmsEndDate" label="End Date" type="date" required placeholder="Select end date" min={dmsStartDate || undefined} />
            </FormGrid>
          </FormSection>

          <FormSection id="sectionAdminAccount" title="Admin Account" icon={<Icon as={UserCog} />} description={isEdit ? 'The organization email is the sign-in of its first Admin and cannot be changed.' : 'An Admin account is created with this email to sign in to the Donor portal.'}>
            <FormGrid>
              <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required={!isEdit} disabled={isEdit} placeholder="Enter email" maxLength={ORGANIZATION_FIELD_LIMITS.email} autoComplete="off" />
              <Show when={!isEdit}>
                <FormTextField id="txtPassword" control={control} name="adminPassword" label="Password" type="password" required placeholder="Enter password" maxLength={ORGANIZATION_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={PASSWORD_HINT} />
                <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Enter confirm password" maxLength={ORGANIZATION_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
              </Show>
            </FormGrid>
          </FormSection>

          <FormActions>
            <Show when={access.canWrite}>
              <Button startIcon={<Icon as={Save} />} id="btnSaveOrganization" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
            </Show>
            <Button startIcon={<Icon as={X} />} id="btnCancelOrganization" variant="outline" onClick={handleCancel}>Cancel</Button>
          </FormActions>
        </Form>
      </Show>
      {tab === 'cfrSync' && id !== undefined && (
        <OrganizationCfrSyncTab organizationId={id} canWrite={access.canWrite} pageTitle={pageTitle} />
      )}
    </Stack>
  )
  //#endregion
}
