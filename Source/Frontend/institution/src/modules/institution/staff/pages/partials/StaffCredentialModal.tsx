import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCredentialTypes, useSaveStaffCredential, useStaffCredential, useUpdateStaffCredential } from '../../hooks/useStaffTracking'
import type { CredentialKind, StaffCredentialDetail, StaffCredentialFormValues } from '../../types/StaffTracking.types'
import { CREDENTIAL_KIND, CREDENTIAL_KIND_NAMES, toCredentialFieldsInput, toCredentialFormValues, toCredentialTypeOptions } from '../../utils/staffTrackingUtils'
import { STAFF_TRACKING_FIELD_LIMITS, staffCredentialSchema } from '../../validators/StaffTracking.validator'
import { TrackingCopyField } from './TrackingCopyField'

export interface StaffCredentialModalProps {
  /** Open with `0` to add, with a credential id to edit; `undefined` closes the dialog. */
  target: number | undefined
  staffId: number
  kind: CredentialKind
  pageTitle: string
  onClose: () => void
}

interface CredentialFormProps extends Omit<StaffCredentialModalProps, 'target'> {
  row: StaffCredentialDetail | undefined
}

/** The fields of one credential: type (of the kind, or Other), number, issuing authority, level and hours (catechist), dates, notes and an optional copy. */
function CredentialForm({ row, staffId, kind, pageTitle, onClose }: CredentialFormProps) {
  //#region Hooks
  const types = useCredentialTypes(kind)
  const save = useSaveStaffCredential()
  const update = useUpdateStaffCredential()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [file, setFile] = useState<File>()
  const [removeFile, setRemoveFile] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StaffCredentialFormValues>({ resolver: zodResolver(staffCredentialSchema(todayIsoDate())), defaultValues: toCredentialFormValues(row) })
  const typeOptions = useMemo(() => toCredentialTypeOptions(types.data ?? []), [types.data])
  const isCatechist = kind === CREDENTIAL_KIND.catechist
  //#endregion

  //#region Handlers
  const onValid = async (values: StaffCredentialFormValues) => {
    const fields = toCredentialFieldsInput(values)
    setFormError(undefined)
    try {
      if (row) notify.result(pageTitle, await update.mutateAsync({ ...fields, id: row.id, file, removeFile }))
      else notify.result(pageTitle, await save.mutateAsync({ ...fields, staffId, credentialKind: kind, file }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StaffCredentialFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formStaffCredential" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormGrid cols={2}>
        <FormSelect id="ddlCredentialType" control={control} name="credentialTypeId" label="Credential Type" required placeholder="Select credential type" searchable={false} options={typeOptions} />
        <FormTextField id="txtCredentialNumber" control={control} name="number" label="Number" autoFocus placeholder="Enter number" maxLength={STAFF_TRACKING_FIELD_LIMITS.number} />
        <FormTextField id="txtCredentialIssuedBy" control={control} name="issuedBy" label="Issued By" placeholder="Enter issued by" maxLength={STAFF_TRACKING_FIELD_LIMITS.issuedBy} />
        <Show when={isCatechist}>
          <FormTextField id="txtCredentialLevel" control={control} name="level" label="Level" placeholder="Enter level" maxLength={STAFF_TRACKING_FIELD_LIMITS.level} />
          <FormTextField id="txtCredentialHours" control={control} name="hours" label="Hours" placeholder="Enter hours" />
        </Show>
        <FormTextField id="dtpCredentialIssuedOn" control={control} name="issuedOn" label="Issued On" type="date" placeholder="Select issued on" />
        <FormTextField id="dtpCredentialExpiresOn" control={control} name="expiresOn" label="Expires On" type="date" placeholder="Select expires on" hint="Leave empty when it does not expire." />
        <FormSpan>
          <FormTextarea id="txtaCredentialNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={3} maxLength={STAFF_TRACKING_FIELD_LIMITS.notes} />
        </FormSpan>
      </FormGrid>
      <TrackingCopyField id="CredentialCopy" storedName={row?.originalFileName} file={file} onFileChange={setFile} removeFile={removeFile} onRemoveFileChange={setRemoveFile} onReject={(message) => { notify.error(pageTitle, message) }} />
      <FormRequiredNote id="txtCredentialRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button id="btnSaveStaffCredential" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
        <Button id="btnCancelStaffCredential" variant="outline" startIcon={<Icon as={X} />} onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** Add or edit a licence, certification or catechist certification of the person (IN5-3 / IN5-4); an edit reads the credential first. */
export function StaffCredentialModal({ target, staffId, kind, pageTitle, onClose }: StaffCredentialModalProps) {
  //#region Hooks
  const existing = useStaffCredential(target || undefined)
  //#endregion

  //#region Render
  const title = `${target ? 'Edit' : 'Add'} ${CREDENTIAL_KIND_NAMES[kind]}`
  return (
    <Modal id="dlgStaffCredential" open={target !== undefined} onClose={onClose} title={title} size="lg">
      <Show when={Boolean(target) && existing.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={target === 0 || existing.data}>
        <CredentialForm key={String(target ?? 0)} row={target ? existing.data : undefined} staffId={staffId} kind={kind} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
