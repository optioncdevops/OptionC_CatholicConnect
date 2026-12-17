import { useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCertificateEntries, useCreateCertificateRequest } from '../../hooks/useCertificateRequests'
import type { CertificateEntry, CertificateRequestFormValues } from '../../types/CertificateRequest.types'
import { EMPTY_CERTIFICATE_REQUEST, certificateEntryRowId, toCertificateRequestInput } from '../../utils/certificateRequestUtils'
import { CERTIFICATE_REQUEST_LIMITS, certificateItemsError, certificateRequestSchema } from '../../validators/CertificateRequest.validator'

interface NewCertificateRequestFormProps {
  entries: CertificateEntry[]
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the certificates (the entries without an open request), the purpose and the remarks. A refused save (an entry taken in the
 * meantime) stays in the form with the API's message.
 */
function NewCertificateRequestForm({ entries, pageTitle, onClose }: NewCertificateRequestFormProps) {
  //#region Hooks
  const create = useCreateCertificateRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [chosen, setChosen] = useState<CertificateEntry[]>([])
  const free = useMemo(() => entries.filter((entry) => !entry.hasOpenItem), [entries])
  const requested = entries.length - free.length
  //#endregion

  //#region Form
  const schema = useMemo(() => certificateRequestSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CertificateRequestFormValues>({ resolver: zodResolver(schema), defaultValues: EMPTY_CERTIFICATE_REQUEST })
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CertificateEntry>[]>(() => [
    { id: 'memberName', header: 'Member', accessorKey: 'memberName' },
    { id: 'kindName', header: 'Certificate', accessorKey: 'kindName' },
    { id: 'sacramentDate', header: 'Date', accessorFn: (row) => formatDate(row.sacramentDate) },
    { id: 'code', header: 'Register Ref', accessorKey: 'code' },
    { id: 'issuingParishName', header: 'Issuing Parish', accessorKey: 'issuingParishName' },
  ], [])
  //#endregion

  //#region Handlers
  const onValid = async (values: CertificateRequestFormValues) => {
    setFormError(undefined)
    const itemsError = certificateItemsError(chosen.length)
    if (itemsError !== undefined) {
      setFormError(itemsError)
      notify.error(pageTitle, itemsError)
      return
    }
    try {
      notify.result(pageTitle, await create.mutateAsync(toCertificateRequestInput(values, chosen)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<CertificateRequestFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formNewCertificateRequest" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Stack gap={4}>
        <Show when={requested > 0}>
          <Alert tone="info" title="Already Requested">{`${String(requested)} of your certificates already have a pending or approved request and are not listed.`}</Alert>
        </Show>
        <DataTable
          id="tblCertificateEntries"
          level="secondary"
          columns={columns}
          data={free}
          getRowId={certificateEntryRowId}
          selectable
          onSelectionChange={setChosen}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Certificates Available"
          emptyDescription={requested > 0 ? 'Every certificate you can ask for already has a request. The Certificate Requests list shows its status.' : 'There is no Baptism, First Holy Communion, Confirmation or Matrimony record you can request a certificate for. If you received a sacrament that is not shown, please contact the parish office; they can search the register for you.'}
        />
        <FormTextarea control={control} id="txtaCertificatePurpose" name="purpose" label="Purpose" required autoFocus placeholder="Enter purpose" rows={2} maxLength={CERTIFICATE_REQUEST_LIMITS.purpose} showCount hint="For example a school admission, a marriage preparation or a visa." />
        <FormTextarea control={control} id="txtaCertificateRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={CERTIFICATE_REQUEST_LIMITS.remarks} showCount />
        <FormRequiredNote id="txtNewCertificateRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Send} />} id="btnSubmitCertificateRequest" type="submit" variant="primary" loading={isSubmitting} disabled={free.length === 0}>Request</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelCertificateRequest" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Stack>
    </Form>
  )
  //#endregion
}

export interface NewCertificateRequestDialogProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "New Certificate Request": asks for one or more certificates of the members the member may see; each goes to the parish that holds the register entry. */
export function NewCertificateRequestDialog({ open, pageTitle, onClose }: NewCertificateRequestDialogProps) {
  //#region Hooks
  const entries = useCertificateEntries(open)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgNewCertificateRequest" open={open} onClose={onClose} title="New Certificate Request" description="Choose the certificates and tell the parish what they are for." size="lg">
      <Show when={entries.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={entries.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(entries.error)}</Alert>
      </Show>
      {open && entries.data !== undefined && <NewCertificateRequestForm entries={entries.data} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
