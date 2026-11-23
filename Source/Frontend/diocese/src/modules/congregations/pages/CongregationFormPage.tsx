import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField, InputField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCongregationPresence, useUpdateCongregation } from '../hooks/useCongregationDetails'
import { useCongregationProvinceOptions } from '../hooks/useCongregations'
import type { CongregationPresenceDetail, CongregationPresenceEditFormValues } from '../types/Congregation.types'
import {
  EMPTY_PRESENCE_EDIT,
  PRESENCE_STATUS_OPTIONS,
  PRESENCE_STATUS_WITHDRAWN_VALUE,
  congregationKindFromEditPath,
  presenceIdFromState,
  toPresenceEditFormValues,
  toPresenceUpdateInput,
  toProvinceOptions,
  type CongregationKindConfig,
} from '../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, congregationPresenceEditSchema } from '../validators/Congregation.validator'

const PAGE_TITLE = 'Edit Congregation'

/** The edit form of one presence: the congregation (read only, from the master), its province, the dates, the status, the agreement, the diocese's contact and the notes. */
function CongregationForm({ kind, presence }: { kind: CongregationKindConfig; presence: CongregationPresenceDetail }) {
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
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CongregationPresenceEditFormValues>({
    resolver: zodResolver(congregationPresenceEditSchema),
    defaultValues: EMPTY_PRESENCE_EDIT,
    values: toPresenceEditFormValues(presence),
  })
  const status = useWatch({ control, name: 'status' })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const provinceOptions = toProvinceOptions(provinces.data ?? [])
  const goToDetails = () => { void navigate(kind.detailPath, { state: { id: presence.id } }) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationPresenceEditFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toPresenceUpdateInput(presence.id, values)))
      goToDetails()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationPresenceEditFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id={`form${kind.label}Congregation`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCongregationPresence" title="Congregation In The Diocese">
          <FormGrid cols={3}>
            <InputField id="txtCongregation" label="Congregation" value={presence.abbreviation ? `${presence.congregationName} (${presence.abbreviation})` : presence.congregationName} readOnly disabled />
            <FormSelect id="ddlProvince" control={control} name="provinceId" label="Province" placeholder="Select province" clearable options={provinceOptions} loading={provinces.isFetching} />
            <FormTextField id="dtpArrivedOn" control={control} name="arrivedOn" label="Arrived On" type="date" placeholder="Select arrived on" max={today} autoFocus />
            <FormSelect id="ddlStatus" control={control} name="status" label="Status" required placeholder="Select status" searchable={false} options={[...PRESENCE_STATUS_OPTIONS]} />
            <Show when={status === PRESENCE_STATUS_WITHDRAWN_VALUE}>
              <FormTextField id="dtpWithdrawnOn" control={control} name="withdrawnOn" label="Withdrawn On" type="date" required placeholder="Select withdrawn on" max={today} />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionCongregationAgreement" title="Agreement">
          <FormGrid cols={3}>
            <FormTextField id="dtpAgreementSignedOn" control={control} name="agreementSignedOn" label="Agreement Signed On" type="date" placeholder="Select agreement signed on" />
            <FormTextField id="dtpAgreementValidTo" control={control} name="agreementValidTo" label="Agreement Valid To" type="date" placeholder="Select agreement valid to" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionCongregationContact" title="Contact">
          <FormGrid cols={3}>
            <FormTextField id="txtContactName" control={control} name="contactName" label="Contact Name" placeholder="Enter contact name" maxLength={CONGREGATION_DETAIL_LIMITS.contactName} />
            <FormTextField id="txtContactEmail" control={control} name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={CONGREGATION_DETAIL_LIMITS.email} />
            <FormTextField id="txtContactPhone" control={control} name="contactPhone" label="Contact Phone" placeholder="Enter contact phone" maxLength={CONGREGATION_DETAIL_LIMITS.phone} />
          </FormGrid>
          <FormTextarea id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_DETAIL_LIMITS.presenceNotes} showCount />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id={`btnSave${kind.label}Congregation`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id={`btnCancel${kind.label}Congregation`} variant="outline" onClick={goToDetails}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** The page of `/edit-religious-men-congregation` and `/edit-religious-women-congregation`: the type from the route, the presence id from `location.state`. */
function CongregationFormLoader({ kind, id }: { kind: CongregationKindConfig; id: number }) {
  const presence = useCongregationPresence(kind, id)
  if (presence.isLoading) return <PageSpinner />
  if (presence.error || !presence.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(presence.error)}</Alert>
  return <CongregationForm kind={kind} presence={presence.data} />
}

export default function CongregationFormPage() {
  const location = useLocation()
  const kind = congregationKindFromEditPath(location.pathname)
  const id = presenceIdFromState(location.state)
  if (!kind) return <Navigate to="/" replace />
  if (id === undefined) return <Navigate to={kind.path} replace />
  return <CongregationFormLoader key={`${kind.key}-${String(id)}`} kind={kind} id={id} />
}
