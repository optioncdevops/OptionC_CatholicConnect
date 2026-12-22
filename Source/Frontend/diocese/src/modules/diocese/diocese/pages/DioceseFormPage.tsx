import { useCallback, useMemo, useState } from 'react'
import { BookOpen, Landmark, MapPin, Pencil, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormPanel, FormPanelSection, FormSelect, FormSpan, FormTextarea, FormTextField, FormRichTextEditor, Select, PrefixedFieldGroup } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { DioceseDetailsView } from './partials/DioceseDetailsView'
import { ProfileCompleteness } from './partials/ProfileCompleteness'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useDioceseOptions, useDioceseProfile, useUpdateDiocese } from '../hooks/useDiocese'
import type { DioceseFormValues } from '../types/Diocese.types'
import { DIOCESE_PATHS, toFormValues, toInput, toSelectOptions } from '../utils/dioceseUtils'
import { DIOCESE_FIELD_LIMITS, LANDLINE_COUNTRY_CODES, LANDLINE_DEFAULT_COUNTRY_CODE, dioceseSchema } from '../validators/Diocese.validator'

const PAGE_TITLE = 'Diocese Details'

/**
 * The signed-in user's diocese (legacy `/diocese-details`): the diocese is the one in the user's token. The page opens as read-only cards (no form control is loaded);
 * Edit on the page header opens the form, and Save or Cancel returns to the cards.
 */
export default function DioceseFormPage() {
  //#region Hooks
  const access = useFeatureAccess(DIOCESE_PATHS.details)
  const profile = useDioceseProfile()
  const options = useDioceseOptions()
  const save = useUpdateDiocese()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [isEditing, setIsEditing] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue, formState: { isDirty, isSubmitting } } = useForm<DioceseFormValues>({
    mode: 'onChange',
    resolver: zodResolver(dioceseSchema),
    values: profile.data ? toFormValues(profile.data) : undefined,
  })
  // The form has no default values (it is filled from the API record), so on the first render both values are still undefined.
  // What the form holds now, for the completeness button in the title row: undefined on the first render, before the record is loaded into the form.
  const allValues = useWatch({ control }) as Partial<DioceseFormValues>
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] }) as [string | undefined, string | undefined]
  const landlineCode = (useWatch({ control, name: 'landlineCountryCode' }) as string | undefined) ?? LANDLINE_DEFAULT_COUNTRY_CODE
  /** The code list; a code saved with the record that the list does not offer is added, so the select never shows blank. */
  const landlineCodeOptions = LANDLINE_COUNTRY_CODES.some((item) => item.value === landlineCode) ? LANDLINE_COUNTRY_CODES.map((item) => ({ value: item.value, label: item.label })) : [...LANDLINE_COUNTRY_CODES.map((item) => ({ value: item.value, label: item.label })), { value: landlineCode, label: landlineCode }]
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((state) => idToText(state.countryId) === countryId), [allStates, countryId])
  const stateIsStale = allStates !== undefined && countryId !== undefined && stateId !== undefined && !countryStates.some((state) => idToText(state.id) === stateId)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A state belongs to one country: when the country changes, a state of another country is cleared.
  useClearStaleValue(stateIsStale, stateId !== undefined && stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: DioceseFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values)))
      setIsEditing(false)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DioceseFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)

  /** Leaves the form without saving: what was typed is dropped and the cards show the saved record again. */
  const handleCancel = () => {
    setFormError(undefined)
    if (profile.data) reset(toFormValues(profile.data))
    setIsEditing(false)
  }

  const openEdit = () => { setIsEditing(true) }
  //#endregion

  //#region Render
  if (profile.isLoading || options.isLoading) return <PageSpinner />
  if (profile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const { bishops = [], priests = [], countries = [] } = options.data ?? {}

  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={(
        <Row gap={3}>
          <Show when={isEditing}>
            <ProfileCompleteness values={allValues} />
          </Show>
          <Show when={access.canWrite && isEditing}>
            <Text id="txtRequiredNote" tone="muted"><Text as="span" tone="danger" weight="bold">*</Text> Indicates a required field</Text>
          </Show>
          <Show when={access.canWrite && !isEditing}>
            <Button id="btnEditDiocese" variant="outline" startIcon={<Icon as={Pencil} />} onClick={openEdit}>Edit</Button>
          </Show>
        </Row>
      )} />
      <Show when={!isEditing && profile.data !== undefined}>
        {profile.data && options.data ? <DioceseDetailsView profile={profile.data} options={options.data} /> : null}
      </Show>
      <Show when={isEditing}>
      <Form id="formDiocese" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormPanel>
          <FormPanelSection id="sectionBasicInformation" title="Basic Information" description="Name, motto and leadership of the diocese." icon={<Icon as={Landmark} />}>
            <FormGrid cols={4}>
              <FormTextField id="txtCode" control={control} name="code" label="Diocese Id" placeholder="Assigned By The System" disabled />
              <FormTextField id="txtName" control={control} name="name" label="Diocese Name" required autoFocus placeholder="Enter Diocese Name" maxLength={DIOCESE_FIELD_LIMITS.name} />
              <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" required placeholder="Select Start Date" hint="Format: MM/DD/YYYY" max={today} />
              <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" required placeholder="Select Establishment Date" hint="Format: MM/DD/YYYY" max={today} />
              <FormSelect id="ddlBishop" control={control} name="bishopId" label="Bishop" required placeholder="Select Bishop" options={toSelectOptions(bishops)} />
              <FormSelect id="ddlBishopSecretary" control={control} name="bishopSecretaryId" required label="Bishop's Secretary" placeholder="Select Bishop's Secretary" options={toSelectOptions(priests)} />
              <FormSelect id="ddlVicarGeneral" control={control} name="vicarGeneralId" required label="Vicar General" placeholder="Select Vicar General" options={toSelectOptions(priests)} />
              <FormSelect id="ddlAdministrator" control={control} name="administratorId" required label="Administrator" placeholder="Select Administrator" options={toSelectOptions(bishops)} />
              <FormSpan>
                <FormTextarea id="txtMotto" control={control} name="motto" label="Motto" placeholder="Enter Motto" rows={3} maxLength={DIOCESE_FIELD_LIMITS.motto} showCount />
              </FormSpan>
            </FormGrid>
          </FormPanelSection>

          <FormPanelSection id="sectionAddressDetails" title="Address & Contact" description="Where the chancery is and how to reach it." icon={<Icon as={MapPin} />}>
            <FormGrid cols={2}>
              <FormTextField id="txtAddressLine1" control={control} name="addressLine1" label="Address Line 1" required placeholder="Enter Address Line 1" maxLength={DIOCESE_FIELD_LIMITS.address} />
              <FormTextField id="txtAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter Address Line 2" maxLength={DIOCESE_FIELD_LIMITS.address} />
            </FormGrid>
            <FormGrid cols={4}>
              <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select Country" options={toSelectOptions(countries)} />
              <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select State" options={toSelectOptions(countryStates)} />
              <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter City" maxLength={DIOCESE_FIELD_LIMITS.city} />
              <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter Zip Code" inputFormat="zip" />
            </FormGrid>
            <FormGrid cols={4}>
              <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter Email" maxLength={DIOCESE_FIELD_LIMITS.email} />
              <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter Mobile Number" inputFormat="phone" />
              <PrefixedFieldGroup label="Landline Number" htmlFor="ddlLandlineCountryCode">
                <Select id="ddlLandlineCountryCode" label="Landline Country Code" hideLabel placeholder="Select Code" clearable={false} options={landlineCodeOptions} value={landlineCode} onChange={(value) => { setValue('landlineCountryCode', value ?? LANDLINE_DEFAULT_COUNTRY_CODE, { shouldDirty: true, shouldValidate: true }) }} />
                <FormTextField id="txtLandlineNumber" control={control} name="phone" label="Landline Number Digits" hideLabel type="tel" placeholder="Enter Landline Number" inputFormat={landlineCode === LANDLINE_DEFAULT_COUNTRY_CODE ? 'phone' : 'digits'} maxLength={landlineCode === LANDLINE_DEFAULT_COUNTRY_CODE ? undefined : 14} />
              </PrefixedFieldGroup>
              <FormTextField id="txtFax" control={control} name="fax" label="Fax" inputMode="numeric" placeholder="Enter Fax" inputFormat="digits" maxLength={DIOCESE_FIELD_LIMITS.fax} />
              <FormSpan>
                <FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter Website" maxLength={DIOCESE_FIELD_LIMITS.website} />
              </FormSpan>
            </FormGrid>
          </FormPanelSection>

          <FormPanelSection id="sectionHistoryAndNotes" title="History & Notes" description="The story of the diocese and internal notes." icon={<Icon as={BookOpen} />}>
            <FormRichTextEditor id="txtaHistory" control={control} name="history" label="History" placeholder="Enter History" minHeight={140} maxLength={DIOCESE_FIELD_LIMITS.history} />
            <FormRichTextEditor id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter Notes" minHeight={140} maxLength={DIOCESE_FIELD_LIMITS.notes} />
          </FormPanelSection>
        </FormPanel>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveDiocese" type="submit" variant="primary" loading={isSubmitting} disabled={!isDirty}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelDiocese" variant="outline" onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
      </Show>
    </Stack>
  )
  //#endregion
}
