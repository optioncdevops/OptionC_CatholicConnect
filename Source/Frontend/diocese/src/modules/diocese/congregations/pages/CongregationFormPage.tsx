import { useEffect, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormRichTextEditor, FormTextField, InputField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useCongregationPresence, useUpdateCongregation } from '../hooks/useCongregationDetails'
import { useAddCongregation, useCongregationMasterOptions, useCongregationProvinceOptions } from '../hooks/useCongregations'
import type { CongregationPresenceDetail, CongregationPresenceEditFormValues, CongregationPresenceFormValues } from '../types/Congregation.types'
import {
  EMPTY_PRESENCE,
  EMPTY_PRESENCE_EDIT,
  PRESENCE_STATUS_OPTIONS,
  PRESENCE_STATUS_WITHDRAWN_VALUE,
  congregationKindFromAddPath,
  congregationKindFromEditPath,
  fromListInState,
  presenceIdFromState,
  toMasterOptions,
  toPresenceEditFormValues,
  toPresenceInput,
  toPresenceUpdateInput,
  toProvinceOptions,
  type CongregationKindConfig,
} from '../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, congregationPresenceEditSchema, congregationPresenceSchema } from '../validators/Congregation.validator'

const ADD_TITLE = 'Add Congregation'
const EDIT_TITLE = 'Edit Congregation'

/**
 * Add Congregation: a congregation of the master (searched on the server as the user types: active, of the menu's type and not yet in the diocese), a province of that
 * congregation and the arrival date. Save and Cancel return to the list; a refused save stays on the page with the API's message.
 */
function CongregationAddForm({ kind }: { kind: CongregationKindConfig }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.path)
  const save = useAddCongregation(kind)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [search, setSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<CongregationPresenceFormValues>({ mode: 'onChange', resolver: zodResolver(congregationPresenceSchema), defaultValues: EMPTY_PRESENCE })
  const congregationId = useWatch({ control, name: 'congregationId' })
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const masters = useCongregationMasterOptions(kind, debouncedSearch)
  const provinces = useCongregationProvinceOptions(kind, toPositiveInt(congregationId))
  //#endregion

  //#region Functions
  const masterOptions = toMasterOptions(masters.data ?? [])
  const provinceOptions = toProvinceOptions(provinces.data ?? [])
  const today = todayIsoDate()
  const goBack = () => { void navigate(kind.path) }
  //#endregion

  //#region Effects
  useEffect(() => {
    setValue('provinceId', '')
  }, [congregationId, setValue])
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationPresenceFormValues) => {
    setFormError(undefined)
    try {
      notify.result(ADD_TITLE, await save.mutateAsync(toPresenceInput(values)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationPresenceFormValues>) => {
    notify.error(ADD_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={ADD_TITLE} />
      <Form id={`formAdd${kind.label}Congregation`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={ADD_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCongregationPresence" title="Congregation In The Diocese">
          <FormGrid cols={3}>
            <FormSelect
              id="ddlCongregation"
              control={control}
              name="congregationId"
              label="Congregation"
              required
              placeholder="Select congregation"
              options={masterOptions}
              onSearch={setSearch}
              loading={masters.isFetching}
            />
            <FormSelect id="ddlProvince" control={control} name="provinceId" label="Province" placeholder="Select province" options={provinceOptions} loading={provinces.isFetching} disabled={!congregationId} />
            <FormTextField id="dtpArrivedOn" control={control} name="arrivedOn" label="Arrived On" type="date" explainYearRange placeholder="Select arrived on" max={today} autoFocus />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id={`btnSave${kind.label}Congregation`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id={`btnCancel${kind.label}Congregation`} variant="outline" onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * The edit form of one presence: the congregation (read only, from the master), its province, the dates, the status, the agreement, the diocese's contact and the notes. Save and
 * Cancel return to the list when it was opened there (`fromList`), else to Congregation Details.
 */
function CongregationEditForm({ kind, presence, fromList }: { kind: CongregationKindConfig; presence: CongregationPresenceDetail; fromList: boolean }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.path)
  const save = useUpdateCongregation(kind)
  const provinces = useCongregationProvinceOptions(kind, presence.congregationId)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CongregationPresenceEditFormValues>({
    mode: 'onChange',
    resolver: zodResolver(congregationPresenceEditSchema),
    defaultValues: EMPTY_PRESENCE_EDIT,
    values: toPresenceEditFormValues(presence),
  })
  const status = useWatch({ control, name: 'status' })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const provinceOptions = toProvinceOptions(provinces.data ?? [])
  const goBack = () => { void (fromList ? navigate(kind.path) : navigate(kind.detailPath, { state: { id: presence.id } })) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationPresenceEditFormValues) => {
    setFormError(undefined)
    try {
      notify.result(EDIT_TITLE, await save.mutateAsync(toPresenceUpdateInput(presence.id, values)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationPresenceEditFormValues>) => {
    notify.error(EDIT_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={EDIT_TITLE} />
      <Form id={`form${kind.label}Congregation`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={EDIT_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCongregationPresence" title="Congregation In The Diocese">
          <FormGrid cols={3}>
            <InputField id="txtCongregation" label="Congregation" value={presence.abbreviation ? `${presence.congregationName} (${presence.abbreviation})` : presence.congregationName} readOnly disabled />
            <FormSelect id="ddlProvince" control={control} name="provinceId" label="Province" placeholder="Select province" clearable options={provinceOptions} loading={provinces.isFetching} />
            <FormTextField id="dtpArrivedOn" control={control} name="arrivedOn" label="Arrived On" type="date" explainYearRange placeholder="Select arrived on" max={today} autoFocus />
            <FormSelect id="ddlStatus" control={control} name="status" label="Status" required placeholder="Select status" options={[...PRESENCE_STATUS_OPTIONS]} />
            <Show when={status === PRESENCE_STATUS_WITHDRAWN_VALUE}>
              <FormTextField id="dtpWithdrawnOn" control={control} name="withdrawnOn" label="Withdrawn On" type="date" explainYearRange required placeholder="Select withdrawn on" max={today} />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionCongregationAgreement" title="Agreement">
          <FormGrid cols={3}>
            <FormTextField id="dtpAgreementSignedOn" control={control} name="agreementSignedOn" label="Agreement Signed On" type="date" explainYearRange placeholder="Select agreement signed on" />
            <FormTextField id="dtpAgreementValidTo" control={control} name="agreementValidTo" label="Agreement Valid To" type="date" explainYearRange placeholder="Select agreement valid to" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionCongregationContact" title="Contact">
          <FormGrid cols={3}>
            <FormTextField id="txtContactName" control={control} name="contactName" label="Contact Name" placeholder="Enter contact name" maxLength={CONGREGATION_DETAIL_LIMITS.contactName} />
            <FormTextField id="txtContactEmail" control={control} name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={CONGREGATION_DETAIL_LIMITS.email} />
            <FormTextField id="txtContactPhone" control={control} name="contactPhone" label="Contact Phone" type="tel" placeholder="Enter contact phone" inputFormat="phone" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormRichTextEditor id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_DETAIL_LIMITS.presenceNotes} minHeight={140} />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id={`btnSave${kind.label}Congregation`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id={`btnCancel${kind.label}Congregation`} variant="outline" onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** Reads the presence of an edit before the form is shown. */
function CongregationEditLoader({ kind, id, fromList }: { kind: CongregationKindConfig; id: number; fromList: boolean }) {
  const presence = useCongregationPresence(kind, id)
  if (presence.isLoading) return <PageSpinner />
  if (presence.error || !presence.data) return <Alert tone="danger" title={EDIT_TITLE}>{errorMessage(presence.error)}</Alert>
  return <CongregationEditForm kind={kind} presence={presence.data} fromList={fromList} />
}

/**
 * The page of `/add-religious-men-congregation` and `/add-religious-women-congregation` (add: no state) and of `/edit-religious-men-congregation` and
 * `/edit-religious-women-congregation` (the presence id in `location.state`, plus `fromList` when the list opened it): the type from the route.
 */
export default function CongregationFormPage() {
  const location = useLocation()
  const addKind = congregationKindFromAddPath(location.pathname)
  if (addKind) return <CongregationAddForm key={addKind.key} kind={addKind} />
  const kind = congregationKindFromEditPath(location.pathname)
  const id = presenceIdFromState(location.state)
  if (!kind) return <Navigate to="/" replace />
  if (id === undefined) return <Navigate to={kind.path} replace />
  return <CongregationEditLoader key={`${kind.key}-${String(id)}`} kind={kind} id={id} fromList={fromListInState(location.state)} />
}
