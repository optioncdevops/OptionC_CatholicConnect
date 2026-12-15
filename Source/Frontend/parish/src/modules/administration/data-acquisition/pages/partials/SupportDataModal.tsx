import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField, QuickAddButton, QuickAddModal } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Modal, PageSpinner, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateSupportData, useStudyLevelOptions, useSupportDataRow, useUpdateSupportData } from '../../hooks/useSupportData'
import type { SupportDataFormValues, SupportDataNode, SupportDataRow } from '../../types/DataAcquisition.types'
import { PROGRAM_NODE_ID, STUDY_LEVEL_NODE_ID, emptySupportData, toFormValues, toInput, toUpdateInput } from '../../utils/dataAcquisitionUtils'
import { SUPPORT_DATA_FIELD_LIMITS, studyLevelQuickAddSchema, supportDataNameLimit, supportDataSchema } from '../../validators/DataAcquisition.validator'

interface SupportDataFormProps {
  node: SupportDataNode
  /** The row to edit; undefined for an add. */
  row?: SupportDataRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: for a program the required Study Level select first (as the legacy dialog), then the name labelled with the node. A refused save stays in the form. */
function SupportDataForm({ node, row, pageTitle, onClose }: SupportDataFormProps) {
  //#region Hooks
  const isProgram = node.id === PROGRAM_NODE_ID
  const studyLevels = useStudyLevelOptions(isProgram)
  const create = useCreateSupportData()
  const update = useUpdateSupportData()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [studyLevelOpen, setStudyLevelOpen] = useState(false)
  //#endregion

  //#region Form
  const schema = useMemo(() => supportDataSchema(node.id), [node.id])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<SupportDataFormValues>({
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

  /** The new study level is in the refetched options: select it and close its dialog. */
  const studyLevelSaved = (studyLevelId: number) => {
    setValue('studyLevelId', idToText(studyLevelId), { shouldDirty: true, shouldValidate: true })
    setStudyLevelOpen(false)
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSupportData" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={isProgram}>
        <FormSelect
          id="ddlSupportDataStudyLevel"
          control={control}
          name="studyLevelId"
          label="Study Level"
          required
          placeholder="Select study level"
          loading={studyLevels.isLoading}
          options={(studyLevels.data ?? []).map((level) => ({ value: String(level.id), label: level.name }))}
          actionButton={<QuickAddButton id="ibtnAddStudyLevel" label="Add Study Level" disabled={isSubmitting} onClick={() => { setStudyLevelOpen(true) }} />}
        />
      </Show>
      <Show when={studyLevels.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(studyLevels.error)}</Alert>
      </Show>
      <FormTextField
        id="txtSupportDataName"
        control={control}
        name="name"
        label={node.label}
        placeholder={node.namePlaceholder}
        required
        maxLength={supportDataNameLimit(node.id)}
        autoFocus={!isProgram}
        autoComplete="off"
      />
      <FormRequiredNote id="txtSupportDataRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveSupportData" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSupportData" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <Show when={studyLevelOpen}>
        <QuickAddModal open={studyLevelOpen} id="dlgAddStudyLevel" title="Add Study Level" pageTitle={pageTitle} label="Study Level" placeholder="Enter study level" maxLength={SUPPORT_DATA_FIELD_LIMITS.name}
          resolver={zodResolver(studyLevelQuickAddSchema)} onSave={(name) => create.mutateAsync({ supportDataId: STUDY_LEVEL_NODE_ID, name })} onSaved={studyLevelSaved} onClose={() => { setStudyLevelOpen(false) }} />
      </Show>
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

/** "Add {node}" / "Edit {node}" (legacy dialog). An edit reads the row from the API first, so the form always shows what is stored. */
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
