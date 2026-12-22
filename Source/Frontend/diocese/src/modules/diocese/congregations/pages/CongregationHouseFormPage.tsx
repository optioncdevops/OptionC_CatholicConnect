import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormRichTextEditor, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRecordWriteAccess } from '../hooks/useCongregationApprovals'
import { useCongregationHouse, useCongregationHouseOptions, useCongregationParishOptions, useSaveCongregationHouse } from '../hooks/useCongregationDetails'
import type { CongregationHouseDetail, CongregationHouseFormValues } from '../types/Congregation.types'
import {
  EMPTY_HOUSE,
  congregationRecordRoute,
  isPortalManagedForm,
  recordReturnTarget,
  recordStateFromLocation,
  toHouseFields,
  toHouseFormValues,
  toLookupOptions,
  toParishOptions,
  type CongregationKindConfig,
  type CongregationRecordState,
} from '../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, congregationHouseSchema } from '../validators/Congregation.validator'

interface HouseFormProps {
  kind: CongregationKindConfig
  target: CongregationRecordState
  existing?: CongregationHouseDetail
}

/**
 * Add House and Edit House: name, type, the parish it lies in (searched on the server among the parishes of the diocese), the bishop's consent and the dates, address, contact,
 * notes and Active. Save and Cancel return to the Houses tab of Congregation Details; a refused save stays on the page with the API's message.
 */
function HouseForm({ kind, target, existing }: HouseFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const canWrite = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('house'))
  const save = useSaveCongregationHouse(kind, target.presenceId, target.id)
  const options = useCongregationHouseOptions(kind, target.presenceId)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CongregationHouseFormValues>({ mode: 'onChange', resolver: zodResolver(congregationHouseSchema), defaultValues: existing ? toHouseFormValues(existing) : EMPTY_HOUSE })
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const parishes = useCongregationParishOptions(kind, undefined, debouncedSearch)
  //#endregion

  //#region Functions
  const pageTitle = target.id === undefined ? 'Add House' : canWrite ? 'Edit House' : 'View House'
  const today = todayIsoDate()
  const houseTypeOptions = toLookupOptions(options.data?.houseTypes ?? [])
  const parishOptions = toParishOptions(parishes.data ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  const goBack = () => {
    const back = recordReturnTarget(kind, 'house', target)
    void navigate(back.path, { state: back.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationHouseFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toHouseFields(values, existing)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationHouseFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id={`form${kind.label}House`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionHouse" title="House">
          <FormGrid cols={3}>
            <FormTextField id="txtHouseName" control={control} name="name" label="House Name" required autoFocus placeholder="Enter house name" maxLength={CONGREGATION_DETAIL_LIMITS.houseName} />
            <FormSelect id="ddlHouseType" control={control} name="houseTypeId" label="House Type" required placeholder="Select house type" options={houseTypeOptions} loading={options.isFetching} />
            <FormSelect id="ddlHouseParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={parishes.isFetching} />
            <FormTextField id="dtpBishopConsentOn" control={control} name="bishopConsentOn" label="Bishop Consent On" type="date" explainYearRange placeholder="Select bishop consent on" max={today} />
            <FormTextField id="dtpEstablishedOn" control={control} name="establishedOn" label="Established On" type="date" explainYearRange placeholder="Select established on" max={today} />
            <FormTextField id="dtpClosedOn" control={control} name="closedOn" label="Closed On" type="date" explainYearRange placeholder="Select closed on" />
          </FormGrid>
          <FormCheckbox fieldAligned id="chkHouseActive" control={control} name="isActive" label="Active" />
        </FormSection>

        <FormSection id="sectionHouseAddress" title="Address And Contact">
          <FormGrid cols={3}>
            <FormTextField id="txtHouseAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={CONGREGATION_DETAIL_LIMITS.address} />
            <FormTextField id="txtHouseAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={CONGREGATION_DETAIL_LIMITS.address} />
            <FormTextField id="txtHouseCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={CONGREGATION_DETAIL_LIMITS.city} />
            <FormTextField id="txtHouseZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" inputFormat="zip" />
            <FormTextField id="txtHousePhone" control={control} name="phone" label="Phone" type="tel" placeholder="Enter phone" inputFormat="phone" />
            <FormTextField id="txtHouseEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={CONGREGATION_DETAIL_LIMITS.email} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormRichTextEditor id="txtaHouseNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_DETAIL_LIMITS.notes} minHeight={140} />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button id={`btnSave${kind.label}House`} type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}House`} variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** Reads the edited house (if any) before the form is shown. */
function HouseFormLoader({ kind, target }: { kind: CongregationKindConfig; target: CongregationRecordState }) {
  const existing = useCongregationHouse(kind, target.id)
  if (target.id === undefined) return <HouseForm kind={kind} target={target} />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title="Edit House">{errorMessage(existing.error)}</Alert>
  return <HouseForm kind={kind} target={target} existing={existing.data} />
}

/**
 * The page of `/add-religious-men-congregation-house`, `/edit-religious-men-congregation-house` and their Women routes: the type and the mode from the route, the presence id (and
 * the house id of an edit) from `location.state`.
 */
export default function CongregationHouseFormPage() {
  const location = useLocation()
  const route = congregationRecordRoute(location.pathname, 'house')
  const target = recordStateFromLocation(location.state)
  if (!route) return <Navigate to="/" replace />
  if (!target || (route.mode === 'edit' && target.id === undefined)) return <Navigate to={route.kind.path} replace />
  const scoped = route.mode === 'edit' ? target : { ...target, id: undefined, record: undefined }
  return <HouseFormLoader key={`${route.kind.key}-${String(scoped.presenceId)}-${String(scoped.id ?? 0)}`} kind={route.kind} target={scoped} />
}
