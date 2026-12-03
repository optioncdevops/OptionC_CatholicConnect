import { useMemo, useState } from 'react'
import { Church, Landmark, Save, Trash2, Undo2, UsersRound, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, ButtonNavbar, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCongregation, useCongregationCountries, useCongregationDioceses, useCongregationLogo, useCongregationLogoChange, useCreateCongregation, useUpdateCongregation } from '../hooks/useCongregations'
import type { CongregationFormValues } from '../types/Congregation.types'
import { CONGREGATION_CLERICAL_OPTIONS, CONGREGATION_FORM_OPTIONS, CONGREGATION_PATHS, CONGREGATION_RIGHT_OPTIONS, CONGREGATION_TYPE_OPTIONS, congregationIdFromState, congregationTabFromState, emptyCongregation, toCongregationFormValues, toCongregationInput, type CongregationTab } from '../utils/congregationUtils'
import { CONGREGATION_DIOCESAN, CONGREGATION_FIELD_LIMITS, CONGREGATION_FILE_LIMITS, CONGREGATION_MEN, congregationSchema } from '../validators/Congregation.validator'
import CongregationProvincesTab from './partials/CongregationProvincesTab'
import CongregationUsersTab from './partials/CongregationUsersTab'

const PAGE_TITLE = 'Congregation Details'

/**
 * Add (`/add-congregation`) and edit (`/edit-congregation`, the id in `location.state`) a congregation of the master, with its logo. The
 * Provinces tab lists the provinces of a saved congregation (a new one gets its provinces after the first save); the Users tab its Congregation portal accounts (RC6).
 */
export default function CongregationFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === CONGREGATION_PATHS.edit
  const id = isEdit ? congregationIdFromState(location.state) : undefined
  const access = useFeatureAccess(CONGREGATION_PATHS.list)
  const existing = useCongregation(id)
  const dioceses = useCongregationDioceses()
  const countries = useCongregationCountries()
  const savedLogo = useCongregationLogo(id, existing.data?.hasLogo)
  const savedLogoUrl = useObjectUrl(savedLogo.data)
  const create = useCreateCongregation()
  const update = useUpdateCongregation(id)
  const logoChange = useCongregationLogoChange()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<CongregationTab>(congregationTabFromState(location.state))
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<CongregationFormValues>({
    resolver: zodResolver(congregationSchema),
    defaultValues: emptyCongregation(),
    values: existing.data ? toCongregationFormValues(existing.data) : undefined,
  })

  const [name, congregationType, canonicalRight, logo, removeLogo] = useWatch({ control, name: ['name', 'congregationType', 'canonicalRight', 'logo', 'removeLogo'] })
  //#endregion

  //#region Functions
  const newLogoUrl = useObjectUrl(logo[0])
  const shownLogoUrl = newLogoUrl ?? (removeLogo ? undefined : savedLogoUrl)
  const dioceseOptions = useMemo(() => (dioceses.data ?? []).map((diocese) => ({ value: idToText(diocese.id), label: diocese.name })), [dioceses.data])
  const countryOptions = useMemo(() => (countries.data ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [countries.data])
  //#endregion

  //#region Handlers
  /** Saves the form, then the logo change (a new file, or the removal of the saved one); the save's message is the toast, a failed logo call adds its own and keeps the page open for a retry. */
  const handleValid = async (values: CongregationFormValues) => {
    setFormError(undefined)
    try {
      const input = toCongregationInput(values)
      const result = isEdit ? await update.mutateAsync(input) : await create.mutateAsync(input)
      notify.result(PAGE_TITLE, result)
      const savedId = isEdit ? id : typeof result.data === 'number' ? result.data : undefined
      const image = values.logo[0] ?? null
      if (savedId !== undefined && (image !== null || (values.removeLogo && existing.data?.hasLogo === true))) {
        try {
          await logoChange.mutateAsync({ id: savedId, image })
        } catch (e) {
          // The congregation is saved but the logo is not: stay on the edit page (a new one moves there) so the logo can be retried.
          notify.failure(PAGE_TITLE, e)
          setFormError(errorMessage(e))
          if (!isEdit) void navigate(CONGREGATION_PATHS.edit, { state: { id: savedId }, replace: true })
          return
        }
      }
      if (isEdit || savedId === undefined) void navigate(CONGREGATION_PATHS.list)
      else void navigate(CONGREGATION_PATHS.edit, { state: { id: savedId }, replace: true })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={CONGREGATION_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={CONGREGATION_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || dioceses.isLoading || countries.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (dioceses.error ?? countries.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dioceses.error ?? countries.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <ButtonNavbar
          id="navCongregation"
          ariaLabel="Choose Section"
          value={tab}
          onChange={setTab}
          items={[
            { key: 'details', id: 'tabDetails', label: 'Details', icon: <Icon as={Church} /> },
            { key: 'provinces', id: 'tabProvinces', label: 'Provinces', icon: <Icon as={Landmark} />, disabled: id === undefined },
            { key: 'users', id: 'tabUsers', label: 'Users', icon: <Icon as={UsersRound} />, disabled: id === undefined },
          ]}
        />
      </PagePanel>
      <Show when={tab === 'provinces' && id !== undefined}>
        <CongregationProvincesTab congregationId={id ?? 0} canWrite={access.canWrite} />
      </Show>
      <Show when={tab === 'users' && id !== undefined}>
        <CongregationUsersTab congregationId={id ?? 0} canWrite={access.canWrite} />
      </Show>
      <Show when={tab === 'details'}>
        <Form id="formCongregation" readOnly={!access.canWrite} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormRequiredNote id="txtRequiredNote" />
          <FormSection id="sectionBasicInformation" title="Basic Information">
            <Stack gap={2}>
              <FormFileDropzone id="fileCongregationLogo" control={control} name="logo" label="Upload Congregation Logo" extensions={CONGREGATION_FILE_LIMITS.extensions} maxSizeMb={CONGREGATION_FILE_LIMITS.maxSizeMb} preview={<Avatar name={name.trim() || 'Congregation'} src={shownLogoUrl} size="lg" />} />
              <Show when={isEdit && existing.data?.hasLogo && logo.length === 0}>
                <Button startIcon={<Icon as={removeLogo ? Undo2 : Trash2} />} id="btnRemoveLogo" variant="outline" onClick={() => { setValue('removeLogo', !removeLogo, { shouldDirty: true }) }}>{removeLogo ? 'Keep Logo' : 'Remove Logo'}</Button>
              </Show>
            </Stack>
            <FormGrid>
              <FormTextField id="txtName" control={control} name="name" label="Congregation Name" required autoFocus placeholder="Enter congregation name" maxLength={CONGREGATION_FIELD_LIMITS.name} />
              <FormTextField id="txtAbbreviation" control={control} name="abbreviation" label="Abbreviation" placeholder="Enter abbreviation" maxLength={CONGREGATION_FIELD_LIMITS.abbreviation} />
              <FormRadioGroup id="rdoCongregationType" control={control} name="congregationType" legend="Type" required inline fieldAligned options={[...CONGREGATION_TYPE_OPTIONS]} />
              <Show when={congregationType === CONGREGATION_MEN}>
                <FormRadioGroup id="rdoClerical" control={control} name="isClerical" legend="Clerical Or Lay" required inline fieldAligned options={[...CONGREGATION_CLERICAL_OPTIONS]} />
              </Show>
              <FormSelect id="ddlInstituteForm" control={control} name="instituteForm" label="Form" required placeholder="Select form" searchable={false} options={[...CONGREGATION_FORM_OPTIONS]} />
              <FormSelect id="ddlCanonicalRight" control={control} name="canonicalRight" label="Canonical Right" required placeholder="Select canonical right" searchable={false} options={[...CONGREGATION_RIGHT_OPTIONS]} />
              <Show when={canonicalRight === CONGREGATION_DIOCESAN}>
                <FormSelect id="ddlHomeDiocese" control={control} name="homeDioceseId" label="Home Diocese" required placeholder="Select home diocese" options={dioceseOptions} />
              </Show>
              <FormSwitch fieldAligned id="chkActive" control={control} name="isActive" label="Active" />
            </FormGrid>
          </FormSection>

          <FormSection id="sectionFoundation" title="Foundation">
            <FormGrid cols={4}>
              <FormTextField id="txtFounder" control={control} name="founder" label="Founder" placeholder="Enter founder" maxLength={CONGREGATION_FIELD_LIMITS.founder} />
              <FormTextField id="txtFoundedPlace" control={control} name="foundedPlace" label="Founded Place" placeholder="Enter founded place" maxLength={CONGREGATION_FIELD_LIMITS.founder} />
              <FormTextField id="txtFoundedYear" control={control} name="foundedYear" label="Founded Year" inputMode="numeric" placeholder="Enter founded year" maxLength={CONGREGATION_FIELD_LIMITS.foundedYearLength} />
              <FormTextField id="txtFeastDay" control={control} name="feastDay" label="Feast Day" placeholder="Enter feast day" maxLength={CONGREGATION_FIELD_LIMITS.feastDay} />
            </FormGrid>
            <FormTextarea id="txtaCharism" control={control} name="charism" label="Charism" placeholder="Enter charism" maxLength={CONGREGATION_FIELD_LIMITS.charism} showCount />
          </FormSection>

          <FormSection id="sectionGeneralate" title="Generalate">
            <FormGrid cols={4}>
              <FormSpan><FormTextField id="txtGeneralateAddress" control={control} name="generalateAddress" label="Generalate Address" placeholder="Enter generalate address" maxLength={CONGREGATION_FIELD_LIMITS.address} /></FormSpan>
              <FormTextField id="txtGeneralateCity" control={control} name="generalateCity" label="Generalate City" placeholder="Enter generalate city" maxLength={CONGREGATION_FIELD_LIMITS.city} />
              <FormSelect id="ddlGeneralateCountry" control={control} name="generalateCountryId" label="Generalate Country" placeholder="Select generalate country" options={countryOptions} />
              <FormSpan><FormTextField id="txtWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={CONGREGATION_FIELD_LIMITS.website} /></FormSpan>
            </FormGrid>
          </FormSection>

          <FormActions>
            <Show when={access.canWrite}>
              <Button startIcon={<Icon as={Save} />} id="btnSaveCongregation" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
            </Show>
            <Button startIcon={<Icon as={X} />} id="btnCancelCongregation" variant="outline" onClick={() => { void navigate(CONGREGATION_PATHS.list) }}>Cancel</Button>
          </FormActions>
        </Form>
      </Show>
    </Stack>
  )
  //#endregion
}
