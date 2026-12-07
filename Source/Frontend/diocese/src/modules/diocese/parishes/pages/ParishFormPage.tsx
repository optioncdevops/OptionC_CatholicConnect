import { useCallback, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Plus, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormRichTextEditor } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useParish, useParishLogo, useParishOptions, useRemoveParishLogo, useSaveParish, useUploadParishLogo } from '../hooks/useParishes'
import type { ParishFormValues } from '../types/Parish.types'
import {
  PARISH_GENDER_OPTIONS, PARISH_MISSION_PATHS, PARISH_PATHS, emptyParish, parishIdFromState, parishReturnFromState, toFormValues, toInput, toSelectOptions, toStateOptions,
} from '../utils/parishUtils'
import { PARISH_FIELD_LIMITS, parishSchema } from '../validators/Parish.validator'
import { MissionParishGrid } from './partials/MissionParishGrid'
import { ParishLogoField } from './partials/ParishLogoField'

const PAGE_TITLE = 'Parish Details'

/**
 * Add (`/add-parish`) and edit (`/edit-parish`, the id in `location.state`) a parish (legacy `/add-parish-details`,
 * `/edit-parish-details/:id`). An add also creates the parish administrator's login and sets the pastor and clergy; an edit neither shows
 * nor sends the administrator account (the API keeps it). The logo (printed on the parish's certificates) is uploaded by its own calls: as soon as it is
 * chosen on an edit and right after the first save on an add (the Priests form pattern). The edit page lists the parish's mission parishes. Save and Cancel return to the
 * page that opened the form (the vicariate edit page) or to the parish list.
 */
export default function ParishFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === PARISH_PATHS.edit
  const id = isEdit ? parishIdFromState(location.state) : undefined
  const back = parishReturnFromState(location.state)
  const access = useFeatureAccess(PARISH_PATHS.list)
  const missionAccess = useFeatureAccess(PARISH_MISSION_PATHS.list)
  const existing = useParish(id)
  const options = useParishOptions()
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
  const schema = useMemo(() => parishSchema(!isEdit), [isEdit])
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<ParishFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyParish(),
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
  const { vicariates = [], freePastors = [], clergy = [], countries = [], isAutoCode = false } = options.data ?? {}
  const showCode = isEdit || !isAutoCode
  const codeIsFirst = showCode && !isEdit

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formParish" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information" description={isAutoCode && !isEdit ? 'The Id is generated when the parish is saved.' : undefined}>
          <FormGrid>
            <Show when={showCode}>
              <FormTextField id="txtCode" control={control} name="code" label="Id" required={!isEdit} disabled={isEdit} autoFocus={codeIsFirst} placeholder="Enter id" maxLength={PARISH_FIELD_LIMITS.code} />
            </Show>
            <FormTextField id="txtName" control={control} name="name" label="Name" required autoFocus={!codeIsFirst} placeholder="Enter name" maxLength={PARISH_FIELD_LIMITS.name} />
            <FormTextField id="txtPatron" control={control} name="patron" label="Patron" required placeholder="Enter patron" maxLength={PARISH_FIELD_LIMITS.patron} />
            <FormSelect id="ddlVicariate" control={control} name="vicariateId" label="Vicariate Name" placeholder="Select vicariate" clearable options={toSelectOptions(vicariates)} />
            <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
            <Show when={!isEdit}>
              <FormSelect id="ddlPastor" control={control} name="pastorId" label="Parish Priest" placeholder="Select parish priest" clearable options={toSelectOptions(freePastors)} hint="Only pastors without a parish are listed." />
              <FormMultiSelect id="ddlPastors" control={control} name="pastorIds" label="Pastors" placeholder="Select pastors" options={toSelectOptions(freePastors)} hint="Pastors who are not the parish priest; only pastors without a parish are listed." />
              <FormMultiSelect id="ddlAssociatePastors" control={control} name="associatePastorIds" label="Associate Pastors" placeholder="Select associate pastors" options={toSelectOptions(clergy)} />
              <FormMultiSelect id="ddlAssistantPastors" control={control} name="assistantPastorIds" label="Assistant Pastors" placeholder="Select assistant pastors" options={toSelectOptions(clergy)} />
            </Show>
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

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={4}>
            <FormSpan><FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" required maxLength={PARISH_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={PARISH_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toSelectOptions(countries)} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" options={toStateOptions(allStates ?? [], countryId)} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="12345 or 12345-6789" inputFormat="zip" />
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" inputFormat="phone" />
            <FormTextField id="txtPhone" control={control} name="landline" label="Phone (Landline)" type="tel" placeholder="Enter phone" inputFormat="phone" />
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={PARISH_FIELD_LIMITS.email} />
            <FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={PARISH_FIELD_LIMITS.website} />
          </FormGrid>
        </FormSection>

        <Show when={!isEdit}>
          <FormSection id="sectionUserAccount" title="User Account" description="The login of the parish administrator. It signs in to the Parish portal, not to this portal.">
            <FormGrid>
              <FormTextField id="txtAdminFirstName" control={control} name="adminFirstName" label="First Name" required placeholder="Enter first name" maxLength={PARISH_FIELD_LIMITS.adminName} />
              <FormTextField id="txtAdminLastName" control={control} name="adminLastName" label="Last Name" required placeholder="Enter last name" maxLength={PARISH_FIELD_LIMITS.adminName} />
              <FormRadioGroup id="rdoAdminGender" control={control} name="adminGender" legend="Gender" required inline options={[...PARISH_GENDER_OPTIONS]} />
              <FormTextField id="txtAdminEmail" control={control} name="adminEmail" label="Email" type="email" required placeholder="Enter email" maxLength={PARISH_FIELD_LIMITS.email} autoComplete="off" />
              <FormTextField id="txtAdminPassword" control={control} name="adminPassword" label="Password" type="password" required placeholder="Enter password" maxLength={PARISH_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
              <FormTextField id="txtAdminConfirmPassword" control={control} name="adminConfirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter password" maxLength={PARISH_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </FormGrid>
          </FormSection>
        </Show>

        <FormSection id="sectionHistoryAndLandmark" title="History And Landmark">
          <Stack gap={4}>
            <FormRichTextEditor id="txtaHistory" control={control} name="history" label="History" placeholder="Enter history" minHeight={160} />
            <FormTextField id="txtLandmark" control={control} name="landmark" label="Landmark" placeholder="Enter landmark" maxLength={PARISH_FIELD_LIMITS.landmark} />
            <FormRichTextEditor id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" minHeight={140} />
          </Stack>
        </FormSection>

        <Show when={isEdit && existing.data}>
          <FormSection id="sectionMissionParishDetails" title="Cluster Details">
            <SecondaryCard
              title="Clusters"
              actions={missionAccess.canWrite ? <Button size="sm" id="btnAddMissionParish" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(PARISH_MISSION_PATHS.add, { state: { mainParishId: id, returnTo: PARISH_PATHS.edit, returnId: id } }) }}>Add Cluster</Button> : undefined}
            >
              <MissionParishGrid rows={existing.data?.missionParishes ?? []} canOpen={missionAccess.canRead} />
            </SecondaryCard>
          </FormSection>
        </Show>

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
