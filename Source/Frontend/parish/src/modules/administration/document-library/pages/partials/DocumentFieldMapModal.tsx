import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDocumentPdfFields, usePersonalisationKeys, useSaveDocumentFieldMap } from '../../hooks/useDocumentLibrary'
import type { DocumentFieldMap, FieldMapFormValues, LibraryDocumentFile, PdfFormField, PersonalisationKey } from '../../types/DocumentLibrary.types'
import { personalisationKeyOptions, toFieldMapFormValues, toFieldMapInput } from '../../utils/documentLibraryUtils'
import { documentFieldMapSchema } from '../../validators/DocumentLibrary.validator'

export interface DocumentFieldMapModalProps {
  documentId: number
  file: LibraryDocumentFile
  /** The stored field maps of the document (every file). */
  fieldMaps: readonly DocumentFieldMap[]
  pageTitle: string
  onClose: () => void
}

interface FieldMapFormProps {
  documentId: number
  fileId: number
  fields: readonly PdfFormField[]
  keys: readonly PersonalisationKey[]
  fieldMaps: readonly DocumentFieldMap[]
  pageTitle: string
  onClose: () => void
}

/** One data key per fillable field of the PDF (empty: the field is left as it is). Save stores the whole map of the file; a refusal stays in the dialog. */
function FieldMapForm({ documentId, fileId, fields, keys, fieldMaps, pageTitle, onClose }: FieldMapFormProps) {
  //#region Hooks
  const save = useSaveDocumentFieldMap()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<FieldMapFormValues>({
    resolver: zodResolver(documentFieldMapSchema),
    defaultValues: toFieldMapFormValues(fields, fieldMaps, fileId),
  })
  const { fields: rows } = useFieldArray({ control, name: 'rows', keyName: 'key' })
  const keyOptions = useMemo(() => personalisationKeyOptions(keys), [keys])
  //#endregion

  //#region Handlers
  const onValid = async (values: FieldMapFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toFieldMapInput(documentId, fileId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<FieldMapFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  if (rows.length === 0) return <EmptyState title="No Fillable Fields" description="This PDF has no text fields that can be pre-filled." compact />
  return (
    <Form id="formFieldMap" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormGrid cols={2}>
        {rows.map((row, index) => (
          <FormSelect key={row.key} control={control} id={`ddlDataKey${String(index)}`} name={`rows.${index}.dataKey`} label={row.fieldName} placeholder="Select data key" options={keyOptions} />
        ))}
      </FormGrid>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveFieldMap" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFieldMap" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * Map Fields of one stored PDF of a personalised document: the fillable fields the API reads from the PDF, each with the parishioner detail it is filled with
 * (the catalog of data keys). Read again every time it opens.
 */
export function DocumentFieldMapModal({ documentId, file, fieldMaps, pageTitle, onClose }: DocumentFieldMapModalProps) {
  //#region Hooks
  const fields = useDocumentPdfFields(documentId, file.id)
  const keys = usePersonalisationKeys()
  //#endregion

  //#region Render
  const failure = fields.error ?? keys.error
  return (
    <Modal id="dlgMapFields" open onClose={onClose} title="Map Fields" description={file.originalFileName} size="lg">
      <Show when={fields.isLoading || keys.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={failure}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(failure)}</Alert>
      </Show>
      {fields.data && keys.data ? <FieldMapForm documentId={documentId} fileId={file.id} fields={fields.data} keys={keys.data} fieldMaps={fieldMaps} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
