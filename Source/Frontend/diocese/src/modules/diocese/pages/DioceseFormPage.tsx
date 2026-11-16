import { useCallback, useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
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
import { useDioceseOptions, useDioceseProfile, useUpdateDiocese } from '../hooks/useDiocese'
import type { DioceseFormValues } from '../types/Diocese.types'
import { DIOCESE_PATHS, toFormValues, toInput, toSelectOptions } from '../utils/dioceseUtils'
import { DIOCESE_FIELD_LIMITS, dioceseSchema } from '../validators/Diocese.validator'

const PAGE_TITLE = 'Diocese Details'

/** The signed-in user's diocese (legacy `/diocese-details`): edit only, the diocese is the one in the user's token. */
export default function DioceseFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DIOCESE_PATHS.details)
  const profile = useDioceseProfile()
  const options = useDioceseOptions()
  const save = useUpdateDiocese()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<'history' | 'notes'>('history')
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<DioceseFormValues>({
    resolver: zodResolver(dioceseSchema),
    values: profile.data ? toFormValues(profile.data) : undefined,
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
  const handleValid = async (values: DioceseFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DioceseFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors).join(' '))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (profile.isLoading || options.isLoading) return <PageSpinner />
  if (profile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const { bishops = [], priests = [], countries = [] } = options.data ?? {}

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formDiocese" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormTextField id="txtCode" control={control} name="code" label="Id" placeholder="Enter id" disabled />
            <FormTextField id="txtName" control={control} name="name" label="Diocese Name" required autoFocus placeholder="Enter diocese name" maxLength={DIOCESE_FIELD_LIMITS.name} />
            <FormTextField id="txtMotto" control={control} name="motto" label="Motto" placeholder="Enter motto" maxLength={DIOCESE_FIELD_LIMITS.motto} />
            <FormSelect id="ddlBishop" control={control} name="bishopId" label="Bishop" placeholder="Select bishop" options={toSelectOptions(bishops)} />
            <FormSelect id="ddlBishopSecretary" control={control} name="bishopSecretaryId" label="Bishop's Secretary" placeholder="Select priest" options={toSelectOptions(priests)} />
            <FormSelect id="ddlVicarGeneral" control={control} name="vicarGeneralId" label="Vicar General" placeholder="Select priest" options={toSelectOptions(priests)} />
            <FormSelect id="ddlAdministrator" control={control} name="administratorId" label="Administrator" placeholder="Select bishop" options={toSelectOptions(bishops)} />
            <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAddressDetails" title="Address Details">
          <FormGrid>
            <FormSpan><FormTextField id="txtAddressLine1" control={control} name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={DIOCESE_FIELD_LIMITS.address} /></FormSpan>
            <FormSpan><FormTextField id="txtAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={DIOCESE_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={DIOCESE_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toSelectOptions(countries)} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" options={toSelectOptions(countryStates)} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={DIOCESE_FIELD_LIMITS.zip} />
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={DIOCESE_FIELD_LIMITS.email} />
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={DIOCESE_FIELD_LIMITS.phone} />
            <FormTextField id="txtPhone" control={control} name="phone" label="Phone (Landline)" type="tel" placeholder="Enter phone" maxLength={DIOCESE_FIELD_LIMITS.phone} />
            <FormTextField id="txtFax" control={control} name="fax" label="Fax" inputMode="numeric" placeholder="Enter fax" maxLength={DIOCESE_FIELD_LIMITS.fax} />
            <FormSpan><FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={DIOCESE_FIELD_LIMITS.website} /></FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionHistoryAndNotes" title="History And Notes">
          <Stack gap={3}>
            <Tabs id="tabsHistoryAndNotes" items={[{ key: 'history', id: 'tabHistory', label: 'History' }, { key: 'notes', id: 'tabNotes', label: 'Notes' }]} value={tab} onChange={setTab} />
            <Show when={tab === 'history'}><FormTextarea id="txtaHistory" control={control} name="history" label="History" placeholder="Enter history" rows={6} /></Show>
            <Show when={tab === 'notes'}><FormTextarea id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={6} /></Show>
          </Stack>
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={X} />} id="btnCancelDiocese" variant="outline" onClick={() => { void navigate(DIOCESE_PATHS.home) }}>Cancel</Button>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveDiocese" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
