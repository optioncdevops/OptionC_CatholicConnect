import { useMemo, useState } from 'react'
import { ListChecks, Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormRequiredNote, FormSection, FormTextarea } from '@app/components/formControls'
import { PageHeader, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRequestSacramentEntry } from '../hooks/useSacramentRequests'
import type { SacramentRequestFormValues } from '../types/Registration.types'
import { REQUEST_FOR_OPTIONS, emptySacramentRequest, registerLabel, registerListPath, sacramentTargetFromState, toSacramentRequestInput } from '../utils/registrationUtils'
import { SACRAMENT_REQUEST_FIELD_LIMITS, sacramentRequestSchema } from '../validators/Registration.validator'

const PAGE_TITLE = 'Sacramental Request'

/**
 * A request for a correction of a register entry (certificates: My Family > Certificate Requests since phase 16 step C) (`/sacrament-request`, the entry in `location.state` from the Request item of a register list;
 * legacy "Request" dialog of the register screens for a parishioner). The API checks the right of the register (Read Only is enough), the own family of a
 * parishioner and that no request of the entry is still open; the pastor of the parish is notified. Cancel and a sent request return to the register list;
 */
export default function SacramentRequestFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const target = sacramentTargetFromState(location.state)
  const send = useRequestSacramentEntry()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => sacramentRequestSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<SacramentRequestFormValues>({ resolver: zodResolver(schema), defaultValues: emptySacramentRequest() })
  //#endregion

  //#region Handlers
  const goBack = () => { if (target) void navigate(registerListPath(target.kind)) }

  const handleValid = async (values: SacramentRequestFormValues) => {
    if (!target) return
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await send.mutateAsync({ kind: target.kind, input: toSacramentRequestInput(target.entryId, values) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SacramentRequestFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (!target) return <Navigate to="/" replace />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button startIcon={<Icon as={ListChecks} />} id="btnMyRequests" variant="outline" onClick={() => { void navigate('/my-requests') }}>My Requests</Button>} />
      <Form id="formSacramentRequest" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionEntry" title={`${registerLabel(target.kind)} Entry`}>
          <Stack gap={1}>
            <Text id="txtEntryCode" weight="semibold">{target.code}</Text>
            <Text id="txtEntryName" tone="muted">{target.name}</Text>
          </Stack>
        </FormSection>
        <FormSection id="sectionRequest" title="Request">
          <FormRadioGroup control={control} id="rdoRequestFor" name="requestFor" legend="Request For" required inline options={REQUEST_FOR_OPTIONS} />
          <FormTextarea control={control} id="txtaRequestReason" name="reason" label="Reason" required placeholder="Enter reason" rows={4} maxLength={SACRAMENT_REQUEST_FIELD_LIMITS.reason} />
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Send} />} id="btnSendSacramentRequest" type="submit" variant="primary" loading={isSubmitting}>Send Request</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelSacramentRequest" variant="outline" onClick={goBack} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
