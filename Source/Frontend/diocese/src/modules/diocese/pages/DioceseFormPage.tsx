import { useCallback, useMemo, useState } from 'react'
import { BookOpen, Church, Landmark, MapPin, Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea, FormAddressLines, FormRichTextEditor } from '@app/components/formControls'
import { IdentityCard, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, TabPanel, Tabs } from '@app/components/ui'
import { EditStatus } from './partials/EditStatus'
import { ProfileCompleteness } from './partials/ProfileCompleteness'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useDioceseOptions, useDioceseProfile, useUpdateDiocese } from '../hooks/useDiocese'
import type { DioceseFormValues } from '../types/Diocese.types'
import { DIOCESE_PATHS, toDioceseFacts, toFormValues, toInput, toSectionProgress, toSelectOptions } from '../utils/dioceseUtils'
import { DIOCESE_FIELD_LIMITS, dioceseSchema } from '../validators/Diocese.validator'

const PAGE_TITLE = 'Diocese Details'
const PAGE_DESCRIPTION = 'Keep the identity, contact details and history of your diocese up to date.'
const PAGE_CRUMBS = [{ label: 'Organization' }, { label: PAGE_TITLE }]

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
  const [justSaved, setJustSaved] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<DioceseFormValues>({
    resolver: zodResolver(dioceseSchema),
    values: profile.data ? toFormValues(profile.data) : undefined,
  })
  // The form has no default values (it is filled from the API record), so on the first render both values are still undefined.
  // What the form holds now, for the identity card at the top: undefined on the first render, before the record is loaded into the form.
  const [shownName, shownMotto, shownCity, shownBishopId, shownEstablishedOn] = useWatch({ control, name: ['name', 'motto', 'city', 'bishopId', 'establishedOn'] }) as (string | undefined)[]
  const allValues = useWatch({ control }) as Partial<DioceseFormValues>
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] }) as [string | undefined, string | undefined]
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const sectionProgress = toSectionProgress(allValues)
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((state) => idToText(state.countryId) === countryId), [allStates, countryId])
  const shownStateName = allStates?.find((state) => idToText(state.id) === stateId)?.name
  const shownBishopName = options.data?.bishops.find((bishop) => idToText(bishop.id) === shownBishopId)?.name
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
    setJustSaved(false)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values)))
      setJustSaved(true)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DioceseFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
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
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={PAGE_DESCRIPTION} breadcrumbs={PAGE_CRUMBS} />
        <IdentityCard id="cardDioceseIdentity" icon={<Icon as={Church} size="lg" />} title={shownName || 'Diocese'} subtitle={shownMotto} facts={toDioceseFacts(shownBishopName, shownEstablishedOn, shownCity, shownStateName)} aside={<ProfileCompleteness values={allValues} />} />
      <Form id="formDiocese" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information" description="Name, motto and leadership of the diocese." icon={<Icon as={Landmark} />} progress={sectionProgress.basic}>
          <FormGrid>
            <FormTextField id="txtCode" control={control} name="code" label="Id" placeholder="Assigned By The System" disabled />
            <FormTextField id="txtName" control={control} name="name" label="Diocese Name" required autoFocus placeholder="Enter diocese name" maxLength={DIOCESE_FIELD_LIMITS.name} />
            <FormTextField id="txtMotto" control={control} name="motto" label="Motto" placeholder="Enter motto" maxLength={DIOCESE_FIELD_LIMITS.motto} />
            <FormSelect id="ddlBishop" control={control} name="bishopId" label="Bishop" placeholder="Select bishop" options={toSelectOptions(bishops)} />
            <FormSelect id="ddlBishopSecretary" control={control} name="bishopSecretaryId" label="Bishop's Secretary" placeholder="Select priest" options={toSelectOptions(priests)} />
            <FormSelect id="ddlVicarGeneral" control={control} name="vicarGeneralId" label="Vicar General" placeholder="Select priest" options={toSelectOptions(priests)} />
            <FormSelect id="ddlAdministrator" control={control} name="administratorId" label="Administrator" placeholder="Select administrator" options={toSelectOptions(bishops)} />
            <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" required placeholder="Select start date" hint="Format: MM/DD/YYYY" max={today} />
            <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" hint="Format: MM/DD/YYYY" max={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAddressDetails" title="Address Details" description="Where the chancery is and how to reach it." icon={<Icon as={MapPin} />} progress={sectionProgress.address}>
          <FormGrid cols={4}>
            <FormSpan><FormAddressLines control={control} id="txtaAddress" name1="addressLine1" name2="addressLine2" label="Address" required maxLength={DIOCESE_FIELD_LIMITS.address} /></FormSpan>
            <FormTextField id="txtCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={DIOCESE_FIELD_LIMITS.city} />
            <FormSelect id="ddlCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toSelectOptions(countries)} />
            <FormSelect id="ddlState" control={control} name="stateId" label="State" required placeholder="Select state" options={toSelectOptions(countryStates)} />
            <FormTextField id="txtZipCode" control={control} name="zipCode" label="Zip Code" required placeholder="Enter zip code" inputFormat="zip" />
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={DIOCESE_FIELD_LIMITS.email} />
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" inputFormat="phone" />
            <FormTextField id="txtPhone" control={control} name="phone" label="Phone (Landline)" type="tel" placeholder="Enter phone" inputFormat="phone" />
            <FormTextField id="txtFax" control={control} name="fax" label="Fax" inputMode="numeric" placeholder="Enter fax" inputFormat="digits" maxLength={DIOCESE_FIELD_LIMITS.fax} />
            <FormSpan><FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={DIOCESE_FIELD_LIMITS.website} /></FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionHistoryAndNotes" title="History And Notes" description="The story of the diocese and internal notes." icon={<Icon as={BookOpen} />}>
          <Stack gap={3}>
            <Tabs id="tabsHistoryAndNotes" items={[{ key: 'history', id: 'tabHistory', label: 'History' }, { key: 'notes', id: 'tabNotes', label: 'Notes' }]} value={tab} onChange={setTab} />
            <Show when={tab === 'history'}>
              <TabPanel tabsId="tabsHistoryAndNotes" tabKey="history" tabId="tabHistory">
                <FormRichTextEditor id="txtaHistory" control={control} name="history" label="History" placeholder="Enter history" minHeight={160} />
              </TabPanel>
            </Show>
            <Show when={tab === 'notes'}>
              <TabPanel tabsId="tabsHistoryAndNotes" tabKey="notes" tabId="tabNotes">
                <FormTextarea id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={7} />
              </TabPanel>
            </Show>
          </Stack>
        </FormSection>

        <FormActions status={<EditStatus id="badgeEditStatus" canWrite={access.canWrite} dirty={isDirty} saved={justSaved} />}>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveDiocese" type="submit" variant="primary" loading={isSubmitting} disabled={!isDirty}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelDiocese" variant="outline" onClick={() => { void navigate(DIOCESE_PATHS.home) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
