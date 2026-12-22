import { useCallback, useMemo, useState } from 'react'
import { Cross, Droplet, HeartPulse, Ring, Save, Trash2, Undo2, Wheat, X } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormFileDropzone, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, QuickAddButton, QuickAddModal } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateMember, useCreateMemberSupportData, useMember, useMemberOptions, useMemberPhoto, useUpdateMember } from '../hooks/useMembers'
import type { MemberFormValues, MemberQuickAddList, MemberSacramentTab } from '../types/Member.types'
import { MEMBER_QUICK_ADDS, MEMBER_SACRAMENT_TABS, emptyMember, memberIdFromState, sacramentTabWithError, toMemberFormValues, toMemberInput, toMemberSupportDataInput, toMemberUpdateInput } from '../utils/memberUtils'
import { MEMBER_FIELD_LIMITS, MEMBER_FILE_LIMITS, memberQuickAddSchema, memberSchema } from '../validators/Member.validator'
import { NotesCard } from './partials/NotesCard'
import { ProgramQuickAddModal } from './partials/ProgramQuickAddModal'

const PAGE_TITLE = 'Member Details'

/** The id of the sacrament tabs (its tab and panel ids derive from it). */
const SACRAMENT_TABS_ID = 'tabsMemberSacraments'

/** The icon of each sacrament tab. */
const SACRAMENT_TAB_ICONS: Readonly<Record<MemberSacramentTab, AppIconComponent>> = { baptism: Droplet, eucharist: Wheat, confirmation: Cross, matrimony: Ring, anointing: HeartPulse }

/** The gender values of the API: 0 male, 1 female. */
const GENDER_OPTIONS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** The Hispanic values: empty means not stated. */
const HISPANIC_OPTIONS = [{ value: '1', label: 'Yes' }, { value: '0', label: 'No' }]

/** The marital status values of the API: 1 Single, 2 Married. */
const MARITAL_OPTIONS = [{ value: '1', label: 'Single' }, { value: '2', label: 'Married' }]

/**
 * Add (`/add-member`) and edit (`/edit-member`, the id in `location.state`) a member of the signed-in user's parish: the profile, the lookups,
 * the photo, the sign-in access and the sacrament summary (one tab per sacrament, 2026-12-11), saved as one multipart form. The Id is typed on an add only when the parish does not
 * generate codes, and never changes afterwards; on an edit of a member with an account an empty password keeps the current one. The Notes card
 * (edit only) saves on its own. Cancel and a saved form return to the list.
 */
export default function MemberFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/members')
  const isEdit = location.pathname === '/edit-member'
  const id = isEdit ? memberIdFromState(location.state) : undefined
  const existing = useMember(id)
  const options = useMemberOptions()
  const savedPhoto = useMemberPhoto(id, existing.data?.member.hasPhoto)
  const savedPhotoUrl = useObjectUrl(savedPhoto.data)
  const create = useCreateMember()
  const update = useUpdateMember()
  const createSupportData = useCreateMemberSupportData()
  /** The + of Study Level, Program and Occupation: the Data Acquisition lists, so the person needs its write right as well as the member form's. */
  const canAddToLists = useFeatureAccess('/data-acquisition').canWrite && access.canWrite
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [sacramentTab, setSacramentTab] = useState<MemberSacramentTab>('baptism')
  /** The list whose quick add dialog is open. */
  const [quickAdd, setQuickAdd] = useState<MemberQuickAddList>()
  //#endregion

  //#region Form
  const setting = options.data?.setting
  const codeShown = !isEdit && setting !== undefined && !setting.isAutoCode
  const hasAccount = isEdit && existing.data !== undefined && existing.data.member.loginEmail !== null
  const schema = useMemo(() => memberSchema(codeShown, !hasAccount), [codeShown, hasAccount])
  const stored = useMemo(() => (isEdit && existing.data ? toMemberFormValues(existing.data) : undefined), [isEdit, existing.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<MemberFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyMember(),
    values: stored,
  })
  const [firstName, lastName, familyId, studyLevelId, programId, hasPortalAccess, photo, removePhoto] = useWatch({ control, name: ['firstName', 'lastName', 'familyId', 'studyLevelId', 'programId', 'hasPortalAccess', 'photo', 'removePhoto'] })

  const families = options.data?.families
  const familyOptions = useMemo(
    () => (families ?? []).filter((family) => family.isActive || idToText(family.id) === familyId).map((family) => ({ value: idToText(family.id), label: `${family.code} - ${family.name}` })),
    [families, familyId],
  )
  const allPrograms = options.data?.programs
  const levelPrograms = useMemo(
    () => (allPrograms ?? []).filter((program) => studyLevelId === '' || idToText(program.studyLevelId) === studyLevelId),
    [allPrograms, studyLevelId],
  )
  const newPhotoUrl = useObjectUrl(photo[0])
  const shownPhotoUrl = newPhotoUrl ?? (removePhoto ? undefined : savedPhotoUrl)
  const hasSavedPhoto = existing.data?.member.hasPhoto === true
  //#endregion

  //#region Functions
  const sacramentTabs: TabItem<MemberSacramentTab>[] = MEMBER_SACRAMENT_TABS.map(({ key, id: tabId, label }) => ({ key, id: tabId, label, icon: <Icon as={SACRAMENT_TAB_ICONS[key]} /> }))
  const today = todayIsoDate()
  const goToList = () => { void navigate('/members') }
  const clearProgram = useCallback(() => { setValue('programId', '', { shouldDirty: true }) }, [setValue])

  /** The + of a list, for a person who may add to it (Add Program asks for its study level itself). */
  const quickAddButton = (list: MemberQuickAddList) => (canAddToLists
    ? <QuickAddButton id={MEMBER_QUICK_ADDS[list].buttonId} label={MEMBER_QUICK_ADDS[list].title} disabled={isSubmitting} onClick={() => { setQuickAdd(list) }} />
    : undefined)
  //#endregion

  //#region Effects
  // A chosen program is cleared when the chosen study level does not hold it (the study level changed); nothing is judged before the lists are loaded.
  const programIsStale = allPrograms !== undefined && !levelPrograms.some((program) => idToText(program.id) === programId)
  useClearStaleValue(programIsStale, programId !== '', clearProgram)
  //#endregion

  //#region Handlers
  const handleValid = async (values: MemberFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toMemberInput(values)) : await update.mutateAsync(toMemberUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MemberFormValues>) => {
    const errorTab = sacramentTabWithError(Object.keys(errors))
    if (errorTab) setSacramentTab(errorTab)
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  /** The new row is in the refetched options: select it and close the dialog. */
  const handleQuickAddSaved = (newId: number) => {
    if (quickAdd !== undefined) setValue(quickAdd, idToText(newId), { shouldDirty: true, shouldValidate: true })
    setQuickAdd(undefined)
  }

  // The program is in the refreshed lists already: choose its study level (which lists it) and then the program.
  const handleProgramSaved = (newProgramId: number, newStudyLevelId: string) => {
    setValue('studyLevelId', newStudyLevelId, { shouldDirty: true, shouldValidate: true })
    setValue('programId', idToText(newProgramId), { shouldDirty: true, shouldValidate: true })
    setQuickAdd(undefined)
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/members" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formMember" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid cols={4} compact>
            <FormSelect control={control} id="ddlFamily" name="familyId" label="Family" required clearable={false} placeholder="Select family" options={familyOptions} />
            <Show when={codeShown || isEdit}>
              <FormTextField control={control} id="txtMemberCode" name="code" label="Code" required={codeShown} disabled={isEdit} placeholder="Enter code" maxLength={MEMBER_FIELD_LIMITS.code} hint={isEdit ? 'The code cannot be changed.' : undefined} />
            </Show>
            <FormSelect control={control} id="ddlPrefix" name="prefixId" label="Prefix" placeholder="Select prefix" options={options.data.prefixes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={MEMBER_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={MEMBER_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={MEMBER_FIELD_LIMITS.name} />
            <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" required placeholder="Select date of birth" max={today} />
            <FormSelect control={control} id="ddlGender" name="gender" label="Gender" required clearable={false} placeholder="Select gender" options={GENDER_OPTIONS} />
            <FormSelect control={control} id="ddlHispanic" name="isHispanic" label="Hispanic" placeholder="Select hispanic" options={HISPANIC_OPTIONS} />
            <FormSelect control={control} id="ddlEthnicity" name="ethnicityId" label="Ethnicity" required clearable={false} placeholder="Select ethnicity" options={options.data.ethnicities.map((item) => ({ value: idToText(item.id), label: item.name }))} />
            <FormSelect control={control} id="ddlRelationship" name="relationshipTypeId" label="Relationship" required clearable={false} placeholder="Select relationship" options={options.data.relationshipTypes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
            <FormGrid cols={4} compact>
              <FormTextField control={control} id="txtMemberEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={MEMBER_FIELD_LIMITS.email} autoComplete="off" />
              <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required inputFormat="phone" placeholder="Enter mobile number" />
              <FormSelect control={control} id="ddlBloodGroup" name="bloodGroupId" label="Blood Group" placeholder="Select blood group" options={options.data.bloodGroups.map((item) => ({ value: idToText(item.id), label: item.code }))} />
              <FormSelect control={control} id="ddlMaritalStatus" name="maritalStatus" label="Marital Status" placeholder="Select marital status" options={MARITAL_OPTIONS} />
              <Show when={isEdit}>
                <FormSwitch fieldAligned control={control} id="chkMemberActive" name="isActive" label="Active" description="An inactive member loses sign-in access." />
              </Show>
            </FormGrid>
        </FormSection>

        <FormSection id="sectionEducationAndWork" title="Education And Work">
          <FormGrid cols={4} compact>
            <FormSelect control={control} id="ddlStudyLevel" name="studyLevelId" label="Study Level" placeholder="Select study level" options={options.data.studyLevels.map((item) => ({ value: idToText(item.id), label: item.name }))} actionButton={quickAddButton('studyLevelId')} />
            <FormSelect control={control} id="ddlProgram" name="programId" label="Program" placeholder="Select program" options={levelPrograms.map((item) => ({ value: idToText(item.id), label: item.name }))} actionButton={quickAddButton('programId')} />
            <FormSelect control={control} id="ddlOccupation" name="occupationId" label="Occupation" placeholder="Select occupation" options={options.data.occupations.map((item) => ({ value: idToText(item.id), label: item.name }))} actionButton={quickAddButton('occupationId')} />
            <FormTextField control={control} id="txtAnnualIncome" name="annualIncome" label="Annual Income" type="number" placeholder="Enter annual income" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionPhoto" title="Photo">
          <Stack gap={2}>
            <FormFileDropzone control={control} id="filePhoto" name="photo" label="Upload Photo" extensions={MEMBER_FILE_LIMITS.extensions} maxSizeMb={MEMBER_FILE_LIMITS.maxSizeMb} preview={<Avatar name={`${firstName} ${lastName}`.trim()} src={shownPhotoUrl} size="lg" />} />
            <Show when={hasSavedPhoto && photo.length === 0}>
              <Button startIcon={<Icon as={removePhoto ? Undo2 : Trash2} />} id="btnRemovePhoto" variant="outline" onClick={() => { setValue('removePhoto', !removePhoto, { shouldDirty: true }) }}>{removePhoto ? 'Keep Photo' : 'Remove Photo'}</Button>
            </Show>
          </Stack>
        </FormSection>

        <FormSection id="sectionPortalAccess" title="Portal Access">
          <FormGrid cols={4} compact>
            <FormSpan>
              <FormCheckbox control={control} id="chkHasPortalAccess" name="hasPortalAccess" label="Portal Sign-In Access" hint="A sign-in account is created or kept with the email and password below. Only a member aged 18 or above can sign in." />
            </FormSpan>
            <Show when={hasPortalAccess}>
                <FormTextField control={control} id="txtLoginEmail" name="loginEmail" label="Sign-In Email" type="email" required placeholder="Enter sign-in email" maxLength={MEMBER_FIELD_LIMITS.email} autoComplete="off" />
                <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" required={!hasAccount} placeholder="Enter password" maxLength={MEMBER_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={hasAccount ? 'Leave empty to keep the current password.' : undefined} />
                <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" required={!hasAccount} placeholder="Enter confirm password" maxLength={MEMBER_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionSacraments" title="Sacraments">
          <Tabs id={SACRAMENT_TABS_ID} items={sacramentTabs} value={sacramentTab} onChange={setSacramentTab} />
          <TabPanel tabsId={SACRAMENT_TABS_ID} tabKey={sacramentTab} tabId={sacramentTabs.find((item) => item.key === sacramentTab)?.id}>
            {sacramentTab === 'baptism' ? (
              <FormGrid cols={4} compact>
                <FormTextField control={control} id="dtpBaptismDate" name="baptismDate" label="Baptism Date" type="date" placeholder="Select baptism date" max={today} />
                <FormTextField control={control} id="txtBaptismGodfather" name="baptismGodfather" label="Godfather" placeholder="Enter godfather" maxLength={MEMBER_FIELD_LIMITS.sacramentName} />
                <FormTextField control={control} id="txtBaptismGodmother" name="baptismGodmother" label="Godmother" placeholder="Enter godmother" maxLength={MEMBER_FIELD_LIMITS.sacramentName} />
                <FormTextField control={control} id="txtBaptismParish" name="baptismParish" label="Parish" placeholder="Enter parish" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtBaptismPastor" name="baptismPastor" label="Pastor" placeholder="Enter pastor" maxLength={MEMBER_FIELD_LIMITS.sacramentName} />
                <FormTextField control={control} id="txtBaptismPlace" name="baptismPlace" label="Place" placeholder="Enter place" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
              </FormGrid>
            ) : null}
            {sacramentTab === 'eucharist' ? (
              <FormGrid cols={4} compact>
                <FormTextField control={control} id="dtpEucharistDate" name="eucharistDate" label="Eucharist Date" type="date" placeholder="Select eucharist date" max={today} />
                <FormTextField control={control} id="txtEucharistParish" name="eucharistParish" label="Parish" placeholder="Enter parish" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtEucharistPastor" name="eucharistPastor" label="Pastor" placeholder="Enter pastor" maxLength={MEMBER_FIELD_LIMITS.sacramentName} />
                <FormTextField control={control} id="txtEucharistPlace" name="eucharistPlace" label="Place" placeholder="Enter place" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
              </FormGrid>
            ) : null}
            {sacramentTab === 'confirmation' ? (
              <FormGrid cols={4} compact>
                <FormTextField control={control} id="dtpConfirmationDate" name="confirmationDate" label="Confirmation Date" type="date" placeholder="Select confirmation date" max={today} />
                <FormTextField control={control} id="txtConfirmationParish" name="confirmationParish" label="Parish" placeholder="Enter parish" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtConfirmationPastor" name="confirmationPastor" label="Pastor" placeholder="Enter pastor" maxLength={MEMBER_FIELD_LIMITS.sacramentName} />
                <FormTextField control={control} id="txtConfirmationPlace" name="confirmationPlace" label="Place" placeholder="Enter place" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtConfirmationSponsor" name="confirmationSponsor" label="Sponsor" placeholder="Enter sponsor" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
              </FormGrid>
            ) : null}
            {sacramentTab === 'matrimony' ? (
              <FormGrid cols={4} compact>
                <FormTextField control={control} id="dtpMatrimonyDate" name="matrimonyDate" label="Matrimony Date" type="date" placeholder="Select matrimony date" max={today} />
                <FormTextField control={control} id="txtMatrimonyHusband" name="matrimonyHusband" label="Husband" placeholder="Enter husband" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtMatrimonyWife" name="matrimonyWife" label="Wife" placeholder="Enter wife" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtMatrimonyParish" name="matrimonyParish" label="Parish" placeholder="Enter parish" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtMatrimonyPastor" name="matrimonyPastor" label="Pastor" placeholder="Enter pastor" maxLength={MEMBER_FIELD_LIMITS.sacramentName} />
                <FormTextField control={control} id="txtMatrimonyPlace" name="matrimonyPlace" label="Place" placeholder="Enter place" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtMatrimonyWitness1" name="matrimonyWitness1" label="Witness 1" placeholder="Enter witness 1" maxLength={MEMBER_FIELD_LIMITS.witness} />
                <FormTextField control={control} id="txtMatrimonyWitness2" name="matrimonyWitness2" label="Witness 2" placeholder="Enter witness 2" maxLength={MEMBER_FIELD_LIMITS.witness} />
              </FormGrid>
            ) : null}
            {sacramentTab === 'anointing' ? (
              <FormGrid cols={4} compact>
                <FormTextField control={control} id="dtpAnointingDate" name="anointingDate" label="Anointing Date" type="date" placeholder="Select anointing date" max={today} />
                <FormTextField control={control} id="txtAnointingPlace" name="anointingPlace" label="Place" placeholder="Enter place" maxLength={MEMBER_FIELD_LIMITS.anointingPlace} />
                <FormTextField control={control} id="txtAnointingParish" name="anointingParish" label="Parish" placeholder="Enter parish" maxLength={MEMBER_FIELD_LIMITS.anointingPlace} />
                <FormTextField control={control} id="txtAnointingPastor" name="anointingPastor" label="Pastor" placeholder="Enter pastor" maxLength={MEMBER_FIELD_LIMITS.sacramentName} />
                <FormTextField control={control} id="txtBurialPlace" name="burialPlace" label="Burial Place" placeholder="Enter burial place" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
                <FormTextField control={control} id="txtBurialRites" name="burialRites" label="Burial Rites" placeholder="Enter burial rites" maxLength={MEMBER_FIELD_LIMITS.sacramentPlace} />
              </FormGrid>
            ) : null}
          </TabPanel>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMember" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelMember" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      {quickAdd !== undefined && quickAdd !== 'programId' && (
        <QuickAddModal open id={MEMBER_QUICK_ADDS[quickAdd].dialogId} title={MEMBER_QUICK_ADDS[quickAdd].title} pageTitle={PAGE_TITLE} label={MEMBER_QUICK_ADDS[quickAdd].label}
          placeholder={MEMBER_QUICK_ADDS[quickAdd].placeholder} maxLength={MEMBER_FIELD_LIMITS.supportDataName} resolver={zodResolver(memberQuickAddSchema(quickAdd))}
          onSave={(name) => createSupportData.mutateAsync(toMemberSupportDataInput(quickAdd, name))} onSaved={handleQuickAddSaved} onClose={() => { setQuickAdd(undefined) }} />
      )}
      {quickAdd === 'programId' && (
        <ProgramQuickAddModal studyLevels={options.data?.studyLevels ?? []} studyLevelId={studyLevelId} pageTitle={PAGE_TITLE} onSaved={handleProgramSaved} onClose={() => { setQuickAdd(undefined) }} />
      )}
      <Show when={isEdit && id !== undefined}>
        <FormSection id="sectionNotes" title="Notes">
          <NotesCard memberId={id ?? 0} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>
      </Show>
    </Stack>
  )
  //#endregion
}
