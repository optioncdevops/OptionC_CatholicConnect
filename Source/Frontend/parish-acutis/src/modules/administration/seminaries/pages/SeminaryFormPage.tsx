import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import type { ColumnDef } from '@tanstack/react-table'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { joinFilled } from '@app/utilities/valueConvert'
import { useSaveSeminary, useSeminary, useSeminaryOptions } from '../hooks/useSeminaries'
import type { SeminaryFormValues, SeminaryTransfer } from '../types/Seminary.types'
import {
  SEMINARY_OWNER_TYPE_OPTIONS, SEMINARY_PATHS, emptySeminary, isStaleProvince, provincesOfCongregation, seminaryIdFromState,
  seminaryOwnerTypeLabel, seminaryTypeOptionsFor, stageOptionsFor, statesOfCountry, toCountryOptions, toCreateInput, toFormValues, toInput, toSelectOptions,
} from '../utils/seminaryUtils'
import { SEMINARY_FIELD_LIMITS, SEMINARY_OWNER_CONGREGATION, SEMINARY_OWNER_DIOCESE, isReligiousOwnedByDiocese, seminarySchema } from '../validators/Seminary.validator'

const PAGE_TITLE = 'Seminary Details'

/**
 * Add (`/add-seminary`, with its owner and the first Seminary Portal Administrator) and edit (`/edit-seminary`, the id in `location.state`)
 * a seminary of the master. On an edit the owner and the Administrator are read only (the owner changes through Transfer Ownership on the
 * list) and the ownership history is listed.
 */
export default function SeminaryFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === SEMINARY_PATHS.edit
  const id = isEdit ? seminaryIdFromState(location.state) : undefined
  const access = useFeatureAccess(SEMINARY_PATHS.list)
  const existing = useSeminary(id)
  const options = useSeminaryOptions()
  const save = useSaveSeminary(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => seminarySchema(!isEdit), [isEdit])
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<SeminaryFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptySeminary(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [ownerType, ownerCongregationId, ownerProvinceId, seminaryType, countryId] = useWatch({ control, name: ['ownerType', 'ownerCongregationId', 'ownerProvinceId', 'seminaryType', 'countryId'] })
  //#endregion

  //#region Functions
  const seminary = existing.data
  const dioceseOptions = useMemo(() => toSelectOptions(options.data?.dioceses), [options.data])
  const congregationOptions = useMemo(() => toSelectOptions(options.data?.congregations), [options.data])
  const provinceOptions = useMemo(() => provincesOfCongregation(options.data?.provinces, ownerCongregationId), [options.data, ownerCongregationId])
  const countryOptions = useMemo(() => toCountryOptions(options.data?.countries), [options.data])
  const stateOptions = useMemo(() => statesOfCountry(options.data?.states, countryId), [options.data, countryId])
  const typeOptions = useMemo(() => seminaryTypeOptionsFor(ownerType), [ownerType])
  const clearProvince = useCallback(() => { setValue('ownerProvinceId', '') }, [setValue])
  const clearSeminaryType = useCallback(() => { setValue('seminaryType', '') }, [setValue])
  //#endregion

  //#region Effects
  useClearStaleValue(!isEdit && options.data !== undefined && isStaleProvince(options.data.provinces, ownerCongregationId, ownerProvinceId), ownerProvinceId !== '', clearProvince)
  useClearStaleValue(!isEdit && isReligiousOwnedByDiocese(seminaryType, ownerType), seminaryType !== '', clearSeminaryType)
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

  //#region Columns
  const transferColumns = useMemo<ColumnDef<SeminaryTransfer>[]>(() => [
    { id: 'effectiveDate', header: 'Effective Date', accessorFn: (transfer) => formatDate(transfer.effectiveDate) },
    { id: 'from', header: 'From', accessorFn: (transfer) => joinFilled([seminaryOwnerTypeLabel(transfer.fromOwnerType), transfer.fromOwnerName], ': ') },
    { id: 'to', header: 'To', accessorFn: (transfer) => joinFilled([seminaryOwnerTypeLabel(transfer.toOwnerType), transfer.toOwnerName], ': ') },
    { id: 'reason', header: 'Reason', accessorKey: 'reason', enableSorting: false },
    { id: 'createdAt', header: 'Recorded On', accessorFn: (transfer) => formatDate(transfer.createdAt) },
  ], [])
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={SEMINARY_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={SEMINARY_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formSeminary" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionOwner" title="Owner">
          <Show when={!isEdit}>
            <FormRadioGroup id="rdoOwnerType" control={control} name="ownerType" legend="Owner Type" required inline options={[...SEMINARY_OWNER_TYPE_OPTIONS]} />
            <FormGrid cols={3}>
              <Show when={ownerType === SEMINARY_OWNER_DIOCESE}>
                <FormSelect id="ddlOwnerDiocese" control={control} name="ownerDioceseId" label="Diocese" required placeholder="Select diocese" options={dioceseOptions} />
              </Show>
              <Show when={ownerType === SEMINARY_OWNER_CONGREGATION}>
                <FormSelect id="ddlOwnerCongregation" control={control} name="ownerCongregationId" label="Congregation" required placeholder="Select congregation" options={congregationOptions} />
                <FormSelect id="ddlOwnerProvince" control={control} name="ownerProvinceId" label="Province" placeholder="Select province" options={provinceOptions} disabled={ownerCongregationId === ''} />
              </Show>
            </FormGrid>
          </Show>
          <Show when={isEdit && seminary !== undefined}>
            <Grid cols={3}>
              <Fact id="txtOwnerType" label="Owner Type" value={seminaryOwnerTypeLabel(seminary?.ownerType ?? 0)} />
              <Fact id="txtOwner" label="Owner" value={seminary?.ownerName} />
              <Fact id="txtOwnerProvince" label="Province" value={seminary?.ownerProvinceName} />
            </Grid>
            <Show when={(seminary?.transfers.length ?? 0) > 0}>
              <DataTable
                id="tblSeminaryTransfers"
                level="secondary"
                columns={transferColumns}
                data={seminary?.transfers ?? []}
                getRowId={(row) => String(row.id)}
                searchable={false}
                columnMenu={false}
                emptyTitle="No Transfers"
              />
            </Show>
          </Show>
        </FormSection>

        <FormSection id="sectionSeminaryDetails" title="Seminary Details">
          <FormGrid cols={3}>
            <FormTextField id="txtSeminaryName" control={control} name="name" label="Seminary Name" required autoFocus placeholder="Enter seminary name" maxLength={SEMINARY_FIELD_LIMITS.name} />
            <FormSelect id="ddlSeminaryType" control={control} name="seminaryType" label="Seminary Type" required placeholder="Select seminary type" options={typeOptions} />
            <FormMultiSelect id="ddlFormationStages" control={control} name="stageIds" label="Formation Stages Offered" required placeholder="Select formation stages offered" options={stageOptionsFor(seminaryType)} />
            <FormSelect id="ddlLocatedInDiocese" control={control} name="locatedInDioceseId" label="Located In Diocese" required placeholder="Select located in diocese" options={dioceseOptions} />
            <Show when={isEdit}>
              <Fact id="txtCreatedOn" label="Created On" value={formatDate(seminary?.createdOn)} />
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
          <Show when={!isEdit}>
            <FormGrid cols={3}>
              <FormTextField id="txtAdminFirstName" control={control} name="adminFirstName" label="First Name" required placeholder="Enter first name" maxLength={SEMINARY_FIELD_LIMITS.personName} />
              <FormTextField id="txtAdminLastName" control={control} name="adminLastName" label="Last Name" required placeholder="Enter last name" maxLength={SEMINARY_FIELD_LIMITS.personName} />
              <FormTextField id="txtAdminEmail" control={control} name="adminEmail" label="Sign-In Email" required type="email" placeholder="Enter sign-in email" maxLength={SEMINARY_FIELD_LIMITS.adminEmail} />
              <FormTextField id="txtAdminMobile" control={control} name="adminMobile" label="Mobile Number" type="tel" inputFormat="phone" placeholder="Enter mobile number" maxLength={SEMINARY_FIELD_LIMITS.phone} />
              <FormTextField id="txtAdminPassword" control={control} name="adminPassword" label="Password" required type="password" placeholder="Enter password" autoComplete="new-password" maxLength={SEMINARY_FIELD_LIMITS.passwordMax} />
              <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" required type="password" placeholder="Enter confirm password" autoComplete="new-password" maxLength={SEMINARY_FIELD_LIMITS.passwordMax} />
            </FormGrid>
          </Show>
          <Show when={isEdit && seminary !== undefined}>
            <Grid cols={3}>
              <Fact id="txtAdminName" label="Name" value={joinFilled([seminary?.adminFirstName, seminary?.adminLastName], ' ')} />
              <Fact id="txtAdminEmailValue" label="Sign-In Email" value={seminary?.adminEmail} />
              <Fact id="txtAdminMobileValue" label="Mobile Number" value={seminary?.adminMobile} />
            </Grid>
          </Show>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveSeminary" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelSeminary" variant="outline" onClick={() => { void navigate(SEMINARY_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
