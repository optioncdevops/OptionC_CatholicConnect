import { useMemo, useState } from 'react'
import { Pencil } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Badge, Icon } from '@app/components/ui'
import type { AIKnowledgeField, AIKnowledgePageKey } from '../../types/AIKnowledge.types'
import { AI_KNOWLEDGE_SENSITIVITY_TONES, aiKnowledgeSensitivityLabel, yesNo } from '../../utils/aiKnowledgeUtils'
import { AIKnowledgeSensitivityModal } from './AIKnowledgeSensitivityModal'

export interface AIKnowledgePageFieldsTabProps {
  pageKey: AIKnowledgePageKey
  fields: readonly AIKnowledgeField[]
  /** True for a draft with the write right: the sensitivity of a field can be changed. */
  canEdit: boolean
  pageTitle: string
}

/** The Fields section: the fields of a page (a short list, shown by the client table) with their sensitivity; a draft page lets the sensitivity be changed. */
export function AIKnowledgePageFieldsTab({ pageKey, fields, canEdit, pageTitle }: AIKnowledgePageFieldsTabProps) {
  //#region States
  const [editing, setEditing] = useState<AIKnowledgeField | null>(null)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeField>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'labelEn', header: 'Label (English)', accessorKey: 'labelEn' },
    { id: 'labelEs', header: 'Label (Spanish)', accessorFn: (row) => row.labelEs ?? '-' },
    { id: 'dataType', header: 'Data Type', accessorKey: 'dataType' },
    { id: 'isRequired', header: 'Required', accessorFn: (row) => yesNo(row.isRequired) },
    { id: 'maxLength', header: 'Max Length', accessorFn: (row) => row.maxLength ?? '-', meta: { align: 'right' } },
    { id: 'patternText', header: 'Pattern', accessorFn: (row) => row.patternText ?? '-' },
    {
      id: 'sensitivity',
      header: 'Sensitivity',
      accessorFn: (row) => aiKnowledgeSensitivityLabel(row.sensitivity),
      cell: ({ row }) => <Badge tone={AI_KNOWLEDGE_SENSITIVITY_TONES[row.original.sensitivity] ?? 'neutral'}>{aiKnowledgeSensitivityLabel(row.original.sensitivity)}</Badge>,
    },
    actionsColumn<AIKnowledgeField>((row) => canEdit
      ? [{ key: 'sensitivity', id: 'menuItemSetAIKnowledgeSensitivity', label: 'Set Sensitivity', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } }]
      : [], (row) => row.code),
  ], [canEdit])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        id="tblAIKnowledgeFields"
        columns={columns}
        data={[...fields]}
        getRowId={(row) => row.code}
        emptyTitle="No Fields Found"
        emptyDescription="This page has no fields."
      />
      {editing ? <AIKnowledgeSensitivityModal key={editing.code} pageKey={pageKey} field={editing} pageTitle={pageTitle} onClose={() => { setEditing(null) }} /> : null}
    </>
  )
  //#endregion
}
