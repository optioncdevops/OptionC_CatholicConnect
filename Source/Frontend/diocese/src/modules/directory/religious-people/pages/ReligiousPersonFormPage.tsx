import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSwitch, FormTextField, FormRichTextEditor } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, joinFilled } from '@app/utilities/valueConvert'
import { useCreateReligiousPerson, useReligiousPerson, useReligiousPersonOptions, useUpdateReligiousPerson, useUploadReligiousPhoto } from '../hooks/useReligiousPeople'
import type { ReligiousKind, ReligiousPersonFormValues } from '../types/ReligiousPerson.types'
import { RELIGIOUS_CHOOSES_PARISH } from '../utils/religiousPortal'
import {
  RELIGIOUS_KINDS, emptyReligiousPerson, religiousIdFromState, religiousKindFromPath, toReligiousPersonFormValues, toReligiousPersonInput, toReligiousPersonUpdateInput,
} from '../utils/religiousPersonUtils'
import { RELIGIOUS_FIELD_LIMITS, RELIGIOUS_KIND_RULES, RELIGIOUS_PASSWORD_HINT, religiousPersonSchema } from '../validators/ReligiousPerson.validator'
import { EducationCard } from './partials/EducationCard'
import { FormationCard } from './partials/FormationCard'
import { PersonAddressFields } from './partials/PersonAddressFields'
import { PhotoCard } from './partials/PhotoCard'
import { SacramentFields } from './partials/SacramentFields'

/** The country a new person starts in (compared in lower case with the name the list sends). */
const DEFAULT_COUNTRY_NAME = 'united states'

/** Add (`/add-religious-man`, ...) and edit (`/edit-religious-man`, ..., the id in `location.state`) one person of the page's kind. */
export default function ReligiousPersonFormPage() {
  const { pathname, state } = useLocation()
  const kind = religiousKindFromPath(pathname)
  const isEdit = pathname === RELIGIOUS_KINDS[kind].editPath
  const id = isEdit ? religiousIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={RELIGIOUS_KINDS[kind].listPath} replace />
  return <ReligiousPersonForm key={`${pathname}-${String(id ?? 0)}`} kind={kind} id={id} />
}

/**
 * The person form (legacy "Add/Edit Religious Man Details", "... Woman ...", "Seminarian"): the basic information (the parish only in the Diocese portal), the
 * physical and mailing address, the sacraments, the education and formation grids, the notes (legacy Tags) and the sign-in account, saved as one JSON body; the
 * photo (edit only) has its own upload. An empty password on an edit keeps the current one. Cancel and a saved form return to the list.
 */
function ReligiousPersonForm({ kind, id }: { kind: ReligiousKind; id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = RELIGIOUS_KINDS[kind]
  const isEdit = id !== undefined
  const access = useFeatureAccess(config.listPath)
  const existing = useReligiousPerson(kind, id)
  const options = useReligiousPersonOptions(kind)
  const create = useCreateReligiousPerson(kind)
  const update = useUpdateReligiousPerson(kind)
  const uploadPhoto = useUploadReligiousPhoto(kind)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [pendingPhoto, setPendingPhoto] = useState<File>()
  //#endregion

  //#region Form
  const rules = RELIGIOUS_KIND_RULES[kind]
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => religiousPersonSchema({ kind, choosesParish: RELIGIOUS_CHOOSES_PARISH, passwordRequired: !isEdit, stateRequired }), [kind, isEdit, stateRequired])
  const values = useMemo(() => (existing.data ? toReligiousPersonFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, setValue, getValues, formState: { isDirty, isSubmitting } } = useForm<ReligiousPersonFormValues>({
    mode: 'onChange',
    resolver: zodResolver(schema),
    defaultValues: emptyReligiousPerson(),
    values,
  })
  const [parishId, missionParishId, isMailingSameAsPhysical, hasPortalAccess, firstName, lastName] = useWatch({
    control, name: ['parishId', 'missionParishId', 'isMailingSameAsPhysical', 'hasPortalAccess', 'firstName', 'lastName'],
  })
  const missionParishes = useMemo(
    () => (options.data?.missionParishes ?? []).filter((mission) => !RELIGIOUS_CHOOSES_PARISH || idToText(mission.mainParishId) === parishId),
    [options.data?.missionParishes, parishId],
  )
  const defaultCountry = countries?.find((country) => country.countryName.trim().toLowerCase() === DEFAULT_COUNTRY_NAME)
  const clearMission = useCallback(() => { setValue('missionParishId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A new person starts in the United States (the physical and mailing address); set once when the list arrives so any later change stays as chosen.
  const countryDefaulted = useRef(false)
  useEffect(() => {
    if (isEdit || countryDefaulted.current || defaultCountry === undefined) return
    countryDefaulted.current = true
    if (getValues('countryId') === '') setValue('countryId', idToText(defaultCountry.countryId))
    if (getValues('mailingCountryId') === '') setValue('mailingCountryId', idToText(defaultCountry.countryId))
  }, [isEdit, defaultCountry, getValues, setValue])
  // The mission parish is kept by the Parish portal and no longer edited here; in the Diocese portal it is cleared when the parish changes (the API refuses the pair).
  useClearStaleValue(!missionParishes.some((mission) => idToText(mission.id) === missionParishId), missionParishId !== '', clearMission)
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate(config.listPath) }
  //#endregion

  //#region Handlers
  const handleValid = async (formValues: ReligiousPersonFormValues) => {
    setFormError(undefined)
    try {
      const result = id === undefined
        ? await create.mutateAsync(toReligiousPersonInput(formValues, RELIGIOUS_CHOOSES_PARISH))
        : await update.mutateAsync(toReligiousPersonUpdateInput(id, formValues, RELIGIOUS_CHOOSES_PARISH))
      notify.result(config.formTitle, result)
      // A new person's photo is uploaded right after the first save (the file travels by its own endpoint).
      if (id === undefined && pendingPhoto && typeof result.data === 'number') {
        try { notify.result(config.formTitle, await uploadPhoto.mutateAsync({ id: result.data, photo: pendingPhoto })) } catch (e) { notify.failure(config.formTitle, e) }
      }
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ReligiousPersonFormValues>) => {
    notify.error(config.formTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={config.formTitle}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={config.formTitle}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={`${isEdit ? 'Edit' : 'Add'} ${config.singular}`} />
      <Form id="formReligiousPerson" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={config.formTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormSelect control={control} id="ddlPrefix" name="prefixId" label="Prefix" placeholder="Select prefix" options={options.data.prefixes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={RELIGIOUS_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={RELIGIOUS_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={RELIGIOUS_FIELD_LIMITS.name} />
            <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" wideYearRange required placeholder="Select date of birth" max={today} />
            <FormSelect control={control} id="ddlBloodGroup" name="bloodGroupId" label="Blood Group" required={rules.bloodGroupRequired} placeholder="Select blood group" options={options.data.bloodGroups.map((item) => ({ value: idToText(item.id), label: item.code }))} />
            <Show when={RELIGIOUS_CHOOSES_PARISH}>
              <FormSelect control={control} id="ddlParish" name="parishId" label="Name Of Parish" required={rules.parishRequired} placeholder="Select name of parish" options={options.data.parishes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
            </Show>
            <FormSelect control={control} id="ddlDesignation" name="designationId" label="Designation" required placeholder="Select designation" options={options.data.designations.map((item) => ({ value: idToText(item.id), label: item.name }))} />
            <FormTextField control={control} id="txtConsecrators" name="consecrators" label="Consecrators" placeholder="Enter consecrators" maxLength={RELIGIOUS_FIELD_LIMITS.consecrators} />
            <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" inputFormat="phone" />
            <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={RELIGIOUS_FIELD_LIMITS.email} autoComplete="off" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionPhysicalAddress" title="Physical Address">
          <PersonAddressFields control={control} setValue={setValue} options={options.data} kind="physical" />
        </FormSection>

        <FormSection id="sectionMailingAddress" title="Mailing Address">
          <Stack gap={4}>
            <FormSwitch control={control} id="chkMailingSameAsPhysical" name="isMailingSameAsPhysical" label="Same As Physical Address" />
            <Show when={!isMailingSameAsPhysical}>
              <PersonAddressFields control={control} setValue={setValue} options={options.data} kind="mailing" />
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionSacraments" title="Sacraments">
          <SacramentFields control={control} />
        </FormSection>

        <FormSection id="sectionEducation" title="Education">
          <EducationCard control={control} options={options.data} canWrite={access.canWrite} pageTitle={config.formTitle} />
        </FormSection>

        <FormSection id="sectionFormation" title="Formation">
          <FormationCard control={control} options={options.data} canWrite={access.canWrite} pageTitle={config.formTitle} />
        </FormSection>

        <FormSection id="sectionNotes" title="Tags">
          <FormRichTextEditor id="txtaNotes" control={control} name="notes" label="Tags" placeholder="Enter tags" minHeight={140} />
        </FormSection>

        <FormSection id="sectionAccessSecurity" title="Access And Security">
          <Stack gap={4}>
            <FormSwitch fieldAligned control={control} id="chkPortalAccess" name="hasPortalAccess" label="Allow Sign-In Access" />
            <Show when={hasPortalAccess}>
              <FormGrid>
                <FormTextField control={control} id="txtLoginEmail" name="loginEmail" label="Sign-In Email" type="email" required placeholder="Enter sign-in email" maxLength={RELIGIOUS_FIELD_LIMITS.email} autoComplete="off" />
                <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" required={!isEdit} placeholder="Enter password" maxLength={RELIGIOUS_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={isEdit ? 'Leave empty to keep the current password.' : RELIGIOUS_PASSWORD_HINT} />
                <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" required={!isEdit} placeholder="Enter confirm password" maxLength={RELIGIOUS_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
              </FormGrid>
              <FormSwitch fieldAligned control={control} id="chkAccountActive" name="isActive" label="Account Active" description="A disabled account cannot sign in." />
              <Show when={isEdit}>
              <FormSwitch fieldAligned control={control} id="chkAccountLocked" name="isLocked" label="Locked Out Of Account" description="A locked account cannot sign in until it is unlocked." />
              </Show>
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionPhoto" title="Photo" description="A PNG or JPEG file of at most 1 MB; a new person's photo is uploaded after the first save.">
          <PhotoCard
            kind={kind}
            id={id}
            name={joinFilled([firstName, lastName], ' ')}
            pending={pendingPhoto}
            onPendingChange={setPendingPhoto}
            hasPhoto={existing.data?.person.hasPhoto === true}
            canWrite={access.canWrite}
            pageTitle={config.formTitle}
          />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSavePerson" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelPerson" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
