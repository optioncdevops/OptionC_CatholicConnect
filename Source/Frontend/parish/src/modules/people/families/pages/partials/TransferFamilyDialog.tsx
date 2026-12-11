import { useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useRequestFamilyTransfer, useTransferDestinations } from '../../hooks/useFamilies'
import type { FamilyRow, FamilyTransferFormValues } from '../../types/Family.types'
import { emptyFamilyTransfer, toFamilyTransferInput, transferDestinationLabel } from '../../utils/familyUtils'
import { FAMILY_FIELD_LIMITS, familyTransferSchema } from '../../validators/Family.validator'

interface TransferFamilyFormProps {
  family: FamilyRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the destination (searched on the server), the reason, the proposed date and the remarks. A refused request stays in the form. */
function TransferFamilyForm({ family, pageTitle, onClose }: TransferFamilyFormProps) {
  //#region Hooks
  const request = useRequestFamilyTransfer()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  //#endregion

  //#region Form
  const schema = useMemo(() => familyTransferSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FamilyTransferFormValues>({ resolver: zodResolver(schema), defaultValues: emptyFamilyTransfer() })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const destinations = useTransferDestinations({ pageNumber: 1, pageSize: FAMILY_FIELD_LIMITS.transferDestinationPageSize, search: emptyToUndefined(search) })
  const destinationOptions = useMemo(() => (destinations.data?.items ?? []).map((destination) => ({ value: idToText(destination.id), label: transferDestinationLabel(destination) })), [destinations.data])
  //#endregion

  //#region Handlers
  const onValid = async (values: FamilyTransferFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await request.mutateAsync(toFamilyTransferInput(family.id, values)))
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
    <Form id="formTransferFamily" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Alert tone="info" title="Approval Needed">The request goes to the parish approvers first, then to the destination parish; the family moves when the destination parish accepts it.</Alert>
      <FormSelect control={control} id="ddlTransferParish" name="toParishId" label="Destination Parish" required clearable={false} placeholder="Select destination parish"
        options={destinationOptions} loading={destinations.isFetching} onSearch={setSearchText} hint="Search by parish, diocese or city; any parish of any diocese may be chosen." />
      <FormTextarea control={control} id="txtaTransferReason" name="reason" label="Transfer Reason" required placeholder="Enter transfer reason" rows={3} maxLength={FAMILY_FIELD_LIMITS.transferReason} />
      <FormTextField control={control} id="dtpTransferProposedOn" name="proposedOn" label="Proposed Transfer Date" type="date" placeholder="Select proposed transfer date" hint="For information only; the family moves when the destination parish accepts." />
      <FormTextarea control={control} id="txtaTransferRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={FAMILY_FIELD_LIMITS.transferRemarks} />
      <FormRequiredNote id="txtTransferRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSaveTransferFamily" type="submit" variant="primary" loading={isSubmitting}>Request Transfer</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelTransferFamily" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface TransferFamilyDialogProps {
  /** The family to transfer; null keeps the dialog closed. */
  family: FamilyRow | null
  pageTitle: string
  onClose: () => void
}

/**
 * "Request Transfer" (phase 16 step E, decision F5): asks to move a family of the parish to a parish of any diocese. The request is decided on the Family
 * Transfers page: the parish approves it, then the destination parish accepts it and the family, its members and their sign-ins move.
 */
export function TransferFamilyDialog({ family, pageTitle, onClose }: TransferFamilyDialogProps) {
  return (
    <Modal id="dlgTransferFamily" open={family !== null} onClose={onClose} title="Request Transfer" description={family ? `${family.name} (${family.code})` : undefined}>
      {family !== null && <TransferFamilyForm key={family.id} family={family} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
