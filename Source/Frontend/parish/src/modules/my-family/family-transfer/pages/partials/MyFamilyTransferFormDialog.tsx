import { useEffect, useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner, UnsavedChangesDialog } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useCreateMyFamilyTransfer, useMyFamilyTransferDestinations, useMyFamilyTransferDetails, useUpdateMyFamilyTransfer } from '../../hooks/useMyFamilyTransfers'
import type { MyFamilyTransferFormValues, MyFamilyTransferRequest, MyFamilyTransferRow } from '../../types/MyFamilyTransfer.types'
import { EMPTY_MY_FAMILY_TRANSFER, myFamilyTransferDestinationLabel, toMyFamilyTransferFormValues, toMyFamilyTransferInput } from '../../utils/myFamilyTransferUtils'
import { MY_FAMILY_TRANSFER_LIMITS, myFamilyTransferSchema } from '../../validators/MyFamilyTransfer.validator'

interface MyFamilyTransferFormProps {
  /** The returned request to correct; undefined asks for a new transfer. */
  request?: MyFamilyTransferRequest
  pageTitle: string
  /** Tells the dialog that the form holds changes that are not saved. */
  onDirtyChange: (dirty: boolean) => void
  /** The request was saved. */
  onSaved: () => void
  onCancel: () => void
}

/** The fields of the dialog: the destination (searched on the server), the reason, the proposed date and the remarks. A refused save stays in the form. */
function MyFamilyTransferForm({ request, pageTitle, onDirtyChange, onSaved, onCancel }: MyFamilyTransferFormProps) {
  //#region Hooks
  const create = useCreateMyFamilyTransfer()
  const update = useUpdateMyFamilyTransfer()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  //#endregion

  //#region Form
  const schema = useMemo(() => myFamilyTransferSchema(), [])
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<MyFamilyTransferFormValues>({
    resolver: zodResolver(schema),
    defaultValues: request ? toMyFamilyTransferFormValues(request) : EMPTY_MY_FAMILY_TRANSFER,
  })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const destinations = useMyFamilyTransferDestinations({ pageNumber: 1, pageSize: MY_FAMILY_TRANSFER_LIMITS.destinationPageSize, search: emptyToUndefined(search) })
  const destinationOptions = useMemo(() => {
    const found = (destinations.data?.items ?? []).map((destination) => ({ value: idToText(destination.id), label: myFamilyTransferDestinationLabel(destination) }))
    if (!request) return found
    const current = idToText(request.toParishId)
    return found.some((option) => option.value === current) ? found : [{ value: current, label: `${request.toParishName} (${request.toDioceseName})` }, ...found]
  }, [destinations.data, request])
  //#endregion

  //#region Effects
  useEffect(() => { onDirtyChange(isDirty) }, [isDirty, onDirtyChange])
  //#endregion

  //#region Handlers
  const onValid = async (values: MyFamilyTransferFormValues) => {
    setFormError(undefined)
    try {
      const input = toMyFamilyTransferInput(values)
      notify.result(pageTitle, request ? await update.mutateAsync({ ...input, id: request.id }) : await create.mutateAsync(input))
      onSaved()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<MyFamilyTransferFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formMyFamilyTransfer" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Show when={request?.destinationNote ?? request?.sourceNote}>
        <Alert tone="info" title="Returned For Correction">{request?.destinationNote ?? request?.sourceNote}</Alert>
      </Show>
      <FormSelect control={control} id="ddlMyFamilyTransferDestination" name="toParishId" label="Destination Parish" required clearable={false} placeholder="Select destination parish"
        options={destinationOptions} loading={destinations.isFetching} onSearch={setSearchText} hint="Search by parish, diocese or city; any parish of any diocese may be chosen." />
      <FormTextarea control={control} id="txtaMyFamilyTransferReason" name="reason" label="Transfer Reason" required placeholder="Enter transfer reason" rows={3} maxLength={MY_FAMILY_TRANSFER_LIMITS.reason} showCount />
      <FormTextField control={control} id="dtpMyFamilyTransferProposedOn" name="proposedOn" label="Proposed Transfer Date" type="date" placeholder="Select proposed transfer date" hint="For information only; the family moves when the destination parish accepts." />
      <FormTextarea control={control} id="txtaMyFamilyTransferRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={MY_FAMILY_TRANSFER_LIMITS.remarks} showCount />
      <FormRequiredNote id="txtMyFamilyTransferRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSubmitMyFamilyTransfer" type="submit" variant="primary" loading={isSubmitting}>{request ? 'Resubmit' : 'Request'}</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelMyFamilyTransfer" variant="outline" onClick={onCancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface MyFamilyTransferFormDialogProps {
  /** Whether the dialog is open. */
  open: boolean
  /** The returned request to correct; null asks for a new transfer. */
  item: MyFamilyTransferRow | null
  pageTitle: string
  onClose: () => void
}

/**
 * "Request Family Transfer" / "Correct Transfer Request": the Head of Family asks the parish to move the family to another parish, or corrects a returned
 * request and sends it again. The source parish approves and the destination parish accepts; the API checks the head and the open requests again.
 * Cancel and the X ask first while the form holds changes that are not saved.
 */
export function MyFamilyTransferFormDialog({ open, item, pageTitle, onClose }: MyFamilyTransferFormDialogProps) {
  //#region Hooks
  const details = useMyFamilyTransferDetails(open && item !== null ? item.id : undefined)
  //#endregion

  //#region States
  const [dirty, setDirty] = useState(false)
  const [asking, setAsking] = useState(false)
  //#endregion

  //#region Handlers
  const close = () => { setAsking(false); setDirty(false); onClose() }
  const requestClose = () => { if (dirty) setAsking(true); else close() }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgMyFamilyTransfer" open={open} onClose={requestClose} title={item ? 'Correct Transfer Request' : 'Request Family Transfer'}
      description={item ? item.code : 'Your parish approves the request first, then the destination parish accepts it. The Family Transfer page shows the status.'}>
      <Show when={details.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={details.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(details.error)}</Alert>
      </Show>
      {open && item === null && <MyFamilyTransferForm pageTitle={pageTitle} onDirtyChange={setDirty} onSaved={close} onCancel={requestClose} />}
      {open && item !== null && details.data !== undefined && <MyFamilyTransferForm key={item.id} request={details.data.request} pageTitle={pageTitle} onDirtyChange={setDirty} onSaved={close} onCancel={requestClose} />}
      <UnsavedChangesDialog id="dlgDiscardMyFamilyTransfer" open={asking} onConfirm={close} onCancel={() => { setAsking(false) }} />
    </Modal>
  )
  //#endregion
}
