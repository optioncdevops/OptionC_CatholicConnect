import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { idToText, joinFilled } from '@app/utilities/valueConvert'
import type { ReportQuestion } from '../../types/Survey.types'
import { optionSummaryText } from '../../utils/surveyUtils'

interface SurveySummaryTableProps {
  questions: ReportQuestion[]
}

/** One row of the summary: the question with its number (Sno). */
interface SummaryRow {
  sno: number
  question: ReportQuestion
}

/**
 * The summary table of the survey report (legacy Sno / Question / Answered Count / Option - Answered Count (Percentage)): one row per question,
 * each option of a choice question as "Good - 2 (50.00%)". A bounded list (at most 50 questions), so the table pages in the browser.
 */
export function SurveySummaryTable({ questions }: SurveySummaryTableProps) {
  //#region States
  const rows = useMemo<SummaryRow[]>(() => questions.map((question, index) => ({ sno: index + 1, question })), [questions])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SummaryRow>[]>(() => [
    { id: 'sno', header: 'Sno', accessorKey: 'sno', meta: { align: 'right' } },
    {
      id: 'question',
      header: 'Question',
      accessorFn: (row) => row.question.questionText,
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Text>{row.original.question.questionText}</Text>
          <Show when={row.original.question.isRemoved}>
            <Badge tone="warning">Removed</Badge>
          </Show>
        </Row>
      ),
    },
    { id: 'answered', header: 'Answered Count', accessorFn: (row) => row.question.answeredCount, meta: { align: 'right' } },
    {
      id: 'options',
      header: 'Option - Answered Count (Percentage)',
      enableSorting: false,
      accessorFn: (row) => joinFilled(row.question.options.map(optionSummaryText), '; '),
      cell: ({ row }) => (
        <Stack gap={1}>
          <Show when={row.original.question.options.length === 0}>
            <Text tone="muted">-</Text>
          </Show>
          {row.original.question.options.map((option) => (
            <Text key={option.optionId} id={`txtSummaryOption${idToText(option.optionId)}`}>{optionSummaryText(option)}</Text>
          ))}
        </Stack>
      ),
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable
      level="secondary"
      id="tblSurveyReportSummary"
      columns={columns}
      data={rows}
      getRowId={(row) => idToText(row.question.questionId)}
      searchable={false}
      columnMenu={false}
      emptyTitle="No Questions Found"
      emptyDescription="This survey has no questions."
    />
  )
  //#endregion
}
