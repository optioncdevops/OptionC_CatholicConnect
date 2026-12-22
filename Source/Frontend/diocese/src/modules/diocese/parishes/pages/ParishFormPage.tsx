import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextarea, FormTextField, FormRichTextEditor, Select, PrefixedFieldGroup } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useParishPrefill, useValidateOnce } from '../hooks/useParishPrefill'
import { useParish, useParishLogo, useParishOptions, useRemoveParishLogo, useSaveParish, useUploadParishLogo } from '../hooks/useParishes'
import type { ParishFormValues } from '../types/Parish.types'
import {
  PARISH_GENDER_OPTIONS, PARISH_PATHS, emptyParish, parishIdFromState, parishReturnFromState, toFormValues, toInput, savedClergyOf, toSelectOptions, toStateOptions, withSavedClergy,
} from '../utils/parishUtils'
import { LANDLINE_COUNTRY_CODES, LANDLINE_DEFAULT_COUNTRY_CODE } from '../../diocese/validators/Diocese.validator'
import { PARISH_FIELD_LIMITS, parishSchema } from '../validators/Parish.validator'
import { ParishLogoField } from './partials/ParishLogoField'

const ADD_TITLE = 'Add Parish'
const EDIT_TITLE = 'Edit Parish'

/** The country a new parish starts in (compared in lower case with the name the list sends). */
const DEFAULT_COUNTRY_NAME = 'united states'

/**
 * Add (`/add-parish`) and edit (`/edit-parish`, the id in `location.state`) a parish (legacy `/add-parish-details`,
 * `/edit-parish-details/:id`). An add also creates the parish administrator's login and sets the pastor and clergy; an edit shows the same controls (the clergy and the
 * administrator's name, gender and email, disabled, no password) for reference and sends neither (the API keeps them). The logo (printed on the parish's certificates) is uploaded by its own calls: as soon as it is
 * chosen on an edit and right after the first save on an add (the Priests form pattern). The edit page lists the parish's mission parishes. Save and Cancel return to the
 * page that opened the form (the vicariate edit page) or to the parish list.
 */
export default function ParishFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === PARISH_PATHS.edit
  const PAGE_TITLE = isEdit ? EDIT_TITLE : ADD_TITLE
  const id = isEdit ? parishIdFromState(location.state) : undefined
  const back = parishReturnFromState(location.state)
  const access = useFeatureAccess(PARISH_PATHS.list)
  const existing = useParish(id)
  const options = useParishOptions()
  const prefilled = useParishPrefill(location.state, options.data, isEdit)
  const save = useSaveParish(id)
  const logo = useParishLogo(id)
  const uploadLogo = useUploadParishLogo()
  const removeLogo = useRemoveParishLogo()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [pendingLogo, setPendingLogo] = useState<File>()
  //#endregion

  //#region Form
  const isAutoCode = options.data?.isAutoCode ?? false
  const codeRequired = !isEdit && !isAutoCode
  const schema = useMemo(() => parishSchema(!isEdit, codeRequired), [isEdit, codeRequired])
  const { control, handleSubmit, setValue, getValues, trigger, formState: { isDirty, isSubmitting } } = useForm<ParishFormValues>({
    mode: 'onChange',
    resolver: zodResolver(schema),
    defaultValues: emptyParish(),
    values: existing.data ? toFormValues(existing.data) : prefilled?.values,
  })
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })
  const landlineCode = (useWatch({ control, name: 'landlineCountryCode' }) as string | undefined) ?? LANDLINE_DEFAULT_COUNTRY_CODE
  useValidateOnce(prefilled !== undefined, trigger)
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((state) => idToText(state.countryId) === countryId), [allStates, countryId])
  const stateIsStale = allStates !== undefined && !countryStates.some((state) => idToText(state.id) === stateId)
  /** The code list; a code saved with the record that the list does not offer is added, so the select never shows blank. */
  const landlineCodeOptions = LANDLINE_COUNTRY_CODES.some((item) => item.value === landlineCode) ? LANDLINE_COUNTRY_CODES.map((item) => ({ value: item.value, label: item.label })) : [...LANDLINE_COUNTRY_CODES.map((item) => ({ value: item.value, label: item.label })), { value: landlineCode, label: landlineCode }]
  const defaultCountry = (options.data?.countries ?? []).find((country) => country.name.trim().toLowerCase() === DEFAULT_COUNTRY_NAME)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A new parish starts in the United States; it is set once, when the lists arrive, so a country the person clears or changes later stays as chosen.
  const countryDefaulted = useRef(false)
  useEffect(() => {
    if (isEdit || countryDefaulted.current || defaultCountry === undefined || prefilled !== undefined) return
    countryDefaulted.current = true
    if (getValues('countryId') === '') setValue('countryId', idToText(defaultCountry.id))
  }, [isEdit, defaultCountry, prefilled, getValues, setValue])
  // A state belongs to one country: when the country changes, a state of another country is cleared.
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const sendLogo = async (file: File) => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, await uploadLogo.mutateAsync({ id, image: file }))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const dropLogo = async () => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, await removeLogo.mutateAsync(id))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const handleValid = async (values: ParishFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toInput(values, !isEdit))
      notify.result(PAGE_TITLE, result)
      if (!isEdit && typeof result.data === 'number' && pendingLogo) {
        try {
          await uploadLogo.mutateAsync({ id: result.data, image: pendingLogo })
        } catch (e) {
          notify.failure(PAGE_TITLE, e)
        }
      }
      void navigate(back.path, { state: back.state })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ParishFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={PARISH_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const { vicariates = [], freePastors = [], clergy = [], countries = [] } = options.data ?? {}
  const showCode = isEdit || !isAutoCode
  const codeIsFirst = showCode && !isEdit
  // On an edit the clergy controls list every priest, plus the priests the parish already has, so a saved value is always shown by name.
  const editClergy = withSavedClergy(clergy, savedClergyOf(existing.data))
  const clergyHint = 'Shown for reference; the clergy are not changed on this form.'

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={prefilled !== undefined}>
        <Alert tone="info" title="Filled From The Chat">
          {prefilled && prefilled.unmatched.length > 0 ? `Check the fields that are still empty. These values were not found in the lists, so choose them yourself: ${prefilled.unmatched.join(', ')}.` : 'Check the values and complete the fields that are still empty before you save.'}
        </Alert>
      </Show>
      <Form id="formParish" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information" description={isAutoCode && !isEdit ? 'The Id is generated when the parish is saved.' : undefined}>
          <FormGrid cols={4}>
            <FormTextField id="txtCode" control={control} name="code" label="Parish Id" required={codeIsFirst} disabled={!codeIsFirst} autoFocus={codeIsFirst} placeholder={showCode ? 'Enter Parish Id' : 'Assigned By The System'} maxLength={PARISH_FIELD_LIMITS.code} />
            <FormTextField id="txtName" control={control} name="name" label="Parish Name" required autoFocus={!codeIsFirst} placeholder="Enter Parish Name" maxLength={PARISH_FIELD_LIMITS.name} />
            <FormSelect id="ddlVicariate" control={control} name="vicariateId" label="Deanery" placeholder="Select Deanery" clearable options={toSelectOptions(vicariates)} />
            <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" explainYearRange required placeholder="Select Start Date" max={today} />
            <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" explainYearRange required placeholder="Select Establishment Date" max={today} />
            <FormSelect id="ddlPastor" control={control} name="pastorId" label="Parish Priest" placeholder="Select Parish Priest" clearable disabled={isEdit} options={toSelectOptions(isEdit ? editClergy : freePastors)} hint={isEdit ? clergyHint : 'Only pastors without a parish are listed.'} />
            <FormMultiSelect id="ddlPastors" control={control} name="pastorIds" label="Pastors" placeholder="Select Pastors" disabled={isEdit} options={toSelectOptions(isEdit ? editClergy : freePastors)} hint={isEdit ? clergyHint : 'Pastors who are not the parish priest; only pastors without a parish are listed.'} />
            <FormMultiSelect id="ddlAssociatePastors" control={control} name="associatePastorIds" label="Associate Pastors" placeholder="Select Associate Pastors" disabled={isEdit} options={toSelectOptions(isEdit ? editClergy : clergy)} hint={isEdit ? clergyHint : undefined} />
            <FormMultiSelect id="ddlAssistantPastors" control={control} name="assistantPastorIds" label="Assistant Pastors" placeholder="Select Assistant Pastors" disabled={isEdit} options={toSelectOptions(isEdit ? editClergy : clergy)} hint={isEdit ? clergyHint : undefined} />
            <FormSpan span={3}>
              <FormTextarea id="txtPatron" control={control} name="patron" label="Patron" required rows={2} placeholder="Enter Patron" maxLength={PARISH_FIELD_LIMITS.patron} showCount />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionParishLogo" title="Logo" description="A PNG or JPEG file of at most 1 MB, printed on the parish's certificates; a new parish's logo is uploaded after the first save.">
          <ParishLogoField
            saved={logo.data}
            loading={logo.isLoading}
            pending={pendingLogo}
            onPendingChange={setPendingLogo}
            canWrite={access.canWrite}
            immediate={isEdit}
            busy={removeLogo.isPending || uploadLogo.isPending}
            onUpload={sendLogo}
            onRemove={dropLogo}
            pageTitle={PAGE_TITLE}
          />
        </FormSection>

        <FormSection id="sectionAddressDetails" title="Address">
          <FormGrid cols={4}>
            <FormSpan><FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" required maxLength={PARISH_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter City" maxLength={PARISH_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select Country" options={toSelectOptions(countries)} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select State" options={toStateOptions(allStates ?? [], countryId)} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter Zip Code" inputFormat="zip" />
            <FormSpan><FormTextField id="txtLandmark" control={control} name="landmark" label="Landmark" placeholder="Enter Landmark" maxLength={PARISH_FIELD_LIMITS.landmark} /></FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={4}>
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter Mobile Number" inputFormat="phone" />
            <PrefixedFieldGroup label="Phone (Landline)" htmlFor="ddlLandlineCountryCode">
              <Select id="ddlLandlineCountryCode" label="Landline Country Code" hideLabel placeholder="Select Code" clearable={false} options={landlineCodeOptions} value={landlineCode} onChange={(value) => { setValue('landlineCountryCode', value ?? LANDLINE_DEFAULT_COUNTRY_CODE, { shouldDirty: true, shouldValidate: true }) }} />
              <FormTextField id="txtPhone" control={control} name="landline" label="Phone (Landline) Number" hideLabel type="tel" placeholder="Enter Phone (Landline)" inputFormat={landlineCode === LANDLINE_DEFAULT_COUNTRY_CODE ? 'phone' : 'digits'} maxLength={landlineCode === LANDLINE_DEFAULT_COUNTRY_CODE ? undefined : 14} />
            </PrefixedFieldGroup>
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter Email" maxLength={PARISH_FIELD_LIMITS.email} />
            <FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter Website" maxLength={PARISH_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionUserAccount" title="User Account" description={isEdit ? 'The login of the parish administrator. It is shown for reference and is not changed here.' : 'The login of the parish administrator. It signs in to the Parish portal, not to this portal.'}>
          <FormGrid cols={4}>
            <FormTextField id="txtAdminFirstName" control={control} name="adminFirstName" label="First Name" required={!isEdit} disabled={isEdit} placeholder="Enter First Name" maxLength={PARISH_FIELD_LIMITS.adminName} />
            <FormTextField id="txtAdminLastName" control={control} name="adminLastName" label="Last Name" required={!isEdit} disabled={isEdit} placeholder="Enter Last Name" maxLength={PARISH_FIELD_LIMITS.adminName} />
            <FormRadioGroup id="rdoAdminGender" control={control} name="adminGender" legend="Gender" required={!isEdit} disabled={isEdit} inline options={[...PARISH_GENDER_OPTIONS]} />
            <FormTextField id="txtAdminEmail" control={control} name="adminEmail" label="Email" type="email" required={!isEdit} disabled={isEdit} placeholder="Enter Email" maxLength={PARISH_FIELD_LIMITS.email} autoComplete="off" />
            <Show when={!isEdit}>
              <FormTextField id="txtAdminPassword" control={control} name="adminPassword" label="Password" type="password" required placeholder="Enter Password" maxLength={PARISH_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
              <FormTextField id="txtAdminConfirmPassword" control={control} name="adminConfirmPassword" label="Confirm Password" type="password" required placeholder="Re-Enter Password" maxLength={PARISH_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionHistoryAndNotes" title="History And Notes">
          <Stack gap={4}>
            <FormRichTextEditor id="txtaHistory" control={control} name="history" label="History" placeholder="Enter History" minHeight={160} maxLength={PARISH_FIELD_LIMITS.history} />
            <FormRichTextEditor id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter Notes" minHeight={140} maxLength={PARISH_FIELD_LIMITS.notes} />
          </Stack>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveParish" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelParish" variant="outline" onClick={() => { void navigate(back.path, { state: back.state }) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
