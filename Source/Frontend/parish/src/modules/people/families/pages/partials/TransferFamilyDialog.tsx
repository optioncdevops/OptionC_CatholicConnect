import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useTransferFamily, useTransferTargets } from '../../hooks/useFamilies'
import type { FamilyRow, FamilyTransferFormValues, TransferTarget } from '../../types/Family.types'
import { emptyFamilyTransfer, toFamilyTransferInput } from '../../utils/familyUtils'
import { FAMILY_FIELD_LIMITS, familyTransferSchema } from '../../validators/Family.validator'

interface TransferFamilyFormProps {
  family: FamilyRow
  targets: TransferTarget[]
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the target parish (a main parish of the diocese) and the pastor's feedback. A refused transfer stays in the form. */
function TransferFamilyForm({ family, targets, pageTitle, onClose }: TransferFamilyFormProps) {
  //#region Hooks
  const transfer = useTransferFamily()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => familyTransferSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FamilyTransferFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyFamilyTransfer(),
  })
  const parishes = useMemo(() => targets.filter((target) => target.mainParishId === null), [targets])
  //#endregion

  //#region Handlers
  const onValid = async (values: FamilyTransferFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await transfer.mutateAsync(toFamilyTransferInput(family.id, values)))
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
    <Form id="formTransferFamily" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSelect control={control} id="ddlTransferParish" name="toParishId" label="Target Parish" required clearable={false} placeholder="Select target parish" options={parishes.map((target) => ({ value: idToText(target.id), label: target.name }))} />
      <FormTextarea control={control} id="txtaPastorFeedback" name="pastorFeedback" label="Pastor Feedback" required placeholder="Enter pastor feedback" rows={4} maxLength={FAMILY_FIELD_LIMITS.pastorFeedback} />
      <FormRequiredNote id="txtTransferRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveTransferFamily" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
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

/** "Transfer Family" (legacy dialog): moves a family, its members and their sign-in rows to another parish of the diocese. */
export function TransferFamilyDialog({ family, pageTitle, onClose }: TransferFamilyDialogProps) {
  //#region Hooks
  const targets = useTransferTargets(family !== null)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgTransferFamily" open={family !== null} onClose={onClose} title="Transfer Family" description={family?.name}>
      <Show when={targets.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={targets.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(targets.error)}</Alert>
      </Show>
      {family !== null && targets.data !== undefined && <TransferFamilyForm key={family.id} family={family} targets={targets.data} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
