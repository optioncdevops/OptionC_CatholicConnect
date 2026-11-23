import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormTextField, FormTextarea } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSendCongregationRequest } from '../../hooks/useCongregations'
import type { CongregationRequestFormValues } from '../../types/Congregation.types'
import { EMPTY_REQUEST, toRequestInput, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_FIELD_LIMITS, congregationRequestSchema } from '../../validators/Congregation.validator'

export interface RequestCongregationModalProps {
  kind: CongregationKindConfig
  /** Called after the request was sent, so the page can show the My Requests tab. */
  onSent: () => void
  onClose: () => void
}

/**
 * The Request New Congregation dialog: a congregation that is not in the master yet is requested from Acutis (decision RC2), which approves it as a new congregation or links it
 * to an existing one; the approval adds it to the diocese. Mounted only while open; it closes after a successful send and stays open on a refusal.
 */
export function RequestCongregationModal({ kind, onSent, onClose }: RequestCongregationModalProps) {
  //#region Hooks
  const send = useSendCongregationRequest(kind)
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationRequestFormValues>({ resolver: zodResolver(congregationRequestSchema), defaultValues: EMPTY_REQUEST })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationRequestFormValues) => {
    send.mutate(toRequestInput(values), {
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
        <FormTextField id="txtRequestProvinceName" control={control} name="provinceName" label="Province Name" placeholder="Enter province name" maxLength={CONGREGATION_FIELD_LIMITS.provinceName} />
        <FormTextField id="txtRequestWebsite" control={control} name="website" label="Website" placeholder="Enter website" maxLength={CONGREGATION_FIELD_LIMITS.website} />
        <FormTextarea id="txtaRequestNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={4} maxLength={CONGREGATION_FIELD_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
