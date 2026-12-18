import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormRichTextEditor, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSendCongregationRequest } from '../hooks/useCongregations'
import type { CongregationRequestFormValues } from '../types/Congregation.types'
import { CANONICAL_RIGHT_OPTIONS, CLERICAL_OPTIONS, EMPTY_REQUEST, INSTITUTE_FORM_OPTIONS, congregationKindFromRequestPath, toRequestInput, type CongregationKindConfig } from '../utils/congregationUtils'
import { CONGREGATION_FIELD_LIMITS, REQUEST_DIOCESAN, congregationRequestSchema } from '../validators/Congregation.validator'

const PAGE_TITLE = 'Request New Congregation'

/**
 * Request New Congregation: a congregation that is not in the master yet is requested from Acutis (decision RC2), which approves it as a new congregation or links it to an
 * existing one; the approval adds it to the diocese. The diocese states the canonical right and the form (and, on the Men menu, Clerical Or Lay); Approve As New creates the master
 * with them, and a Diocesan congregation gets the requesting diocese as its home diocese. After a send the list opens on My Requests; Cancel returns to the list.
 */
function CongregationRequestForm({ kind }: { kind: CongregationKindConfig }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.path)
  const send = useSendCongregationRequest(kind)
  const isMen = kind.key === 'men'
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CongregationRequestFormValues>({ mode: 'onChange', resolver: zodResolver(congregationRequestSchema(isMen)), defaultValues: EMPTY_REQUEST })
  const canonicalRight = useWatch({ control, name: 'canonicalRight' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await send.mutateAsync(toRequestInput(values, isMen)))
      void navigate(kind.path, { state: { tab: 'requests' } })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationRequestFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id={`formRequest${kind.label}Congregation`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCongregationRequest" title="Congregation">
          <FormGrid cols={3}>
            <FormTextField id="txtRequestName" control={control} name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={CONGREGATION_FIELD_LIMITS.name} />
            <FormTextField id="txtRequestAbbreviation" control={control} name="abbreviation" label="Abbreviation" placeholder="Enter abbreviation" maxLength={CONGREGATION_FIELD_LIMITS.abbreviation} />
            <FormSelect id="ddlRequestCanonicalRight" control={control} name="canonicalRight" label="Canonical Right" required placeholder="Select canonical right" searchable={false} clearable={false} options={[...CANONICAL_RIGHT_OPTIONS]} />
            <FormSelect id="ddlRequestInstituteForm" control={control} name="instituteForm" label="Form" required placeholder="Select form" searchable={false} clearable={false} options={[...INSTITUTE_FORM_OPTIONS]} />
            <Show when={isMen}>
              <FormRadioGroup id="rdoRequestClerical" control={control} name="isClerical" legend="Clerical or Lay" required inline options={[...CLERICAL_OPTIONS]} />
            </Show>
            <FormTextField id="txtRequestProvinceName" control={control} name="provinceName" label="Province Name" placeholder="Enter province name" maxLength={CONGREGATION_FIELD_LIMITS.provinceName} />
            <FormSpan span={2}>
              <FormTextField id="txtRequestWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={CONGREGATION_FIELD_LIMITS.website} />
            </FormSpan>
          </FormGrid>
          <Show when={canonicalRight === REQUEST_DIOCESAN}>
            <Alert tone="info" title="Home Diocese">A congregation of diocesan right is created with this diocese as its Home Diocese when Acutis approves the request.</Alert>
          </Show>
        </FormSection>

        <FormSection id="sectionRequestNotes" title="Notes">
          <FormRichTextEditor id="txtaRequestNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" minHeight={140} maxLength={CONGREGATION_FIELD_LIMITS.notes} />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button id={`btnSave${kind.label}CongregationRequest`} type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}CongregationRequest`} variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(kind.path) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** The page of `/request-religious-men-congregation` and `/request-religious-women-congregation`: the type from the route, no state. */
export default function CongregationRequestFormPage() {
  const kind = congregationKindFromRequestPath(useLocation().pathname)
  return kind ? <CongregationRequestForm key={kind.key} kind={kind} /> : <Navigate to="/" replace />
}
