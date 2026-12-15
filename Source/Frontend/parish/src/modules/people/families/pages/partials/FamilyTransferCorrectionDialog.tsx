import { useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useTransferDestinations } from '../../hooks/useFamilies'
import { useFamilyTransferDetails, useUpdateFamilyTransfer } from '../../hooks/useFamilyTransfers'
import type { FamilyTransferFormValues } from '../../types/Family.types'
import type { FamilyTransferRequest, FamilyTransferRow } from '../../types/FamilyTransfer.types'
import { transferDestinationLabel } from '../../utils/familyUtils'
import { toFamilyTransferFormValues, toFamilyTransferUpdateInput } from '../../utils/familyTransferUtils'
import { FAMILY_FIELD_LIMITS, familyTransferSchema } from '../../validators/Family.validator'

interface FamilyTransferCorrectionFormProps {
  request: FamilyTransferRequest
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the destination (searched on the server), the reason, the proposed date and the remarks. A refused save stays in the form. */
function FamilyTransferCorrectionForm({ request, pageTitle, onClose }: FamilyTransferCorrectionFormProps) {
  //#region Hooks
  const update = useUpdateFamilyTransfer()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  //#endregion

  //#region Form
  const schema = useMemo(() => familyTransferSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FamilyTransferFormValues>({ resolver: zodResolver(schema), defaultValues: toFamilyTransferFormValues(request) })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const destinations = useTransferDestinations({ pageNumber: 1, pageSize: FAMILY_FIELD_LIMITS.transferDestinationPageSize, search: emptyToUndefined(search) })
  const destinationOptions = useMemo(() => {
    const found = (destinations.data?.items ?? []).map((destination) => ({ value: idToText(destination.id), label: transferDestinationLabel(destination) }))
    const current = idToText(request.toParishId)
    return found.some((option) => option.value === current) ? found : [{ value: current, label: `${request.toParishName} (${request.toDioceseName})` }, ...found]
  }, [destinations.data, request])
  //#endregion

  //#region Handlers
  const onValid = async (values: FamilyTransferFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toFamilyTransferUpdateInput(request.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<FamilyTransferFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formFamilyTransferCorrection" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={request.sourceNote ?? request.destinationNote}>
        <Alert tone="info" title="Returned For Correction">{request.destinationNote ?? request.sourceNote}</Alert>
      </Show>
      <FormSelect control={control} id="ddlFamilyTransferDestination" name="toParishId" label="Destination Parish" required clearable={false} placeholder="Select destination parish"
        options={destinationOptions} loading={destinations.isFetching} onSearch={setSearchText} hint="Search by parish, diocese or city; any parish of any diocese may be chosen." />
      <FormTextarea control={control} id="txtaFamilyTransferReason" name="reason" label="Transfer Reason" required placeholder="Enter transfer reason" rows={3} maxLength={FAMILY_FIELD_LIMITS.transferReason} />
      <FormTextField control={control} id="dtpFamilyTransferProposedOn" name="proposedOn" label="Proposed Transfer Date" type="date" placeholder="Select proposed transfer date" hint="For information only; the family moves when the destination parish accepts." />
      <FormTextarea control={control} id="txtaFamilyTransferRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={FAMILY_FIELD_LIMITS.transferRemarks} />
      <FormRequiredNote id="txtFamilyTransferCorrectionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSaveFamilyTransferCorrection" type="submit" variant="primary" loading={isSubmitting}>Resubmit</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFamilyTransferCorrection" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface FamilyTransferCorrectionDialogProps {
  /** The returned request to correct; null keeps the dialog closed. */
  item: FamilyTransferRow | null
  pageTitle: string
  onClose: () => void
}

/** "Correct Transfer Request": corrects a returned request and sends it to the source parish again; the API checks the status again. */
export function FamilyTransferCorrectionDialog({ item, pageTitle, onClose }: FamilyTransferCorrectionDialogProps) {
  //#region Hooks
  const details = useFamilyTransferDetails(item?.id)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgFamilyTransferCorrection" open={item !== null} onClose={onClose} title="Correct Transfer Request" description={item ? `${item.code} · ${item.familyName}` : undefined}>
      <Show when={details.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={details.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(details.error)}</Alert>
      </Show>
      {item !== null && details.data !== undefined && <FamilyTransferCorrectionForm key={item.id} request={details.data.request} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
