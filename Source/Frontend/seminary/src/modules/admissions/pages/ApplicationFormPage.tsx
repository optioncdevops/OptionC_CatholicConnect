import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { BookOpen, Church, Flag, GraduationCap, House, Plus, Save, ShieldCheck, Trash2, UserRound, Users, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { FilterAction, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, IconButton, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAdmissionLookups, useApplication, useCreateApplication, useFindDuplicates, useUpdateApplication } from '../hooks/useAdmissions'
import type { ApplicationFormValues, ApplicationInput, DuplicateMatch } from '../types/Admissions.types'
import {
  ADMISSIONS_PATHS, EMPTY_APPLICATION_VALUES, OTHER_STAGE_OPTIONS, PATH_OPTIONS, US_CITIZEN_OPTIONS, countryOptions, ownerSponsorValue, sponsorContactOf, sponsorOptions, startYearOptions,
  statesOfCountry, toApplicationFormValues, toApplicationInput,
} from '../utils/admissionsUtils'
import { ADMISSIONS_FIELD_LIMITS, APPLICATION_STATUS, PATH_MINOR, US_CITIZEN_NO, applicationSchema, isUnder18 } from '../validators/Admissions.validator'
import { DuplicateModal } from './partials/DuplicateModal'

const ADD_TITLE = 'Add Application'
const EDIT_TITLE = 'Edit Application'

/**
 * Add Application (a paper application) and Edit Application (the same form for an open application, its id in `location.state`): the man, his parish and
 * family, citizenship and ethnicity, his sponsor, the path and start year, his schools and any prior formation. An applicant under 18 needs a parent or
 * guardian (Safe Environment). Before a new application is saved, a person with the same name and date of birth or e-mail is shown as a possible existing
 * record; an edit keeps the checklist, status and number.
 */
export default function ApplicationFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const editId = (useLocation().state as { id?: number } | null)?.id
  const { data: lookups } = useAdmissionLookups()
  const { data: detail, isLoading: loadingDetail, error: detailError } = useApplication(editId)
  const findDuplicates = useFindDuplicates()
  const create = useCreateApplication()
  const update = useUpdateApplication()
  //#endregion

  //#region States
  const [saveError, setSaveError] = useState<string>()
  const [pending, setPending] = useState<{ input: ApplicationInput; matches: DuplicateMatch[] } | null>(null)
  const sponsorDefaulted = useRef(false)
  const editLoaded = useRef(false)
  const lastSponsorContact = useRef('')
  //#endregion

  //#region Form
  const pageTitle = editId ? EDIT_TITLE : ADD_TITLE
  const today = todayIsoDate()
  const schema = useMemo(() => applicationSchema(today), [today])
  const { control, handleSubmit, setValue, getValues, reset, resetField, formState: { isDirty } } = useForm<ApplicationFormValues>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: EMPTY_APPLICATION_VALUES })
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })
  const countries = useMemo(() => countryOptions(lookups), [lookups])
  const states = useMemo(() => statesOfCountry(lookups, countryId), [lookups, countryId])
  const stateIsStale = lookups !== undefined && !states.some((option) => option.value === stateId)
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const education = useFieldArray({ control, name: 'education' })
  const dateOfBirth = useWatch({ control, name: 'dateOfBirth' })
  const path = useWatch({ control, name: 'path' })
  const priorFormation = useWatch({ control, name: 'priorFormation' })
  const startingStageOther = useWatch({ control, name: 'startingStageOther' })
  const usCitizen = useWatch({ control, name: 'usCitizen' })
  const minor = isUnder18(dateOfBirth, today)
  const sponsors = useMemo(() => sponsorOptions(lookups), [lookups])
  const ownerSponsor = useMemo(() => ownerSponsorValue(lookups), [lookups])
  const sponsorId = useWatch({ control, name: 'sponsorId' })
  const startYears = useMemo(() => startYearOptions(lookups?.currentAcademicYear), [lookups])
  const canAskOtherStage = priorFormation.trim() !== '' && path !== String(PATH_MINOR)
  const application = detail?.application
  const closed = application?.status === APPLICATION_STATUS.accepted || application?.status === APPLICATION_STATUS.returned
  const saving = findDuplicates.isPending || create.isPending || update.isPending
  //#endregion

  //#region Effects
  // A state belongs to one country: when the country changes, a state of another country is cleared.
  useClearStaleValue(stateIsStale, stateId !== '', clearState)

  // Edit: the form starts from the saved application once, and is not dirty.
  useEffect(() => {
    if (!editId || editLoaded.current || !application) return
    editLoaded.current = true
    const values = toApplicationFormValues(application)
    lastSponsorContact.current = values.sponsorContact
    reset(values)
  }, [editId, application, reset])

  // Add: the sponsor starts as the diocese or congregation that owns this seminary, with its contact; both stay editable and the form is not dirty.
  useEffect(() => {
    if (editId || sponsorDefaulted.current || ownerSponsor === undefined) return
    sponsorDefaulted.current = true
    resetField('sponsorId', { defaultValue: ownerSponsor })
    if (getValues('sponsorContact') === '') resetField('sponsorContact', { defaultValue: sponsorContactOf(lookups, ownerSponsor) })
  }, [editId, ownerSponsor, lookups, getValues, resetField])

  // The contact follows the sponsor: choosing another one fills in its contact, unless a contact of one's own was typed.
  useEffect(() => {
    const next = sponsorContactOf(lookups, sponsorId)
    const current = getValues('sponsorContact')
    if ((current === '' || current === lastSponsorContact.current) && current !== next) setValue('sponsorContact', next, { shouldDirty: true })
    lastSponsorContact.current = next
  }, [sponsorId, lookups, getValues, setValue])
  //#endregion

  //#region Handlers
  const save = (input: ApplicationInput) => {
    create.mutate(input, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setPending(null)
        void navigate(ADMISSIONS_PATHS.review, { state: { id: result.data }, replace: true })
      },
      onError: (e) => { setPending(null); setSaveError(errorMessage(e)) },
    })
  }

  const submit = handleSubmit((values) => {
    setSaveError(undefined)
    const input = toApplicationInput(values, minor)
    if (editId) {
      update.mutate({ ...input, id: editId }, {
        onSuccess: (result) => {
          notify.result(pageTitle, result)
          void navigate(ADMISSIONS_PATHS.review, { state: { id: editId }, replace: true })
        },
        onError: (e) => { setSaveError(errorMessage(e)) },
      })
      return
    }
    findDuplicates.mutate({ firstName: input.firstName, lastName: input.lastName, dateOfBirth: input.dateOfBirth, email: input.email }, {
      onSuccess: (result) => { if (result.data.length > 0) setPending({ input, matches: result.data }); else save(input) },
      onError: (e) => { setSaveError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) })

  const cancel = () => {
    if (editId) void navigate(ADMISSIONS_PATHS.review, { state: { id: editId } })
    else void navigate(ADMISSIONS_PATHS.list)
  }
  //#endregion

  //#region Render
  if (editId && loadingDetail) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={pageTitle} breadcrumbs={[{ label: 'Admissions', to: ADMISSIONS_PATHS.list }, { label: pageTitle }]} />
      <Show when={detailError}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(detailError)}</Alert>
      </Show>
      <Show when={closed}>
        <Alert tone="warning" title={pageTitle}>This application is closed (accepted or returned) and can no longer be edited.</Alert>
      </Show>
      <FormRequiredNote id="txtRequiredNote" />
      <Form id="formApplication" onSubmit={(e) => { void submit(e) }} error={saveError} errorTitle={pageTitle} dirty={isDirty} submitting={saving}>
        <FormSection id="sectionPersonal" title="Personal" icon={<Icon as={UserRound} />}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" placeholder="Enter first name" maxLength={ADMISSIONS_FIELD_LIMITS.name} autoFocus required />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" placeholder="Enter last name" maxLength={ADMISSIONS_FIELD_LIMITS.name} required />
            <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" placeholder="Select date of birth" max={today} required />
            <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={ADMISSIONS_FIELD_LIMITS.email} required />
            <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" />
            <FormTextField control={control} id="txtAddress" name="address" label="Address" placeholder="Enter address" maxLength={ADMISSIONS_FIELD_LIMITS.address} required />
            <FormTextField control={control} id="txtCity" name="city" label="City" placeholder="Enter city" maxLength={ADMISSIONS_FIELD_LIMITS.city} required />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" placeholder="Select country" options={countries} clearable={false} required />
            <FormSelect control={control} id="ddlState" name="stateId" label="State" placeholder="Select state" options={states} disabled={countryId === ''} required />
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" inputFormat="zip" placeholder="Enter zip code" maxLength={ADMISSIONS_FIELD_LIMITS.zip} required />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionCitizenship" title="Citizenship And Ethnicity" icon={<Icon as={Flag} />}>
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlUsCitizen" name="usCitizen" label="Are You A United States Citizen?" placeholder="Select an answer" options={US_CITIZEN_OPTIONS} searchable={false} />
            <Show when={usCitizen === US_CITIZEN_NO}>
              <FormSelect control={control} id="ddlOriginCountry" name="originCountryId" label="Country Of Origin" placeholder="Select country of origin" options={countries} required />
            </Show>
            <FormTextField control={control} id="txtEthnicity" name="ethnicity" label="Ethnicity" placeholder="Enter ethnicity" maxLength={ADMISSIONS_FIELD_LIMITS.ethnicity} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionParish" title="Parish Details" icon={<Icon as={Church} />} description="The applicant's home parish.">
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtParish" name="parish" label="Parish Name" placeholder="Enter parish name" maxLength={ADMISSIONS_FIELD_LIMITS.parish} />
            <FormTextField control={control} id="txtParishCity" name="parishCity" label="Parish City" placeholder="Enter parish city" maxLength={ADMISSIONS_FIELD_LIMITS.city} />
            <FormTextField control={control} id="txtParishPastor" name="parishPastor" label="Pastor" placeholder="Enter pastor" maxLength={ADMISSIONS_FIELD_LIMITS.contact} />
            <FormTextField control={control} id="txtParishPhone" name="parishPhone" label="Parish Phone" type="tel" inputFormat="phone" placeholder="Enter parish phone" />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionFamily" title="Family Details" icon={<Icon as={House} />}>
          <FormGrid cols={4}>
            <FormTextField control={control} id="txtFatherName" name="fatherName" label="Father Name" placeholder="Enter father name" maxLength={ADMISSIONS_FIELD_LIMITS.contact} />
            <FormTextField control={control} id="txtFatherOccupation" name="fatherOccupation" label="Father Occupation" placeholder="Enter father occupation" maxLength={ADMISSIONS_FIELD_LIMITS.occupation} />
            <FormTextField control={control} id="txtFatherPhone" name="fatherPhone" label="Father Phone" type="tel" inputFormat="phone" placeholder="Enter father phone" />
            <FormTextField control={control} id="txtFatherEmail" name="fatherEmail" label="Father Email" type="email" placeholder="Enter father email" maxLength={ADMISSIONS_FIELD_LIMITS.email} />
            <FormTextField control={control} id="txtMotherName" name="motherName" label="Mother Name" placeholder="Enter mother name" maxLength={ADMISSIONS_FIELD_LIMITS.contact} />
            <FormTextField control={control} id="txtMotherOccupation" name="motherOccupation" label="Mother Occupation" placeholder="Enter mother occupation" maxLength={ADMISSIONS_FIELD_LIMITS.occupation} />
            <FormTextField control={control} id="txtMotherPhone" name="motherPhone" label="Mother Phone" type="tel" inputFormat="phone" placeholder="Enter mother phone" />
            <FormTextField control={control} id="txtMotherEmail" name="motherEmail" label="Mother Email" type="email" placeholder="Enter mother email" maxLength={ADMISSIONS_FIELD_LIMITS.email} />
          </FormGrid>
        </FormSection>
        <Show when={minor}>
          <FormSection id="sectionGuardian" title="Parent Or Guardian" icon={<Icon as={ShieldCheck} />} description="The applicant is under 18.">
            <FormGrid cols={3}>
              <FormSpan>
                <Alert tone="warning" title="Safe Environment">A minor's file needs a parent or guardian. They are informed of the application, and every contact with the applicant follows the Safe Environment policy.</Alert>
              </FormSpan>
              <FormTextField control={control} id="txtGuardianName" name="guardianName" label="Parent Or Guardian Name" placeholder="Enter parent or guardian name" maxLength={ADMISSIONS_FIELD_LIMITS.contact} required />
              <FormTextField control={control} id="txtGuardianEmail" name="guardianEmail" label="Parent Or Guardian Email" type="email" placeholder="Enter parent or guardian email" maxLength={ADMISSIONS_FIELD_LIMITS.email} required />
              <FormTextField control={control} id="txtGuardianPhone" name="guardianPhone" label="Parent Or Guardian Phone" type="tel" inputFormat="phone" placeholder="Enter parent or guardian phone" required />
            </FormGrid>
          </FormSection>
        </Show>
        <FormSection id="sectionSponsor" title="Sponsor" icon={<Icon as={Church} />} description="The diocese or congregation that sends him; one sponsor per seminarian.">
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlSponsor" name="sponsorId" label="Sponsor" placeholder="Select sponsor" options={sponsors} required />
            <FormTextField control={control} id="txtSponsorContact" name="sponsorContact" label="Sponsor Contact" placeholder="Enter sponsor contact" maxLength={ADMISSIONS_FIELD_LIMITS.contact} hint="Filled in from the sponsor; enter the Vocation Director if known." />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionPath" title="Path And Start Year" icon={<Icon as={BookOpen} />}>
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlPath" name="path" label="Path" placeholder="Select path" options={PATH_OPTIONS} searchable={false} required />
            <FormSelect control={control} id="ddlStartYear" name="startYear" label="Start Year" placeholder="Select start year" options={startYears} searchable={false} required />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEducation" title="Education History" icon={<Icon as={GraduationCap} />}>
          <Stack gap={3}>
            {education.fields.map((field, index) => (
              <Row key={field.id} gap={3} align="end" wrap>
                <FormTextField control={control} id={`txtSchool${String(index)}`} name={`education.${index}.school`} label="School / Institution" placeholder="Enter school" maxLength={ADMISSIONS_FIELD_LIMITS.school} required />
                <FormTextField control={control} id={`txtProgram${String(index)}`} name={`education.${index}.program`} label="Program Or Degree" placeholder="Enter program or degree" maxLength={ADMISSIONS_FIELD_LIMITS.program} required />
                <FormTextField control={control} id={`txtYears${String(index)}`} name={`education.${index}.years`} label="Years Attended " placeholder="Enter years" maxLength={ADMISSIONS_FIELD_LIMITS.years} required />
                <FilterAction flush>
                  <Show when={index === education.fields.length - 1}>
                    <IconButton id="ibtnAddSchool" label="Add School" tone="primary" size="lg" outlined icon={<Icon as={Plus} />} disabled={education.fields.length >= ADMISSIONS_FIELD_LIMITS.educationRows} onClick={() => { education.append({ school: '', program: '', years: '' }) }} />
                  </Show>
                  <IconButton id={`ibtnRemoveSchool${String(index)}`} label="Remove School" tone="danger" size="lg" outlined icon={<Icon as={Trash2} />} disabled={education.fields.length === 1} onClick={() => { education.remove(index) }} />
                </FilterAction>
              </Row>
            ))}
          </Stack>
        </FormSection>
        <FormSection id="sectionPriorFormation" title="Prior Formation" icon={<Icon as={Users} />} description="Seminary, novitiate or other formation before this application.">
          <FormGrid cols={2}>
            <FormSpan>
              <FormTextarea control={control} id="txtaPriorFormation" name="priorFormation" label="Prior Formation" placeholder="Enter prior formation" rows={3} maxLength={ADMISSIONS_FIELD_LIMITS.priorFormation} />
            </FormSpan>
            <Show when={canAskOtherStage}>
              <FormSpan>
                <FormCheckbox control={control} id="chkStartingStageOther" name="startingStageOther" label="Starting Stage Other Than Propaedeutic" hint="Allowed only with a written reason." />
              </FormSpan>
            </Show>
            <Show when={canAskOtherStage && startingStageOther}>
              <FormSelect control={control} id="ddlStartingStage" name="startingStage" label="Starting Stage" placeholder="Select starting stage" options={OTHER_STAGE_OPTIONS} searchable={false} required />
              <FormSpan>
                <FormTextarea control={control} id="txtaStartingStageReason" name="startingStageReason" label="Reason" placeholder="Enter reason" rows={2} maxLength={ADMISSIONS_FIELD_LIMITS.reason} required />
              </FormSpan>
            </Show>
          </FormGrid>
        </FormSection>
        <FormActions>
          <Button id="btnSaveApplication" type="submit" startIcon={<Icon as={Save} />} loading={saving} disabled={closed}>Save</Button>
          <Button id="btnCancelApplication" variant="outline" startIcon={<Icon as={X} />} onClick={cancel}>Cancel</Button>
        </FormActions>
      </Form>
      <DuplicateModal matches={pending?.matches ?? []} saving={create.isPending} onCreate={() => { if (pending) save(pending.input) }} onCancel={() => { setPending(null) }} />
    </Stack>
  )
  //#endregion
}
