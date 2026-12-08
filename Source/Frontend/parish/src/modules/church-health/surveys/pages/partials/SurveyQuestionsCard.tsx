import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useDeleteSurveyQuestion, useSurveyQuestions } from '../../hooks/useSurveys'
import type { SurveyQuestionRow } from '../../types/Survey.types'
import { surveyFieldTypeText } from '../../utils/surveyUtils'
import { SurveyQuestionDialog } from './SurveyQuestionDialog'

export interface SurveyQuestionsCardProps {
  surveyId: number
  /** The role may write. */
  canWrite: boolean
  pageTitle: string
}

/** The Questions card of the survey form (edit only): the questions by order with their field type and options, the add and edit dialog and the delete. */
export function SurveyQuestionsCard({ surveyId, canWrite, pageTitle }: SurveyQuestionsCardProps) {
  //#region Hooks
  const questions = useSurveyQuestions(surveyId)
  const remove = useDeleteSurveyQuestion()
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editId, setEditId] = useState<number>()
  const [toDelete, setToDelete] = useState<SurveyQuestionRow | null>(null)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SurveyQuestionRow>[]>(() => [
    { id: 'order', header: 'Order', accessorKey: 'sortOrder', enableSorting: false },
    { id: 'question', header: 'Question', accessorKey: 'questionText', enableSorting: false },
    { id: 'fieldType', header: 'Field Type', accessorFn: (row) => surveyFieldTypeText(row.fieldType), enableSorting: false },
    { id: 'options', header: 'Options', accessorFn: (row) => row.options ?? '-', enableSorting: false },
    { id: 'required', header: 'Required', accessorFn: (row) => (row.isRequired ? 'Yes' : 'No'), enableSorting: false, cell: ({ row }) => (
      <Badge tone={row.original.isRequired ? 'primary' : 'neutral'}>{row.original.isRequired ? 'Yes' : 'No'}</Badge>
    ) },
    actionsColumn<SurveyQuestionRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditQuestion', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditId(row.id); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteQuestion', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={questions.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(questions.error)}</Alert>
      </Show>
      <SecondaryCard
        title="Questions"
        actions={canWrite ? <Button size="sm" id="btnAddQuestion" startIcon={<Icon as={Plus} />} onClick={() => { setEditId(undefined); setDialogOpen(true) }}>Add Question</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblSurveyQuestions"
          columns={columns}
          data={questions.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={questions.isLoading || questions.isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Questions Found"
          emptyDescription={canWrite ? 'Add the questions of the survey.' : 'No questions are listed.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <SurveyQuestionDialog surveyId={surveyId} open={dialogOpen} editId={editId} pageTitle={pageTitle} onClose={() => { setDialogOpen(false); setEditId(undefined) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteQuestion"
        open={toDelete !== null}
        title="Delete Question"
        message="Are you sure to delete this Question?"
        recordName={toDelete?.questionText}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
