import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { Fact, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveSeminary, useSeminary, useSeminaryOptions } from '../hooks/useSeminaries'
import type { SeminaryFormValues } from '../types/Seminary.types'
import { DIOCESE_SEMINARY_TYPE_OPTIONS, SEMINARY_PATHS, emptySeminary, seminaryIdFromState, stageOptionsFor, statesOfCountry, toCountryOptions, toCreateInput, toFormValues, toInput, toSelectOptions } from '../utils/seminaryUtils'
import { SEMINARY_FIELD_LIMITS, seminarySchema } from '../validators/Seminary.validator'

const PAGE_TITLE = 'Seminary Details'

/** Add (`/add-seminary`, with the first Seminary Portal Administrator) and edit (`/edit-seminary`, the id in `location.state`) a seminary of the diocese (URD 7.1, 8.1). */
export default function SeminaryFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === SEMINARY_PATHS.edit
  const id = isEdit ? seminaryIdFromState(location.state) : undefined
  const access = useFeatureAccess(SEMINARY_PATHS.list)
  const ownerDioceseId = useSession((state) => state.user?.dioceseId)
  const existing = useSeminary(id)
  const options = useSeminaryOptions()
  const save = useSaveSeminary(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => seminarySchema(!isEdit), [isEdit])
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<SeminaryFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptySeminary(ownerDioceseId),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const seminaryType = useWatch({ control, name: 'seminaryType' })
  const countryId = useWatch({ control, name: 'countryId' })
  //#endregion

  //#region Functions
  const canEdit = access.canWrite && (!isEdit || existing.data?.isOwned === true)
  const dioceseOptions = useMemo(() => toSelectOptions(options.data?.dioceses), [options.data])
  const countryOptions = useMemo(() => toCountryOptions(options.data?.countries), [options.data])
  const stateOptions = useMemo(() => statesOfCountry(options.data?.states, countryId), [options.data, countryId])
  //#endregion

  //#region Handlers
  const handleValid = async (values: SeminaryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(isEdit ? toInput(values) : toCreateInput(values)))
      void navigate(SEMINARY_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SeminaryFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={SEMINARY_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Seminary' : 'Add Seminary'} />
      <Form id="formSeminary" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canEdit}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionSeminaryDetails" title="Seminary Details">
          <FormGrid cols={3}>
            <FormTextField id="txtSeminaryName" control={control} name="name" label="Seminary Name" required autoFocus placeholder="Enter seminary name" maxLength={SEMINARY_FIELD_LIMITS.name} />
            <FormSelect id="ddlSeminaryType" control={control} name="seminaryType" label="Seminary Type" required placeholder="Select seminary type" options={DIOCESE_SEMINARY_TYPE_OPTIONS} />
            <FormMultiSelect id="ddlFormationStages" control={control} name="stageIds" label="Formation Stages Offered" required placeholder="Select formation stages offered" options={stageOptionsFor(seminaryType)} />
            <FormSelect id="ddlLocatedInDiocese" control={control} name="locatedInDioceseId" label="Located In Diocese" required placeholder="Select located in diocese" options={dioceseOptions} />
            <Show when={isEdit}>
              <Fact id="txtCreatedOn" label="Created On" value={formatDate(existing.data?.createdOn)} />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAddressAndContact" title="Address And Contact">
          <FormGrid cols={3}>
            <FormTextField id="txtAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={SEMINARY_FIELD_LIMITS.address} />
            <FormTextField id="txtAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={SEMINARY_FIELD_LIMITS.address} />
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={SEMINARY_FIELD_LIMITS.city} />
            <FormTextField id="txtCounty" control={control} name="county" label="County" placeholder="Enter county" maxLength={SEMINARY_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={countryOptions} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" placeholder="Select state" options={stateOptions} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" inputFormat="zip" placeholder="Enter zip code" maxLength={SEMINARY_FIELD_LIMITS.zip} />
            <FormTextField id="txtPhone" control={control} name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" maxLength={SEMINARY_FIELD_LIMITS.phone} />
            <FormTextField id="txtFax" control={control} name="fax" label="Fax" type="tel" inputFormat="phone" placeholder="Enter fax" maxLength={SEMINARY_FIELD_LIMITS.phone} />
            <FormTextField id="txtEmail" control={control} name="email" label="Email" required type="email" placeholder="Enter email" maxLength={SEMINARY_FIELD_LIMITS.email} />
            <FormTextField id="txtWebsite" control={control} name="website" label="Website" placeholder="Enter website" maxLength={SEMINARY_FIELD_LIMITS.email} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionSeminaryAdministrator" title="Seminary Administrator">
          <FormGrid cols={3}>
            <FormTextField id="txtAdminFirstName" control={control} name="adminFirstName" label="First Name" required={!isEdit} disabled={isEdit} placeholder="Enter first name" maxLength={SEMINARY_FIELD_LIMITS.personName} />
            <FormTextField id="txtAdminLastName" control={control} name="adminLastName" label="Last Name" required={!isEdit} disabled={isEdit} placeholder="Enter last name" maxLength={SEMINARY_FIELD_LIMITS.personName} />
            <FormTextField id="txtAdminEmail" control={control} name="adminEmail" label="Sign-In Email" required={!isEdit} disabled={isEdit} type="email" placeholder="Enter sign-in email" maxLength={SEMINARY_FIELD_LIMITS.adminEmail} />
            <FormTextField id="txtAdminMobile" control={control} name="adminMobile" label="Mobile Number" type="tel" inputFormat="phone" disabled={isEdit} placeholder="Enter mobile number" maxLength={SEMINARY_FIELD_LIMITS.phone} />
            <Show when={!isEdit}>
              <FormTextField id="txtAdminPassword" control={control} name="adminPassword" label="Password" required type="password" placeholder="Enter password" autoComplete="new-password" maxLength={SEMINARY_FIELD_LIMITS.passwordMax} />
              <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" required type="password" placeholder="Enter confirm password" autoComplete="new-password" maxLength={SEMINARY_FIELD_LIMITS.passwordMax} />
            </Show>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={canEdit}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveSeminary" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelSeminary" variant="outline" onClick={() => { void navigate(SEMINARY_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
