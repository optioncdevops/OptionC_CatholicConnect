import { useMemo, useState } from 'react'
import { ArrowDown, ArrowUp, Eye, EyeOff, Pencil, Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormSection } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useDocumentForm, useDocumentLibraryOptions, useSaveDocumentForm } from '../hooks/useDocumentLibrary'
import type { DocumentLookup, FormBuilderValues, FormFieldRow, OnlineForm } from '../types/DocumentLibrary.types'
import { documentIdFromState, fieldTypeName, lookupOptions, toFormBuilderValues, toOnlineFormInput, withFieldActive } from '../utils/documentLibraryUtils'
import { DOCUMENT_FORM_LIMITS, documentFormBuilderSchema } from '../validators/DocumentLibrary.validator'
import { FormFieldModal } from './partials/FormFieldModal'

const PAGE_TITLE = 'Form Fields'

/** A grid row: the form row, its stable key and its place. */
type FormFieldGridRow = FormFieldRow & { key: string; index: number }

/** The field dialog: closed, an add (no index) or the edit of one row. */
type FieldDialog = { open: false } | { open: true; index?: number }

/**
 * Form Fields of an Online Form document (`/document-form-builder`, the id in `location.state`; from the library list or the document form): the fields in their
 * order, added and edited in a dialog, moved up and down, deactivated (an inactive field is hidden from parishioners, its answers kept) or removed (only a field
 * without answers; a stored one is deleted on save). Save sends the whole form (at most 80 rows, 40 active); the API refuses a type change of a field with answers
 * and a published form without an active field, with its message. Only the Parish Admin and the Pastor reach it.
 */
export default function DocumentFormBuilderPage() {
  const { state } = useLocation()
  const id = documentIdFromState(state)
  if (id === undefined) return <Navigate to="/document-library" replace />
  return <FormBuilderLoader key={id} documentId={id} />
}

/** Reads the form and the field types, then shows the editor. */
function FormBuilderLoader({ documentId }: { documentId: number }) {
  //#region Hooks
  const form = useDocumentForm(documentId)
  const options = useDocumentLibraryOptions()
  //#endregion

  //#region Render
  if (form.isLoading || options.isLoading) return <PageSpinner />
  if (form.error || !form.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(form.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  return <FormBuilder form={form.data} fieldTypes={options.data?.formFieldTypes ?? []} />
  //#endregion
}

/** The editor of one form. */
function FormBuilder({ form, fieldTypes }: { form: OnlineForm; fieldTypes: readonly DocumentLookup[] }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/document-library')
  const save = useSaveDocumentForm()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [dialog, setDialog] = useState<FieldDialog>({ open: false })
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<FormBuilderValues>({
    resolver: zodResolver(documentFormBuilderSchema),
    defaultValues: toFormBuilderValues(form),
  })
  const { fields, append, update, remove, swap } = useFieldArray({ control, name: 'fields', keyName: 'key' })
  const typeOptions = useMemo(() => lookupOptions(fieldTypes), [fieldTypes])
  const canWrite = access.canWrite
  const activeCount = fields.filter((field) => field.isActive).length
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/document-library') }
  //#endregion

  //#region Handlers
  const saveField = (row: FormFieldRow) => {
    if (dialog.open && dialog.index !== undefined) update(dialog.index, row)
    else append(row)
    setDialog({ open: false })
  }

  const handleValid = async (values: FormBuilderValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toOnlineFormInput(form.id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FormBuilderValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Columns
  const rows = useMemo<FormFieldGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const last = rows.length - 1
  const columns = useMemo<ColumnDef<FormFieldGridRow>[]>(() => [
    { id: 'order', header: 'Order', accessorFn: (row) => intToText(row.index + 1), enableSorting: false, meta: { align: 'right' } },
    { id: 'label', header: 'Label', accessorKey: 'label', enableSorting: false },
    { id: 'fieldType', header: 'Field Type', accessorFn: (row) => fieldTypeName(fieldTypes, row.fieldType), enableSorting: false },
    { id: 'required', header: 'Required', accessorFn: (row) => (row.isRequired ? 'Yes' : 'No'), enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>
          <Show when={row.original.hasAnswers}><Badge tone="info">Has Answers</Badge></Show>
        </Row>
      ),
    },
    actionsColumn<FormFieldGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditFormField', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ open: true, index: row.index }) } },
          { key: 'up', id: 'menuItemMoveFormFieldUp', label: 'Move Up', icon: <Icon as={ArrowUp} />, disabled: row.index === 0, onSelect: () => { swap(row.index, row.index - 1) } },
          { key: 'down', id: 'menuItemMoveFormFieldDown', label: 'Move Down', icon: <Icon as={ArrowDown} />, disabled: row.index === last, onSelect: () => { swap(row.index, row.index + 1) } },
          row.isActive
            ? { key: 'deactivate', id: 'menuItemDeactivateFormField', label: 'Deactivate', icon: <Icon as={EyeOff} />, onSelect: () => { update(row.index, withFieldActive(row, false)) } }
            : { key: 'activate', id: 'menuItemActivateFormField', label: 'Activate', icon: <Icon as={Eye} />, onSelect: () => { update(row.index, withFieldActive(row, true)) } },
          ...(row.hasAnswers ? [] : [{ key: 'remove', id: 'menuItemRemoveFormField', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } }]),
        ]
      : [])),
  ], [canWrite, fieldTypes, last, remove, swap, update])
  //#endregion

  //#region Render
  const editing = dialog.open && dialog.index !== undefined ? fields[dialog.index] : undefined
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={canWrite}>
            <Button id="btnAddFormField" startIcon={<Icon as={Plus} />} disabled={fields.length >= DOCUMENT_FORM_LIMITS.maxFieldRows} onClick={() => { setDialog({ open: true }) }}>Add Field</Button>
          </Show>
        }
      />
      <Form id="formDocumentFormFields" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormSection id="sectionFormFields" title={form.title} description="The fields parishioners fill in the Documents Center, in this order.">
          <Stack gap={3}>
            <Text tone="muted">{`${intToText(activeCount)} of ${intToText(DOCUMENT_FORM_LIMITS.maxActiveFields)} active fields`}</Text>
            <DataTable
              id="tblFormFields"
              level="secondary"
              columns={columns}
              data={rows}
              getRowId={(row) => row.key}
              searchable={false}
              columnMenu={false}
              hidePrint
              onRowClick={canWrite ? (row) => { setDialog({ open: true, index: row.index }) } : undefined}
              emptyTitle="No Fields Added"
              emptyDescription={canWrite ? 'Add the first field of this form.' : 'This form has no fields yet.'}
            />
          </Stack>
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveFormFields" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelFormFields" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      {dialog.open && <FormFieldModal row={editing} fieldTypes={typeOptions} pageTitle={PAGE_TITLE} onSave={saveField} onClose={() => { setDialog({ open: false }) }} />}
    </Stack>
  )
  //#endregion
}
