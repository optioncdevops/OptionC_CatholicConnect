import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useCreateMassRequest, useMassRequest, useMassRequestMemberSearch, useMassRequestOptions, useUpdateMassRequest } from '../hooks/useMassRequests'
import type { MassRequestFormValues } from '../types/MassRequest.types'
import {
  MASS_REQUEST_PATHS,
  emptyMassRequest,
  isRequested,
  massRequestIdFromState,
  memberOptionLabel,
  parishChurchOptions,
  requesterKindOptions,
  toMassRequestFormValues,
  toMassRequestInput,
  toMassRequestUpdateInput,
} from '../utils/massRequestUtils'
import { MASS_REQUEST_FIELD_LIMITS, MASS_REQUEST_KINDS, MASS_REQUEST_MEMBER_PAGE_SIZE, massRequestSchema } from '../validators/MassRequest.validator'

const PAGE_TITLE = 'Mass Request Details'

/**
 * Add (`/add-mass-request`) and edit (`/edit-mass-request`, the id in `location.state`) a mass request (legacy `add-mass-request`, "Mass Details"). Staff ask
 * for a family (a member of it, searched on the server) or a visitor (names, e-mail and mobile); a request a member made shows Member. The e-mail and mobile
 * of a family request start as the member's and may be changed (the API falls back to the member's when they are left empty). A parishioner of role 10 (the
 * member view, from the API's options) gets the simpler legacy member form: the request is always for the own member, which the API applies whatever is sent.
 * The Parish select offers the parish only (no mission parish in the Parish app) and is preselected on a new request. A request can be changed only while it is
 * Requested; Cancel and a saved form return to the list.
 */
export default function MassRequestFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(MASS_REQUEST_PATHS.list)
  const isEdit = location.pathname === MASS_REQUEST_PATHS.edit
  const id = isEdit ? massRequestIdFromState(location.state) : undefined
  const existing = useMassRequest(id)
  const options = useMassRequestOptions()
  const create = useCreateMassRequest()
  const update = useUpdateMassRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  /** The member whose contact was last copied into the form. */
  const [appliedMemberId, setAppliedMemberId] = useState<string>()
  /** The option of the chosen member, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string }>()
  //#endregion

  //#region Form
  const isMemberView = options.data?.isMemberView === true
  const schema = useMemo(() => massRequestSchema(isMemberView, existing.data?.firstChoiceDate), [isMemberView, existing.data?.firstChoiceDate])
  const stored = useMemo(() => (isEdit ? (existing.data ? toMassRequestFormValues(existing.data) : undefined) : (options.data ? emptyMassRequest(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, getValues, formState: { isSubmitting, isDirty } } = useForm<MassRequestFormValues>({ resolver: zodResolver(schema), defaultValues: emptyMassRequest(), values: stored })
  const [requesterKind, memberId] = useWatch({ control, name: ['requesterKind', 'memberId'] })
  const isVisitor = requesterKind === MASS_REQUEST_KINDS.visitor
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const members = useMassRequestMemberSearch({ search: emptyToUndefined(search), pageNumber: 1, pageSize: MASS_REQUEST_MEMBER_PAGE_SIZE }, access.canWrite && options.data !== undefined && !isMemberView && !isVisitor)
  const found = useMemo(() => (members.data?.items ?? []).map((item) => ({ value: idToText(item.id), label: memberOptionLabel(item) })), [members.data])
  const match = found.find((option) => option.value === memberId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  if (!match && existing.data?.memberId && chosen === undefined)
    setChosen({ value: idToText(existing.data.memberId), label: memberOptionLabel({ firstName: existing.data.firstName, lastName: existing.data.lastName, familyName: existing.data.familyName ?? '', code: '' }) })
  const memberOptions = chosen && chosen.value === memberId && !match ? [chosen, ...found] : found
  const picked = members.data?.items.find((item) => idToText(item.id) === memberId)
  const applyMember = useCallback(() => {
    if (!picked) return
    if (getValues('email').trim() === '') setValue('email', picked.email ?? '', { shouldDirty: true })
    if (getValues('mobile').trim() === '') setValue('mobile', formatUsPhone(picked.mobile), { shouldDirty: true })
    setAppliedMemberId(idToText(picked.id))
  }, [picked, getValues, setValue])
  const churchOptions = useMemo(() => parishChurchOptions(options.data?.churches ?? [], existing.data), [options.data, existing.data])
  const kindOptions = useMemo(() => requesterKindOptions(existing.data?.requesterKind === 3), [existing.data])
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const canSave = access.canWrite && (!isEdit || (existing.data !== undefined && isRequested(existing.data)))
  const goToList = () => { void navigate(MASS_REQUEST_PATHS.list) }
  //#endregion

  //#region Effects
  // A member chosen in the picker fills the empty e-mail and mobile once.
  useClearStaleValue(picked !== undefined && idToText(picked.id) !== appliedMemberId, true, applyMember)
  //#endregion

  //#region Handlers
  const handleValid = async (values: MassRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toMassRequestInput(values)) : await update.mutateAsync(toMassRequestUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MassRequestFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={MASS_REQUEST_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={isMemberView}>
        <Alert id="txtMassRequestSteps" tone="info" title="How It Works">The parish office approves or rejects your request. The Mass Requests page shows the answer.</Alert>
      </Show>
      <Form id="formMassRequest" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <Show when={!isMemberView}>
          <FormSection id="sectionRequester" title="Requester">
            <FormGrid cols={4}>
              <FormSpan>
                <FormRadioGroup id="rdoRequestBy" control={control} name="requesterKind" legend="Request By" required inline options={kindOptions} />
              </FormSpan>
              <Show when={!isVisitor}>
                <FormSpan span={2}>
                  <FormSelect control={control} id="ddlMember" name="memberId" label="Requested By" required placeholder="Select requested by" options={memberOptions} loading={members.isFetching} onSearch={setSearchText} hint="Type the beginning of the last name, the member id or the family name." />
                </FormSpan>
              </Show>
              <Show when={isVisitor}>
                <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required placeholder="Enter first name" maxLength={MASS_REQUEST_FIELD_LIMITS.name} />
                <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={MASS_REQUEST_FIELD_LIMITS.name} />
              </Show>
              <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" required={isVisitor} placeholder="Enter email" maxLength={MASS_REQUEST_FIELD_LIMITS.email} />
              <FormTextField control={control} id="txtMobile" name="mobile" label="Mobile Number" type="tel" required={isVisitor} inputFormat="phone" placeholder="Enter mobile number" />
            </FormGrid>
          </FormSection>
        </Show>

        <FormSection id="sectionSchedule" title="Preferred Date">
          <FormGrid>
            <FormSelect control={control} id="ddlChurch" name="churchId" label="Parish" required placeholder="Select parish" options={churchOptions} />
            <FormTextField control={control} id="dtpFirstChoiceDate" name="firstChoiceDate" label="First Choice Date" type="date" required placeholder="Select first choice date" min={today} />
            <FormTextField control={control} id="dtpSecondChoiceDate" name="secondChoiceDate" label="Second Choice Date" type="date" placeholder="Select second choice date" min={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMass" title="Intention">
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtDedicatedTo" name="dedicatedTo" label="Dedicated To" placeholder="Enter dedicated to" maxLength={MASS_REQUEST_FIELD_LIMITS.dedicatedTo} />
          </FormGrid>
          <FormGrid cols={2}>
            <FormTextarea control={control} id="txtaIntention" name="intention" label="Intention" required placeholder="Enter intention" rows={3} maxLength={MASS_REQUEST_FIELD_LIMITS.intention} showCount />
            <FormTextarea control={control} id="txtaAdditionalInformation" name="additionalInformation" label="Additional Information" placeholder="Enter additional information" rows={3} maxLength={MASS_REQUEST_FIELD_LIMITS.additionalInformation} showCount />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={canSave}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMassRequest" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelMassRequest" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
