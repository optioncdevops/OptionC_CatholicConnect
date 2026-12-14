import { useMemo, useState } from 'react'
import { Trash2, Users } from '@app/components/icons/fontAwesome'
import { useController, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, IconButton } from '@app/components/ui'
import { idToText, intToText } from '@app/utilities/valueConvert'
import type { DocumentFamily, DocumentFormValues } from '../../types/DocumentLibrary.types'
import { familyLabel } from '../../utils/documentLibraryUtils'
import { DocumentFamilyPickerModal } from './DocumentFamilyPickerModal'

export interface DocumentAudienceFamiliesProps {
  control: Control<DocumentFormValues>
  canWrite: boolean
  pageTitle: string
}

/**
 * The families of a Selected Families document: the chosen ones (code and name, each with a remove button) and Choose Families, which opens the picker. The list is
 * part of the form and saved with the document; the rule (1 to 500 families) is the form's, its message shown under the list.
 */
export function DocumentAudienceFamilies({ control, canWrite, pageTitle }: DocumentAudienceFamiliesProps) {
  //#region Hooks
  const { field, fieldState } = useController({ control, name: 'families' })
  //#endregion

  //#region States
  const [picking, setPicking] = useState(false)
  //#endregion

  //#region Handlers
  const families = field.value
  const onChange = field.onChange
  const save = (next: DocumentFamily[]) => {
    onChange(next)
    setPicking(false)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DocumentFamily>[]>(() => [
    { id: 'code', header: 'Family Code', accessorKey: 'code' },
    { id: 'name', header: 'Family Name', accessorKey: 'name' },
    {
      id: 'remove',
      header: 'Remove',
      enableSorting: false,
      meta: { system: true, align: 'center' },
      cell: ({ row }) => (
        <IconButton
          id={`ibtnRemoveFamily${idToText(row.original.id)}`}
          label={`Remove ${familyLabel(row.original)}`}
          tip="Remove"
          tone="danger"
          size="sm"
          icon={<Icon as={Trash2} />}
          disabled={!canWrite}
          onClick={() => { onChange(families.filter((family) => family.id !== row.original.id)) }}
        />
      ),
    },
  ], [canWrite, families, onChange])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Row gap={3} wrap>
        <Show when={canWrite}>
          <Button id="btnPickFamilies" variant="outline" startIcon={<Icon as={Users} />} onClick={() => { setPicking(true) }}>Choose Families</Button>
        </Show>
        <Text tone="muted" as="span">{`${intToText(families.length)} chosen`}</Text>
      </Row>
      <DataTable
        id="tblAudienceFamilies"
        level="secondary"
        columns={columns}
        data={families}
        getRowId={(row) => String(row.id)}
        columnMenu={false}
        hidePrint
        emptyTitle="No Families Chosen"
        emptyDescription="Choose the families who see this document."
      />
      <Show when={fieldState.error?.message}>
        <Text tone="danger">{fieldState.error?.message}</Text>
      </Show>
      {picking && <DocumentFamilyPickerModal chosen={families} pageTitle={pageTitle} onSave={save} onClose={() => { setPicking(false) }} />}
    </Stack>
  )
  //#endregion
}
