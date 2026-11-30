import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useCongregationCountries, useCongregationStates, useProvince, useSaveProvince } from '../hooks/useCongregations'
import type { ProvinceFormValues } from '../types/Congregation.types'
import { CONGREGATION_PATHS, emptyProvince, provinceStateFrom, toProvinceFormValues, toProvinceInput } from '../utils/congregationUtils'
import { PROVINCE_FIELD_LIMITS, provinceSchema } from '../validators/Congregation.validator'

const PAGE_TITLE = 'Province Details'

/** Add (`/add-congregation-province`) and edit (`/edit-congregation-province`) a province of a congregation; the congregation and the province travel in `location.state`. */
export default function ProvinceFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const route = provinceStateFrom(location.state)
  const isEdit = location.pathname === CONGREGATION_PATHS.editProvince
  const id = isEdit ? route?.id : undefined
  const congregationId = route?.congregationId ?? 0
  const access = useFeatureAccess(CONGREGATION_PATHS.list)
  const existing = useProvince(id)
  const countries = useCongregationCountries()
  const save = useSaveProvince(congregationId, id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<ProvinceFormValues>({
    resolver: zodResolver(provinceSchema),
    defaultValues: emptyProvince(),
    values: existing.data ? toProvinceFormValues(existing.data) : undefined,
  })

  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })
  //#endregion

  //#region Functions
  const states = useCongregationStates(toPositiveInt(countryId))
  const countryOptions = useMemo(() => (countries.data ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [countries.data])
  const stateOptions = useMemo(() => (states.data ?? []).map((state) => ({ value: idToText(state.stateId), label: state.stateName })), [states.data])
  const hasStates = countries.data?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false
  const stateIsStale = states.data !== undefined && !stateOptions.some((option) => option.value === stateId)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const backToCongregation = () => { void navigate(CONGREGATION_PATHS.edit, { state: { id: congregationId, tab: 'provinces' } }) }
  //#endregion

  //#region Effects
  // The chosen state is cleared when the chosen country does not hold it (the API refuses the pair).
  useClearStaleValue(stateIsStale || countryId === '', stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: ProvinceFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toProvinceInput(values)))
      backToCongregation()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ProvinceFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (route === undefined || (isEdit && id === undefined)) return <Navigate to={CONGREGATION_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={CONGREGATION_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || countries.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (countries.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(countries.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formProvince" readOnly={!access.canWrite} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionProvince" title={existing.data ? existing.data.congregationName : 'Province'}>
          <FormGrid>
            <FormTextField id="txtProvinceName" control={control} name="name" label="Province Name" required autoFocus placeholder="Enter province name" maxLength={PROVINCE_FIELD_LIMITS.name} />
            <FormTextField id="txtProvincialSuperior" control={control} name="provincialSuperior" label="Provincial Superior" placeholder="Enter provincial superior" maxLength={PROVINCE_FIELD_LIMITS.provincialSuperior} />
          </FormGrid>
          <FormSwitch id="chkActive" control={control} name="isActive" label="Active" />
        </FormSection>

        <FormSection id="sectionAddressDetails" title="Address Details">
          <FormGrid cols={4}>
            <FormSpan><FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" maxLength={PROVINCE_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={PROVINCE_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" placeholder="Select country" options={countryOptions} />
            <Show when={hasStates}>
              <FormSelect id="ddlState" control={control} name="stateId" label="State" placeholder="Select state" loading={states.isLoading} options={stateOptions} />
            </Show>
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={PROVINCE_FIELD_LIMITS.zip} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid>
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={PROVINCE_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField id="txtPhone" control={control} name="phone" label="Phone" type="tel" placeholder="Enter phone" maxLength={PROVINCE_FIELD_LIMITS.phone} />
            <FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={PROVINCE_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveProvince" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelProvince" variant="outline" onClick={backToCongregation}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
