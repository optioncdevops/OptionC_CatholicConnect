import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { BookOpen, Church, GraduationCap, History, IdCard, Image, KeyRound, MapPin, Save, Tags, UserRound, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea, FormAddressLines } from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Tabs, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import {
  usePriest, usePriestOptions, usePriestPhoto, usePriestSignature, useRemovePriestPhoto, useRemovePriestSignature, useSavePriest, useUploadPriestPhoto, useUploadPriestSignature,
} from '../hooks/usePriests'
import type { PriestEducationRow, PriestFormationRow, PriestFormValues } from '../types/Priest.types'
import {
  PRIEST_PATHS, PRIEST_ROLE, emptyPriest, priestIdFromState, toFormValues, toInput, toParishOptions, toSelectOptions, toStateOptions,
} from '../utils/priestUtils'
import { PRIEST_FIELD_LIMITS, priestSchema } from '../validators/Priest.validator'
import { PriestEducationTab } from './partials/PriestEducationTab'
import { PriestFormationTab } from './partials/PriestFormationTab'
import { PriestHistoryTab } from './partials/PriestHistoryTab'
import { PriestImageField } from './partials/PriestImageField'
import { PriestSacramentsTab } from './partials/PriestSacramentsTab'

/** The country a new pastor starts in (compared in lower case with the name the list sends). */
const DEFAULT_COUNTRY_NAME = 'united states'

const ADD_TITLE = 'Add Pastor'
const EDIT_TITLE = 'Edit Pastor'

type TabKey = 'sacraments' | 'education' | 'formation' | 'history' | 'notes'

/**
 * Add (`/add-priest`) and edit (`/edit-priest`, the id in `location.state`) a pastor (legacy `/add-priests`, `/add-priests/:id`). An add also creates the sign-in account and posts the
 * pastor to the chosen parish; an edit never shows the password and keeps it unless a new one is typed, and the role and the parish are not changed (Pastor Transfer does that). The
 * photo and the signature are uploaded as soon as they are chosen on an edit and right after the first save on an add.
 */
export default function PriestFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === PRIEST_PATHS.edit
  const PAGE_TITLE = isEdit ? EDIT_TITLE : ADD_TITLE
  const id = isEdit ? priestIdFromState(location.state) : undefined
  const access = useFeatureAccess(PRIEST_PATHS.list)
  const existing = usePriest(id)
  const options = usePriestOptions()
  const save = useSavePriest(id)
  const photo = usePriestPhoto(id, existing.data?.priest.hasPhoto ?? false)
  const signature = usePriestSignature(id, existing.data?.priest.hasSignature ?? false)
  const uploadPhoto = useUploadPriestPhoto()
  const removePhoto = useRemovePriestPhoto()
  const uploadSignature = useUploadPriestSignature()
  const removeSignature = useRemovePriestSignature()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<TabKey>('sacraments')
  const [pendingPhoto, setPendingPhoto] = useState<File>()
  const [pendingSignature, setPendingSignature] = useState<File>()
  //#endregion

  //#region Form
  const schema = useMemo(() => priestSchema(!isEdit), [isEdit])
  const { control, handleSubmit, setValue, getValues, formState: { isDirty, isSubmitting } } = useForm<PriestFormValues>({
    mode: 'onChange',
    resolver: zodResolver(schema),
    defaultValues: emptyPriest(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [roleId, parishId, countryId, stateId, mailingCountryId, mailingStateId, missionParishId, hasPortalAccess, mailingSameAsAddress, education, formation] = useWatch({
    control,
    name: ['roleId', 'parishId', 'countryId', 'stateId', 'mailingCountryId', 'mailingStateId', 'missionParishId', 'hasPortalAccess', 'mailingSameAsAddress', 'education', 'formation'],
  })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const states = options.data?.states
  const missionParishes = options.data?.missionParishes
  const stateIsStale = states !== undefined && stateId !== '' && !states.some((state) => idToText(state.id) === stateId && idToText(state.countryId) === countryId)
  const mailingStateIsStale = states !== undefined && mailingStateId !== '' && !states.some((state) => idToText(state.id) === mailingStateId && idToText(state.countryId) === mailingCountryId)
  const missionParishIsStale = missionParishes !== undefined && missionParishId !== '' && !missionParishes.some((missionParish) => idToText(missionParish.id) === missionParishId && idToText(missionParish.parishId) === parishId)
  const defaultCountry = (options.data?.countries ?? []).find((country) => country.name.trim().toLowerCase() === DEFAULT_COUNTRY_NAME)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const clearMailingState = useCallback(() => { setValue('mailingStateId', '', { shouldDirty: true }) }, [setValue])
  const clearMissionParish = useCallback(() => { setValue('missionParishId', '', { shouldDirty: true }) }, [setValue])
  const changeEducation = useCallback((rows: PriestEducationRow[]) => { setValue('education', rows, { shouldDirty: true }) }, [setValue])
  const changeFormation = useCallback((rows: PriestFormationRow[]) => { setValue('formation', rows, { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A new pastor starts in the United States (the address and the mailing address); it is set once, when the lists arrive, so a country the person clears or changes later stays as chosen.
  const countryDefaulted = useRef(false)
  useEffect(() => {
    if (isEdit || countryDefaulted.current || defaultCountry === undefined) return
    countryDefaulted.current = true
    if (getValues('countryId') === '') setValue('countryId', idToText(defaultCountry.id))
    if (getValues('mailingCountryId') === '') setValue('mailingCountryId', idToText(defaultCountry.id))
  }, [isEdit, defaultCountry, getValues, setValue])
  // A state belongs to one country: when the country changes, a state of another is cleared. The mission parish (kept by the Parish portal, no longer edited here) belongs to one parish: when the parish changes, it is cleared.
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  useClearStaleValue(mailingStateIsStale, mailingStateId !== '', clearMailingState)
  useClearStaleValue(missionParishIsStale, missionParishId !== '', clearMissionParish)
  //#endregion

  //#region Handlers
  const sendImage = async (kind: 'photo' | 'signature', file: File) => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, kind === 'photo' ? await uploadPhoto.mutateAsync({ id, image: file }) : await uploadSignature.mutateAsync({ id, image: file }))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const dropImage = async (kind: 'photo' | 'signature') => {
    if (id === undefined) return
    try {
      notify.result(PAGE_TITLE, kind === 'photo' ? await removePhoto.mutateAsync(id) : await removeSignature.mutateAsync(id))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const handleValid = async (values: PriestFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toInput(values, !isEdit))
      notify.result(PAGE_TITLE, result)
      if (!isEdit && typeof result.data === 'number') {
        const newId = result.data
        for (const [file, upload] of [[pendingPhoto, uploadPhoto], [pendingSignature, uploadSignature]] as const) {
          if (!file) continue
          try {
            await upload.mutateAsync({ id: newId, image: file })
          } catch (e) {
            notify.failure(PAGE_TITLE, e)
          }
        }
      }
      void navigate(PRIEST_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PriestFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={PRIEST_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const o = options.data
  const isBishop = roleId === String(PRIEST_ROLE.bishop)
  const tabs = [
    { key: 'sacraments' as const, id: 'tabSacraments', label: 'Sacraments', icon: <Icon as={Church} /> },
    { key: 'education' as const, id: 'tabEducation', label: 'Education', icon: <Icon as={GraduationCap} /> },
    { key: 'formation' as const, id: 'tabFormation', label: 'Formation', icon: <Icon as={BookOpen} /> },
    ...(isEdit ? [{ key: 'history' as const, id: 'tabHistory', label: 'History', icon: <Icon as={History} /> }] : []),
    { key: 'notes' as const, id: 'tabNotes', label: 'Tags', icon: <Icon as={Tags} /> },
  ]

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formPriest" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information" description="Name, role, parish and contact of the pastor." icon={<Icon as={UserRound} />}>
          <FormGrid>
            <FormSelect id="ddlPrefix" control={control} name="prefixId" label="Prefix" placeholder="Select prefix" clearable options={toSelectOptions(o?.prefixes ?? [])} />
            <FormTextField id="txtFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={PRIEST_FIELD_LIMITS.name} />
            <FormTextField id="txtMiddleName" control={control} name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={PRIEST_FIELD_LIMITS.middleName} />
            <FormTextField id="txtLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={PRIEST_FIELD_LIMITS.name} />
            <FormTextField id="dtpBirthDate" control={control} name="birthDate" label="Date of Birth" type="date" explainYearRange required placeholder="Select date of birth" max={today} />
            <FormSelect id="ddlBloodGroup" control={control} name="bloodGroupId" label="Blood Group" required placeholder="Select blood group" options={toSelectOptions(o?.bloodGroups ?? [])} />
            <FormSelect id="ddlRole" control={control} name="roleId" label="Role" required disabled={isEdit} placeholder="Select role" options={toSelectOptions(o?.roles ?? [])} />
            <Show when={!isBishop}>
              <FormSelect id="ddlParish" control={control} name="parishId" label="Name of Parish" disabled={isEdit} placeholder="Select parish" clearable options={toParishOptions(o?.parishes ?? [])} hint={isEdit ? 'A pastor is moved to another parish with Pastor Transfer.' : undefined} />
              <Show when={!isEdit && roleId === String(PRIEST_ROLE.pastor) && parishId !== ''}>
                <FormCheckbox id="chkIsParishPriest" control={control} name="isParishPriest" label="Parish Priest" />
              </Show>
            </Show>
            <FormSelect id="ddlDesignation" control={control} name="designationId" label="Designation" required placeholder="Select designation" options={toSelectOptions(o?.designations ?? [])} />
            <Show when={isBishop}>
              <FormTextField id="txtConsecrators" control={control} name="consecrators" label="Consecrators" placeholder="Enter consecrators" maxLength={PRIEST_FIELD_LIMITS.consecrators} />
            </Show>
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="(555) 555-5555" inputFormat="phone" />
            <FormTextField id="txtContactEmail" control={control} name="contactEmail" label="Email" type="email" required placeholder="Enter email" maxLength={PRIEST_FIELD_LIMITS.email} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details" description="Where the pastor lives and receives mail." icon={<Icon as={MapPin} />}>
          <FormGrid cols={4}>
            <FormSpan><FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" required maxLength={PRIEST_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={PRIEST_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toSelectOptions(o?.countries ?? [])} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" options={toStateOptions(states ?? [], countryId)} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter zip code" inputFormat="zip" />
            <FormSpan><FormCheckbox id="chkMailingSameAsAddress" control={control} name="mailingSameAsAddress" label="Mailing Address Same As Above" /></FormSpan>
            <Show when={!mailingSameAsAddress}>
              <FormSpan><FormAddressLines control={control} id="txtaMailingAddress" name1="mailingAddressLine1" name2="mailingAddressLine2" label="Mailing Address" required maxLength={PRIEST_FIELD_LIMITS.address} /></FormSpan>
              <FormTextField id="txtMailingCity" control={control} name="mailingCity" label="Mailing City" required placeholder="Enter mailing city" maxLength={PRIEST_FIELD_LIMITS.city} />
              <FormSelect id="ddlMailingCountry" control={control} name="mailingCountryId" label="Mailing Country" required placeholder="Select mailing country" options={toSelectOptions(o?.countries ?? [])} />
              <FormSelect id="ddlMailingState" control={control} name="mailingStateId" label="Mailing State" required placeholder="Select mailing state" options={toStateOptions(states ?? [], mailingCountryId)} />
              <FormTextField id="txtMailingZipCode" control={control} name="mailingZipCode" label="Mailing Zip Code" required placeholder="Enter mailing zip code" inputFormat="zip" />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionPhotoAndSignature" title="Photo and Signature" description="A PNG or JPEG file of at most 1 MB each; a new pastor's images are uploaded after the first save." icon={<Icon as={Image} />}>
          <Grid cols={2} gap={6}>
              <PriestImageField
                title="Photo"
                idStem="PriestPhoto"
                saved={photo.data}
                hasSaved={existing.data?.priest.hasPhoto ?? false}
                loading={photo.isLoading}
                pending={pendingPhoto}
                onPendingChange={setPendingPhoto}
                canWrite={access.canWrite}
                immediate={isEdit}
                busy={removePhoto.isPending || uploadPhoto.isPending}
                onUpload={(file) => sendImage('photo', file)}
                onRemove={() => dropImage('photo')}
                pageTitle={PAGE_TITLE}
              />
              <PriestImageField
                title="Signature"
                idStem="PriestSignature"
                saved={signature.data}
                hasSaved={existing.data?.priest.hasSignature ?? false}
                loading={signature.isLoading}
                pending={pendingSignature}
                onPendingChange={setPendingSignature}
                canWrite={access.canWrite}
                immediate={isEdit}
                busy={removeSignature.isPending || uploadSignature.isPending}
                onUpload={(file) => sendImage('signature', file)}
                onRemove={() => dropImage('signature')}
                pageTitle={PAGE_TITLE}
              />
          </Grid>
        </FormSection>

        <FormSection id="sectionAccessAndSecurity" title="Access and Security" description={isEdit ? 'Leave the password empty to keep the current one.' : 'Whether and how the pastor signs in.'} icon={<Icon as={KeyRound} />}>
          <FormGrid cols={4}>
            <FormSpan><FormCheckbox id="chkHasPortalAccess" control={control} name="hasPortalAccess" label="Allow Sign-In Access" /></FormSpan>
            <Show when={hasPortalAccess}>
              <FormTextField id="txtLoginEmail" control={control} name="loginEmail" label="User Name" type="email" required placeholder="Enter user name" maxLength={PRIEST_FIELD_LIMITS.email} autoComplete="off" />
              <FormTextField id="txtPassword" control={control} name="password" label={isEdit ? 'New Password' : 'Password'} type="password" required={!isEdit} placeholder={isEdit ? 'Enter new password' : 'Enter password'} maxLength={PRIEST_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
              <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required={!isEdit} placeholder="Re-enter password" maxLength={PRIEST_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </Show>
            <Show when={isEdit}>
              <FormCheckbox fieldAligned id="chkIsLocked" control={control} name="isLocked" label="Locked Out of Account" />
            </Show>
            <FormCheckbox fieldAligned id="chkIsActive" control={control} name="isActive" label="Account Is Active" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionTabs" title="More Details" description="Sacraments, education, formation, history and tags." icon={<Icon as={IdCard} />}>
          <Stack gap={6}>
            <Tabs id="navPriest" items={tabs} value={tab} onChange={setTab} />
            <Show when={tab === 'sacraments'}><PriestSacramentsTab control={control} /></Show>
            <Show when={tab === 'education'}>
              <PriestEducationTab pageTitle={PAGE_TITLE} rows={education} onChange={changeEducation} levels={o?.educationLevels ?? []} programs={o?.educationPrograms ?? []} canWrite={access.canWrite} />
            </Show>
            <Show when={tab === 'formation'}>
              <PriestFormationTab pageTitle={PAGE_TITLE} rows={formation} onChange={changeFormation} stages={o?.formationStages ?? []} canWrite={access.canWrite} />
            </Show>
            <Show when={tab === 'history'}><PriestHistoryTab rows={existing.data?.history ?? []} /></Show>
            <Show when={tab === 'notes'}>
              <FormSection level="secondary" id="sectionTags" title="Tags"><FormTextarea id="txtaNotes" control={control} name="notes" label="Tags" placeholder="Enter tags" rows={6} maxLength={PRIEST_FIELD_LIMITS.notes} showCount /></FormSection>
            </Show>
          </Stack>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSavePriest" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelPriest" variant="outline" onClick={() => { void navigate(PRIEST_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
