import { useMemo, type ReactNode } from 'react'
import { BookMarked } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, type CardLevel } from '@app/components/ui'
import { useToggleSavedJob } from '../hooks/useJobSearch'
import type { JobCard } from '../types/JobSearch.types'
import { applicationStatusName, applicationStatusTone, dateText, jobPagePath, salaryText, withinPageSize } from '../utils/jobSearchUtils'

/** A date column a list adds after Closing Date (Saved, Viewed). */
export interface JobCardDateColumn<T extends JobCard> {
  id: string
  header: string
  value: (row: T) => string
}

/** A column a list adds after the job (the Why You See This chips of Jobs for You): its own cell. */
export interface JobCardInfoColumn<T extends JobCard> {
  id: string
  header: string
  render: (row: T) => ReactNode
}

export interface JobCardTableProps<T extends JobCard> {
  /** Id of the table (`tblFindJobs`). */
  id: string
  /** The page title, the title of the Save / Unsave toast. */
  pageTitle: string
  rows: T[]
  total: number
  state: TableState
  onStateChange: (state: TableState) => void
  loading: boolean
  error: string | null
  onRetry: () => void
  /** The search box of the table (Find Jobs only); its text goes to the server through the table state, debounced. */
  searchable?: boolean
  /** Controls of the table toolbar (the sort of Find Jobs). */
  filters?: ReactNode
  dateColumn?: JobCardDateColumn<T>
  infoColumn?: JobCardInfoColumn<T>
  emptyTitle: string
  emptyDescription: string
  /** The card level of the table: `secondary` when the page draws it inside a page panel. */
  level?: CardLevel
}

/**
 * The jobs of a list, one row per job (Find Jobs, the Employer page, Saved Jobs, Recently Viewed, Jobs for You, Alert Jobs): the title with the hiring unit and the kind badges, the
 * location, the salary when shown, posted and closing dates and a Save toggle; a click opens the job page. Paged on the server (at most 50 a page).
 */
export function JobCardTable<T extends JobCard>({
  id, pageTitle, rows, total, state, onStateChange, loading, error, onRetry, searchable = false, filters, dateColumn, infoColumn, emptyTitle, emptyDescription, level,
}: JobCardTableProps<T>) {
  //#region Hooks
  const navigate = useNavigate()
  const toggle = useToggleSavedJob()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<T>[]>(() => {
    const toggleSaved = (row: T) => {
      toggle.mutate({ jobId: row.id, saved: !row.isSaved }, {
        onSuccess: (result) => { notify.result(pageTitle, result) },
        onError: (e) => { notify.failure(pageTitle, e) },
      })
    }
    return [
      {
        id: 'title',
        header: 'Job',
        accessorKey: 'title',
        enableSorting: false,
        cell: ({ row }) => (
          <Stack gap={1}>
            <Text weight="semibold" breakWords>{row.original.title}</Text>
            <Text tone="muted" breakWords>{row.original.hiringName}</Text>
            <Row gap={2} wrap>
              <Badge tone="primary">{row.original.employmentTypeName}</Badge>
              <Badge tone="neutral">{row.original.workplaceTypeName}</Badge>
              <Badge tone="neutral">{row.original.categoryName}</Badge>
              {row.original.applicationStatus ? <Badge tone={applicationStatusTone(row.original.applicationStatus)} dot>{applicationStatusName(row.original.applicationStatus)}</Badge> : null}
            </Row>
          </Stack>
        ),
      },
      ...(infoColumn ? [{ id: infoColumn.id, header: infoColumn.header, enableSorting: false, cell: ({ row }: { row: { original: T } }) => infoColumn.render(row.original) }] : []),
      { id: 'location', header: 'Location', accessorKey: 'location', enableSorting: false },
      { id: 'salary', header: 'Salary', accessorFn: (row) => salaryText(row), enableSorting: false },
      { id: 'postedAt', header: 'Posted', accessorFn: (row) => dateText(row.postedAt), enableSorting: false },
      { id: 'closingDate', header: 'Closing Date', accessorFn: (row) => dateText(row.closingDate), enableSorting: false },
      ...(dateColumn ? [{ id: dateColumn.id, header: dateColumn.header, accessorFn: dateColumn.value, enableSorting: false }] : []),
      {
        id: 'saved',
        header: 'Saved',
        accessorFn: (row) => (row.isSaved ? 'Saved' : ''),
        enableSorting: false,
        meta: { system: true },
        cell: ({ row }) => (
          <Button
            id={`btnSaveJob${String(row.original.id)}`}
            size="sm"
            variant={row.original.isSaved ? 'primary' : 'outline'}
            startIcon={<Icon as={BookMarked} />}
            disabled={toggle.isPending}
            aria-pressed={row.original.isSaved}
            onClick={() => { toggleSaved(row.original) }}
          >
            {row.original.isSaved ? 'Saved' : 'Save'}
          </Button>
        ),
      },
    ]
  }, [toggle, pageTitle, dateColumn, infoColumn])
  //#endregion

  //#region Render
  return (
    <DataTable
      level={level}
      id={id}
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.id)}
      onRowClick={(row) => { void navigate(jobPagePath(row.id)) }}
      loading={loading}
      error={error}
      onRetry={onRetry}
      searchable={searchable}
      filters={filters}
      hidePrint
      columnMenu={false}
      emptyTitle={emptyTitle}
      emptyDescription={emptyDescription}
      server={{ total, state, onStateChange: (next) => { onStateChange(withinPageSize(next)) } }}
    />
  )
  //#endregion
}
