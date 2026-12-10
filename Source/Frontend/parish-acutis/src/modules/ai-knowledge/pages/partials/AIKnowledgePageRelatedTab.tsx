import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import type { AIKnowledgeRelatedPage } from '../../types/AIKnowledge.types'

export interface AIKnowledgePageRelatedTabProps {
  relatedPages: readonly AIKnowledgeRelatedPage[]
}

/** The Related Pages section: the pages linked to this one, read-only (a short list, shown by the client table). */
export function AIKnowledgePageRelatedTab({ relatedPages }: AIKnowledgePageRelatedTabProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeRelatedPage>[]>(() => [
    { id: 'relatedPageCode', header: 'Page Code', accessorKey: 'relatedPageCode' },
    { id: 'titleEn', header: 'Title', accessorFn: (row) => row.titleEn ?? '-' },
    { id: 'routePath', header: 'Route', accessorFn: (row) => row.routePath ?? '-' },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable
      id="tblAIKnowledgeRelated"
      columns={columns}
      data={[...relatedPages]}
      getRowId={(row) => row.relatedPageCode}
      emptyTitle="No Related Pages Found"
      emptyDescription="This page has no related pages."
    />
  )
  //#endregion
}
