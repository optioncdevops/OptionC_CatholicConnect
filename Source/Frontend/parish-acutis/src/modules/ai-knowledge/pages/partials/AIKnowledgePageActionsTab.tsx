import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import type { AIKnowledgeAction } from '../../types/AIKnowledge.types'
import { aiKnowledgeEndpointText, aiKnowledgeRightLabel, aiKnowledgeRiskLabel, yesNo } from '../../utils/aiKnowledgeUtils'

export interface AIKnowledgePageActionsTabProps {
  actions: readonly AIKnowledgeAction[]
}

/** The Actions section: what a user can do on the page, with the right it needs, its risk and the endpoint and procedure behind it (a short list, shown read-only by the client table). */
export function AIKnowledgePageActionsTab({ actions }: AIKnowledgePageActionsTabProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeAction>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'titleEn', header: 'Title (English)', accessorKey: 'titleEn' },
    { id: 'titleEs', header: 'Title (Spanish)', accessorFn: (row) => row.titleEs ?? '-' },
    { id: 'verb', header: 'Verb', accessorKey: 'verb' },
    { id: 'requiredRight', header: 'Right', accessorFn: (row) => aiKnowledgeRightLabel(row.requiredRight) },
    { id: 'riskLevel', header: 'Risk', accessorFn: (row) => aiKnowledgeRiskLabel(row.riskLevel) },
    { id: 'requiresConfirmation', header: 'Confirmation', accessorFn: (row) => yesNo(row.requiresConfirmation) },
    { id: 'isDestructive', header: 'Destructive', accessorFn: (row) => yesNo(row.isDestructive) },
    { id: 'endpoint', header: 'Endpoint', accessorFn: (row) => aiKnowledgeEndpointText(row.httpMethod, row.endpointRoute) },
    { id: 'procedureName', header: 'Procedure', accessorFn: (row) => row.procedureName ?? '-' },
    { id: 'descriptionEn', header: 'Description', accessorFn: (row) => row.descriptionEn ?? '-' },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable
      id="tblAIKnowledgeActions"
      columns={columns}
      data={[...actions]}
      getRowId={(row) => row.code}
      emptyTitle="No Actions Found"
      emptyDescription="This page has no actions."
    />
  )
  //#endregion
}
