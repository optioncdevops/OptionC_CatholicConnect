import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import type { PagedResult } from '@app/api/unwrapEnvelope'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Modal } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { ContentPeopleQuery, ContentPersonRow } from '../../types/PrayerContent.types'
import { toContentPeopleQuery } from '../../utils/prayerContentUtils'

/** What a people loader answers: the page of people and the loading and error state of the call. */
export interface ContentPeopleLoad {
  data: PagedResult<ContentPersonRow> | undefined
  isLoading: boolean
  isFetching: boolean
  error: unknown
}

interface ContentPeopleModalProps {
  pageTitle: string
  /** The dialog title ("Novena Members"). */
  title: string
  /** The id of the novena or adoration hour whose people are listed. */
  recordId: number
  /** The hook that loads one page of the people (a novena's members, an hour's adorers). */
  usePeople: (query: ContentPeopleQuery) => ContentPeopleLoad
  onClose: () => void
}

/** A read-only dialog with a server-paged list of people (name, when they joined, reminder time): the members of a novena or the adorers of an hour. */
export function ContentPeopleModal({ pageTitle, title, recordId, usePeople, onClose }: ContentPeopleModalProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = usePeople(toContentPeopleQuery(recordId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ContentPersonRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'joinedAt', header: 'Joined', accessorFn: (row) => formatUtcDateTime(row.joinedAt) },
    { id: 'reminderTime', header: 'Reminder Time', accessorFn: (row) => (row.reminderTime ?? '') === '' ? '-' : row.reminderTime, enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgContentPeople"
      open
      onClose={onClose}
      title={title}
      size="xl"
      footer={<Button id="btnCloseContentPeople" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblContentPeople"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => `${row.name}-${row.joinedAt}`}
        loading={isLoading || isFetching}
        exportFileName="people"
        emptyTitle="Nobody Yet"
        emptyDescription="No one has joined yet."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        mobileCard={(row) => (
          <Stack gap={1}>
            <Row justify="between" align="start" gap={2}>
              <Text weight="semibold">{row.name}</Text>
              <Text size="xs" tone="muted">{formatUtcDateTime(row.joinedAt)}</Text>
            </Row>
            <Text size="xs" tone="muted">{`Reminder: ${(row.reminderTime ?? '') === '' ? '-' : row.reminderTime}`}</Text>
          </Stack>
        )}
      />
    </Modal>
  )
  //#endregion
}
