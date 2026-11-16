import { useCallback, useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useMissionParish, useMissionParishOptions, useSaveMissionParish } from '../hooks/useMissionParishes'
import type { MissionParishFormValues } from '../types/MissionParish.types'
import { MISSION_PARISH_PATHS, emptyMissionParish, missionParishIdFromState, missionParishOriginFromState, toFormValues, toInput, toSelectOptions, toStateOptions } from '../utils/missionParishUtils'
import { MISSION_PARISH_FIELD_LIMITS, missionParishSchema } from '../validators/MissionParish.validator'

const PAGE_TITLE = 'Mission Parish Details'

/**
 * Add (`/add-mission-parish`) and edit (`/edit-mission-parish`, the id in `location.state`) a mission parish (legacy `/add-sub-parish`,
 * `/sub-parish/:id`). The mission parish keeps its own address: choosing a parish no longer overwrites the state and country (a legacy
 * defect). Opened from a parish, the parish is chosen and Save or Cancel returns to that parish.
 */
export default function MissionParishFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === MISSION_PARISH_PATHS.edit
  const id = isEdit ? missionParishIdFromState(location.state) : undefined
  const origin = missionParishOriginFromState(location.state)
  const access = useFeatureAccess(MISSION_PARISH_PATHS.list)
  const existing = useMissionParish(id)
  const options = useMissionParishOptions()
  const save = useSaveMissionParish(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<'notes' | 'history'>('notes')
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<MissionParishFormValues>({
    resolver: zodResolver(missionParishSchema),
    defaultValues: emptyMissionParish(origin.mainParishId),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((state) => idToText(state.countryId) === countryId), [allStates, countryId])
  const stateIsStale = allStates !== undefined && !countryStates.some((state) => idToText(state.id) === stateId)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A state belongs to one country: when the country changes, a state of another country is cleared.
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: MissionParishFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values, !isEdit)))
      void navigate(origin.returnPath, { state: origin.returnState })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MissionParishFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors).join(' '))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={MISSION_PARISH_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const { parishes = [], countries = [], isAutoCode = false } = options.data ?? {}
  const showCode = isEdit || !isAutoCode
  const codeIsFirst = showCode && !isEdit

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formMissionParish" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information" description={isAutoCode && !isEdit ? 'The Id is generated when the mission parish is saved.' : undefined}>
          <FormGrid>
            <Show when={showCode}>
              <FormTextField id="txtCode" control={control} name="code" label="Id" required={!isEdit} disabled={isEdit} autoFocus={codeIsFirst} placeholder="Enter id" maxLength={MISSION_PARISH_FIELD_LIMITS.code} />
            </Show>
            <FormTextField id="txtName" control={control} name="name" label="Name" required autoFocus={!codeIsFirst} placeholder="Enter name" maxLength={MISSION_PARISH_FIELD_LIMITS.name} />
            <FormSelect id="ddlParish" control={control} name="mainParishId" label="Parish" required searchable placeholder="Select parish" options={toSelectOptions(parishes)} />
            <FormTextField id="txtPatron" control={control} name="patron" label="Patron" required placeholder="Enter patron" maxLength={MISSION_PARISH_FIELD_LIMITS.patron} />
            <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid>
            <FormSpan><FormTextField id="txtAddressLine1" control={control} name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={MISSION_PARISH_FIELD_LIMITS.address} /></FormSpan>
            <FormSpan><FormTextField id="txtAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={MISSION_PARISH_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={MISSION_PARISH_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toSelectOptions(countries)} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" options={toStateOptions(allStates ?? [], countryId)} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="12345 or 12345-6789" maxLength={MISSION_PARISH_FIELD_LIMITS.zip} />
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={MISSION_PARISH_FIELD_LIMITS.phone} />
            <FormTextField id="txtPhone" control={control} name="landline" label="Phone (Landline)" type="tel" placeholder="Enter phone" maxLength={MISSION_PARISH_FIELD_LIMITS.phone} />
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={MISSION_PARISH_FIELD_LIMITS.email} />
            <FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={MISSION_PARISH_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotesAndHistory" title="Notes And History">
          <Stack gap={3}>
            <Tabs id="tabsNotesAndHistory" items={[{ key: 'notes', id: 'tabNotes', label: 'Notes' }, { key: 'history', id: 'tabHistory', label: 'History' }]} value={tab} onChange={setTab} />
            <Show when={tab === 'notes'}><FormTextarea id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={6} /></Show>
            <Show when={tab === 'history'}><FormTextarea id="txtaHistory" control={control} name="history" label="History" placeholder="Enter history" rows={6} /></Show>
          </Stack>
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={X} />} id="btnCancelMissionParish" variant="outline" onClick={() => { void navigate(origin.returnPath, { state: origin.returnState }) }}>Cancel</Button>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMissionParish" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
