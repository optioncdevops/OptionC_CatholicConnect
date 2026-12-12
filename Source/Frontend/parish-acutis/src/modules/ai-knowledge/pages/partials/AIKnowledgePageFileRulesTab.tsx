import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import type { AIKnowledgeFileRule } from '../../types/AIKnowledge.types'
import { yesNo } from '../../utils/aiKnowledgeUtils'

export interface AIKnowledgePageFileRulesTabProps {
  fileRules: readonly AIKnowledgeFileRule[]
}

/** The File Rules section: the files a page accepts (kind, extensions, size and count), read-only (a short list, shown by the client table). */
export function AIKnowledgePageFileRulesTab({ fileRules }: AIKnowledgePageFileRulesTabProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeFileRule>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'actionCode', header: 'Action', accessorFn: (row) => row.actionCode ?? '-' },
    { id: 'fileKind', header: 'File Kind', accessorKey: 'fileKind' },
    { id: 'allowedExtensions', header: 'Extensions', accessorKey: 'allowedExtensions' },
    { id: 'maxSizeMb', header: 'Max Size (MB)', accessorKey: 'maxSizeMb', meta: { align: 'right' } },
    { id: 'maxCount', header: 'Max Count', accessorKey: 'maxCount', meta: { align: 'right' } },
    { id: 'isRequired', header: 'Required', accessorFn: (row) => yesNo(row.isRequired) },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable
      id="tblAIKnowledgeFileRules"
      columns={columns}
      data={[...fileRules]}
      getRowId={(row) => row.code}
      emptyTitle="No File Rules Found"
      emptyDescription="This page has no file rules."
    />
  )
  //#endregion
}
