import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Modal, PageSpinner, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCountryOptions, useCreateSupportData, useSupportDataRow, useUpdateSupportData } from '../../hooks/useSupportData'
import type { SupportDataFormValues, SupportDataNode, SupportDataRow } from '../../types/DataAcquisition.types'
import { STATE_NODE_ID, emptySupportData, toFormValues, toInput, toUpdateInput } from '../../utils/dataAcquisitionUtils'
import { supportDataNameLimit, supportDataSchema } from '../../validators/DataAcquisition.validator'

interface SupportDataFormProps {
  node: SupportDataNode
  /** The row to edit; undefined for an add. */
  row?: SupportDataRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the name (labelled with the node) and, for a state, the required Country select. A refused save stays in the form. */
function SupportDataForm({ node, row, pageTitle, onClose }: SupportDataFormProps) {
  //#region Hooks
  const isState = node.id === STATE_NODE_ID
  const countries = useCountryOptions(isState)
  const create = useCreateSupportData()
  const update = useUpdateSupportData()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => supportDataSchema(node.id), [node.id])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SupportDataFormValues>({
    resolver: zodResolver(schema),
    defaultValues: row ? toFormValues(row) : emptySupportData(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: SupportDataFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, row ? await update.mutateAsync(toUpdateInput(node.id, row.id, values)) : await create.mutateAsync(toInput(node.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SupportDataFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSupportData" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField
        id="txtSupportDataName"
        control={control}
        name="name"
        label={node.label}
        placeholder={node.namePlaceholder}
        required
        maxLength={supportDataNameLimit(node.id)}
        autoFocus
        autoComplete="off"
      />
      <Show when={isState}>
        <FormSelect
          id="ddlSupportDataCountry"
          control={control}
          name="countryId"
          label="Country"
          required
          placeholder="Select country"
          loading={countries.isLoading}
          options={(countries.data ?? []).map((country) => ({ value: String(country.id), label: country.name }))}
        />
      </Show>
      <Show when={countries.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(countries.error)}</Alert>
      </Show>
      <FormRequiredNote id="txtSupportDataRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveSupportData" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSupportData" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface SupportDataModalProps {
  node: SupportDataNode
  open: boolean
  /** The id of the row to edit; undefined for an add. */
  editId?: number
  pageTitle: string
  onClose: () => void
}

/** "Add {node}" / "Edit {node}" (legacy modal). An edit reads the row from the API first, so the form always shows what is stored. */
export function SupportDataModal({ node, open, editId, pageTitle, onClose }: SupportDataModalProps) {
  //#region Hooks
  const existing = useSupportDataRow(node.id, editId)
  const waiting = editId !== undefined && existing.isLoading
  //#endregion

  //#region Render
  return (
    <Modal id="dlgSupportData" open={open} onClose={onClose} title={`${editId === undefined ? 'Add' : 'Edit'} ${node.label}`}>
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={editId !== undefined && existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={!waiting && (editId === undefined || existing.data)}>
        <SupportDataForm key={`${String(node.id)}-${String(editId ?? 0)}`} node={node} row={existing.data} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
