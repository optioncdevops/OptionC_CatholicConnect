import { useMemo } from 'react'
import { X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import type { AIKnowledgeProblem } from '../../types/AIKnowledge.types'

export interface AIKnowledgeProblemsModalProps {
  /** The problems the API listed when it refused the publish. */
  problems: readonly AIKnowledgeProblem[]
  /** The API's message of the refusal, shown above the list. */
  message: string
  pageTitle: string
  onClose: () => void
}

/** "Publish Problems": the pages of the draft that stop a publish and what is wrong with each, as a table. */
export function AIKnowledgeProblemsModal({ problems, message, pageTitle, onClose }: AIKnowledgeProblemsModalProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeProblem>[]>(() => [
    { id: 'pageCode', header: 'Page Code', accessorKey: 'pageCode' },
    { id: 'problem', header: 'Problem', accessorKey: 'problem' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAIKnowledgeProblems"
      open
      onClose={onClose}
      title="Publish Problems"
      size="xl"
      footer={<Button startIcon={<Icon as={X} />} id="btnCloseAIKnowledgeProblems" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Alert tone="warning" title={pageTitle}>{message}</Alert>
      <DataTable
        id="tblAIKnowledgeProblems"
        level="secondary"
        columns={columns}
        data={[...problems]}
        getRowId={(row) => `${row.pageCode}|${row.problem}`}
        emptyTitle="No Problems"
      />
    </Modal>
  )
  //#endregion
}
