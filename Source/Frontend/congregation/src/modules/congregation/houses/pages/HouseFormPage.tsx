import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useHouse, useHouseOptions, useHousePresences, useSaveHouse } from '../hooks/useHouses'
import type { HouseDetail, HouseFormValues } from '../types/House.types'
import { EMPTY_HOUSE, HOUSE_PATHS, houseIdFromState, toHouseFields, toHouseFormValues, toLookupOptions, toParishOptions, toPresenceOptions } from '../utils/houseUtils'
import { HOUSE_FIELD_LIMITS, houseSchema } from '../validators/House.validator'

interface HouseFormProps {
  existing?: HouseDetail
}

/** The form, once the edited house (if any) is read. */
function HouseForm({ existing }: HouseFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.houses)
  const presences = useHousePresences()
  const save = useSaveHouse(existing?.id)
  //#endregion

  //#region States
  const isNew = existing === undefined
  const pageTitle = isNew ? 'Add House' : 'Edit House'
  const [formError, setFormError] = useState<string>()
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<HouseFormValues>({
    resolver: zodResolver(houseSchema(isNew)),
    defaultValues: existing ? toHouseFormValues(existing) : EMPTY_HOUSE,
  })
  const presenceId = useWatch({ control, name: 'presenceId' })
  //#endregion

  //#region Functions
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const options = useHouseOptions(toPositiveInt(presenceId), debouncedSearch)
  const today = todayIsoDate()
  const parishOptions = toParishOptions(options.data?.parishes ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  const goToList = () => { void navigate(HOUSE_PATHS.list) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: HouseFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ presenceId: toPositiveInt(values.presenceId) ?? 0, fields: toHouseFields(values, existing) }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<HouseFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formHouse" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionHouse" title="House">
          <FormGrid cols={3}>
            <Show when={isNew}>
              <FormSelect id="ddlHouseDiocese" control={control} name="presenceId" label="Diocese" required placeholder="Select diocese" options={toPresenceOptions(presences.data ?? [])} loading={presences.isFetching} />
            </Show>
            <FormTextField id="txtHouseName" control={control} name="name" label="House Name" required autoFocus placeholder="Enter house name" maxLength={HOUSE_FIELD_LIMITS.houseName} />
            <FormSelect id="ddlHouseType" control={control} name="houseTypeId" label="House Type" required placeholder="Select house type" searchable={false} options={toLookupOptions(options.data?.houseTypes ?? [])} loading={options.isFetching} />
            <FormSelect id="ddlHouseParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={options.isFetching} disabled={presenceId === ''} />
            <FormTextField id="dtpBishopConsentOn" control={control} name="bishopConsentOn" label="Bishop Consent On" type="date" placeholder="Select bishop consent on" max={today} />
            <FormTextField id="dtpEstablishedOn" control={control} name="establishedOn" label="Established On" type="date" placeholder="Select established on" max={today} />
            <FormTextField id="dtpClosedOn" control={control} name="closedOn" label="Closed On" type="date" placeholder="Select closed on" />
          </FormGrid>
          <FormCheckbox id="chkHouseActive" control={control} name="isActive" label="Active" />
        </FormSection>

        <FormSection id="sectionHouseContact" title="Address And Contact">
          <FormGrid cols={3}>
            <FormTextField id="txtHouseAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={HOUSE_FIELD_LIMITS.address} />
            <FormTextField id="txtHouseAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={HOUSE_FIELD_LIMITS.address} />
            <FormTextField id="txtHouseCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={HOUSE_FIELD_LIMITS.city} />
            <FormTextField id="txtHouseZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={HOUSE_FIELD_LIMITS.zip} />
            <FormTextField id="txtHousePhone" control={control} name="phone" label="Phone" placeholder="Enter phone" maxLength={HOUSE_FIELD_LIMITS.phone} />
            <FormTextField id="txtHouseEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={HOUSE_FIELD_LIMITS.email} />
          </FormGrid>
          <FormTextarea id="txtaHouseNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={HOUSE_FIELD_LIMITS.notes} />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveHouse" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelHouse" variant="outline" onClick={goToList}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * Add House (`/add-house`, Provincial only) and Edit House (`/edit-house`, the house id in `location.state`): the diocese (a new house only), name, type, the parish it
 * lies in (searched on the server among the parishes of the presence's diocese), the bishop's consent and the dates, Active, address, contact and notes. An edit
 * reads the house first. Cancel and a saved form return to the list.
 */
export default function HouseFormPage() {
  const { pathname, state } = useLocation()
  const role = usePortalRole()
  const isEdit = pathname === HOUSE_PATHS.edit
  const id = houseIdFromState(state)
  const existing = useHouse(isEdit ? id : undefined)
  if (isEdit && id === undefined) return <Navigate to={HOUSE_PATHS.list} replace />
  if (!isEdit && !role.isProvincial) return <Navigate to={HOUSE_PATHS.list} replace />
  if (!isEdit) return <HouseForm />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title="Edit House">{errorMessage(existing.error)}</Alert>
  return <HouseForm key={existing.data.id} existing={existing.data} />
}
