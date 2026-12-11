import { useMemo, useState } from 'react'
import { Pencil, Plus } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { shortenText } from '@app/utilities/valueConvert'
import { useAIKnowledgeGlossary } from '../../hooks/useAIKnowledge'
import type { AIKnowledgeGlossaryQuery, AIKnowledgeTerm } from '../../types/AIKnowledge.types'
import { AIKnowledgeTermModal } from './AIKnowledgeTermModal'

/** How many characters of a meaning a grid cell shows. */
const MEANING_PREVIEW_LENGTH = 80

export interface AIKnowledgeGlossaryTabProps {
  versionId: number
  /** True for a draft with the write right: terms can be added and edited. */
  canEdit: boolean
  pageTitle: string
}

/** What the term dialog is doing: an add, or the edit of a term. */
type TermDialog = { term?: AIKnowledgeTerm }

/** The Glossary section: the terms of one version in English order, paged and searched on the server (the search matches the start of a term in either language). Only a draft can be edited. */
export function AIKnowledgeGlossaryTab({ versionId, canEdit, pageTitle }: AIKnowledgeGlossaryTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [dialog, setDialog] = useState<TermDialog | null>(null)
  //#endregion

  //#region Functions
  const query: AIKnowledgeGlossaryQuery = { versionId, pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: state.search || undefined }
  const { data, isLoading, isFetching, error } = useAIKnowledgeGlossary(query)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeTerm>[]>(() => [
    { id: 'termEn', header: 'Term (English)', accessorKey: 'termEn', enableSorting: false },
    { id: 'termEs', header: 'Term (Spanish)', accessorKey: 'termEs', enableSorting: false },
    { id: 'meaningEn', header: 'Meaning (English)', accessorFn: (row) => shortenText(row.meaningEn, MEANING_PREVIEW_LENGTH) || '-', enableSorting: false },
    { id: 'meaningEs', header: 'Meaning (Spanish)', accessorFn: (row) => shortenText(row.meaningEs, MEANING_PREVIEW_LENGTH) || '-', enableSorting: false },
    { id: 'synonyms', header: 'Synonyms', accessorFn: (row) => row.synonyms ?? '-', enableSorting: false },
    actionsColumn<AIKnowledgeTerm>((row) => canEdit
      ? [{ key: 'edit', id: 'menuItemEditAIKnowledgeTerm', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ term: row }) } }]
      : [], (row) => row.termEn),
  ], [canEdit])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAIKnowledgeGlossary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => row.termEn}
        loading={isLoading || isFetching}
        emptyTitle="No Terms Found"
        emptyDescription="Try a different search."
        toolbarActions={canEdit ? <Button id="btnAddAIKnowledgeTerm" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({}) }}>Add Term</Button> : undefined}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {dialog ? <AIKnowledgeTermModal key={dialog.term?.termEn ?? 'new'} versionId={versionId} term={dialog.term} pageTitle={pageTitle} onClose={() => { setDialog(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
