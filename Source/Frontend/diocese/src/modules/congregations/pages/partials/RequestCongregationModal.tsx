import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { FormRadioGroup, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSendCongregationRequest } from '../../hooks/useCongregations'
import type { CongregationRequestFormValues } from '../../types/Congregation.types'
import { CANONICAL_RIGHT_OPTIONS, CLERICAL_OPTIONS, EMPTY_REQUEST, INSTITUTE_FORM_OPTIONS, toRequestInput, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_FIELD_LIMITS, REQUEST_DIOCESAN, congregationRequestSchema } from '../../validators/Congregation.validator'

export interface RequestCongregationModalProps {
  kind: CongregationKindConfig
  /** Called after the request was sent, so the page can show the My Requests tab. */
  onSent: () => void
  onClose: () => void
}

/**
 * The Request New Congregation dialog: a congregation that is not in the master yet is requested from Acutis (decision RC2), which approves it as a new congregation or links it
 * to an existing one; the approval adds it to the diocese. The diocese states the canonical right and the form (and, on the Men menu, Clerical Or Lay); Approve As New
 * creates the master with them, and a Diocesan congregation gets the requesting diocese as its home diocese. Mounted only while open; it closes after a successful send and
 * stays open on a refusal.
 */
export function RequestCongregationModal({ kind, onSent, onClose }: RequestCongregationModalProps) {
  //#region Hooks
  const send = useSendCongregationRequest(kind)
  const isMen = kind.key === 'men'
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationRequestFormValues>({ resolver: zodResolver(congregationRequestSchema(isMen)), defaultValues: EMPTY_REQUEST })
  const canonicalRight = useWatch({ control, name: 'canonicalRight' })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationRequestFormValues) => {
    send.mutate(toRequestInput(values, isMen), {
      onSuccess: (result) => { notify.result(kind.title, result); onSent() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationRequestFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlgRequest${kind.label}Congregation`}
      open
      onClose={onClose}
      title="Request New Congregation"
      footer={(
        <>
          <Button id={`btnSave${kind.label}CongregationRequest`} variant="primary" startIcon={<Icon as={Save} />} loading={send.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}CongregationRequest`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormTextField id="txtRequestName" control={control} name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={CONGREGATION_FIELD_LIMITS.name} />
        <FormTextField id="txtRequestAbbreviation" control={control} name="abbreviation" label="Abbreviation" placeholder="Enter abbreviation" maxLength={CONGREGATION_FIELD_LIMITS.abbreviation} />
        <FormSelect id="ddlRequestCanonicalRight" control={control} name="canonicalRight" label="Canonical Right" required placeholder="Select canonical right" searchable={false} clearable={false} options={[...CANONICAL_RIGHT_OPTIONS]} />
        <Show when={canonicalRight === REQUEST_DIOCESAN}>
          <Alert tone="info" title="Home Diocese">A congregation of diocesan right is created with this diocese as its Home Diocese when Acutis approves the request.</Alert>
        </Show>
        <FormSelect id="ddlRequestInstituteForm" control={control} name="instituteForm" label="Form" required placeholder="Select form" searchable={false} clearable={false} options={[...INSTITUTE_FORM_OPTIONS]} />
        <Show when={isMen}>
          <FormRadioGroup id="rdoRequestClerical" control={control} name="isClerical" legend="Clerical Or Lay" required inline options={[...CLERICAL_OPTIONS]} />
        </Show>
        <FormTextField id="txtRequestProvinceName" control={control} name="provinceName" label="Province Name" placeholder="Enter province name" maxLength={CONGREGATION_FIELD_LIMITS.provinceName} />
        <FormTextField id="txtRequestWebsite" control={control} name="website" label="Website" placeholder="Enter website" maxLength={CONGREGATION_FIELD_LIMITS.website} />
        <FormTextarea id="txtaRequestNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={4} maxLength={CONGREGATION_FIELD_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
